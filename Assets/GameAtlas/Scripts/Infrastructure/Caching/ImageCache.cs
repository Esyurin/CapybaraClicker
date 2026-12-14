using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Igdb;
using UnityEngine;
using UnityEngine.Networking;

namespace GameAtlas.Infrastructure.Caching
{
    // IGDB 이미지를 메모리(LRU)와 디스크에 캐시하고, 같은 이미지는 한 번만 내려받는 클래스
    public sealed class ImageCache : IDisposable
    {
        private const int MaxConcurrentDownloads = 6;
        private const long MemoryBudgetBytes = 320L * 1024 * 1024;

        private readonly string _directory;
        private readonly CancellationToken _lifetime;
        private readonly Dictionary<string, LinkedListNode<Entry>> _entries = new Dictionary<string, LinkedListNode<Entry>>();
        private readonly LinkedList<Entry> _lru = new LinkedList<Entry>();
        private readonly Dictionary<string, UniTask<Texture2D>> _inFlight = new Dictionary<string, UniTask<Texture2D>>();
        private long _memoryBytes;
        private int _activeDownloads;

        public ImageCache(string directory, CancellationToken lifetime)
        {
            _directory = directory;
            _lifetime = lifetime;
        }

        public int CachedTextureCount => _entries.Count;
        public long MemoryBytes => _memoryBytes;

        // 이미지 ID와 크기로 텍스처를 가져온다. 실패하면 null을 돌려준다
        public async UniTask<Texture2D> GetAsync(string imageId, string size, CancellationToken cancellationToken)
        {
            // 이미지 ID가 없으면 플레이스홀더를 쓰게 null을 준다
            if (string.IsNullOrEmpty(imageId))
            {
                return null;
            }

            // 메모리에 있으면 가장 최근 사용으로 옮기고 돌려준다
            string key = size + "/" + imageId;
            if (_entries.TryGetValue(key, out LinkedListNode<Entry> node) && node.Value.Texture != null)
            {
                _lru.Remove(node);
                _lru.AddFirst(node);
                return node.Value.Texture;
            }

            // 같은 이미지를 받는 중이면 함께 기다린다
            if (!_inFlight.TryGetValue(key, out UniTask<Texture2D> task))
            {
                task = SharedTask.Share(LoadAsync(imageId, size, key));
                if (task.Status == UniTaskStatus.Pending)
                {
                    _inFlight[key] = task;
                }
            }

            return await task.AttachExternalCancellation(cancellationToken);
        }

        // 디스크 이미지 캐시를 지운다. 사용자 데이터는 건드리지 않는다
        public void ClearDisk()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }

            Directory.CreateDirectory(_directory);
        }

        // 디스크 캐시 크기를 바이트로 센다
        public long GetDiskBytes()
        {
            if (!Directory.Exists(_directory))
            {
                return 0;
            }

            long total = 0;
            foreach (string file in Directory.GetFiles(_directory, "*", SearchOption.AllDirectories))
            {
                total += new FileInfo(file).Length;
            }

            return total;
        }

        // 메모리에 올린 텍스처를 모두 해제한다
        public void Dispose()
        {
            foreach (Entry entry in _lru)
            {
                if (entry.Texture != null)
                {
                    UnityEngine.Object.Destroy(entry.Texture);
                }
            }

            _lru.Clear();
            _entries.Clear();
            _memoryBytes = 0;
        }

        // 디스크 캐시를 먼저 보고, 없으면 내려받아 저장한다
        private async UniTask<Texture2D> LoadAsync(string imageId, string size, string key)
        {
            try
            {
                // Mock 이미지는 네트워크 없이 만든다
                Texture2D texture;
                if (IgdbImage.IsMock(imageId))
                {
                    texture = CreateMockTexture(imageId);
                }
                else
                {
                    texture = await LoadFromDiskAsync(imageId, size) ?? await DownloadAsync(imageId, size);
                }

                if (texture != null)
                {
                    Remember(key, texture);
                }

                return texture;
            }
            finally
            {
                _inFlight.Remove(key);
            }
        }

        // 디스크에 저장된 jpg를 읽어 텍스처로 만든다
        private async UniTask<Texture2D> LoadFromDiskAsync(string imageId, string size)
        {
            string path = GetPath(imageId, size);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                // 파일 읽기는 스레드 풀에서, 텍스처 생성은 메인 스레드에서 한다
                byte[] bytes = await File.ReadAllBytesAsync(path, _lifetime);
                await UniTask.SwitchToMainThread(_lifetime);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (texture.LoadImage(bytes, true))
                {
                    texture.name = imageId;
                    return texture;
                }

                // 깨진 캐시 파일은 지우고 다시 받게 한다
                UnityEngine.Object.Destroy(texture);
                File.Delete(path);
            }
            catch (IOException)
            {
                // 읽기 실패는 다운로드로 대신한다
            }

            return null;
        }

        // 공식 이미지 주소에서 내려받아 디스크에 저장한다
        private async UniTask<Texture2D> DownloadAsync(string imageId, string size)
        {
            // 동시 다운로드 수를 제한한다
            while (_activeDownloads >= MaxConcurrentDownloads)
            {
                await UniTask.Yield(_lifetime);
            }

            _activeDownloads++;
            try
            {
                using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(IgdbImage.BuildUrl(imageId, size), true))
                {
                    request.timeout = 30;
                    try
                    {
                        await request.SendWebRequest().WithCancellation(_lifetime);
                    }
                    catch (UnityWebRequestException)
                    {
                        // 결과 값으로 실패를 가른다
                    }

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        Debug.LogWarning($"[GameAtlas] 이미지 다운로드 실패 {imageId} ({request.responseCode})");
                        return null;
                    }

                    // 원본 바이트를 디스크에 남기고 텍스처를 꺼낸다
                    TrySaveToDisk(GetPath(imageId, size), request.downloadHandler.data);
                    Texture2D texture = DownloadHandlerTexture.GetContent(request);
                    texture.name = imageId;
                    return texture;
                }
            }
            finally
            {
                _activeDownloads--;
            }
        }

        // 받은 바이트를 캐시 파일로 쓴다
        private static void TrySaveToDisk(string path, byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, bytes);
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"[GameAtlas] 이미지 캐시 저장 실패: {exception.Message}");
            }
        }

        // 메모리 캐시에 넣고 예산을 넘으면 오래된 것부터 해제한다
        private void Remember(string key, Texture2D texture)
        {
            // 새 항목을 맨 앞에 넣는다
            long bytes = (long)texture.width * texture.height * 4;
            LinkedListNode<Entry> node = _lru.AddFirst(new Entry { Key = key, Texture = texture, Bytes = bytes });
            _entries[key] = node;
            _memoryBytes += bytes;

            // 예산을 넘은 만큼 뒤에서 지운다
            while (_memoryBytes > MemoryBudgetBytes && _lru.Count > 1)
            {
                Entry last = _lru.Last.Value;
                _lru.RemoveLast();
                _entries.Remove(last.Key);
                _memoryBytes -= last.Bytes;
                UnityEngine.Object.Destroy(last.Texture);
            }
        }

        // 크기별 폴더 안의 캐시 파일 경로
        private string GetPath(string imageId, string size)
        {
            return Path.Combine(_directory, size, imageId + ".jpg");
        }

        // Mock 이미지 ID에서 색을 뽑아 단색 그라데이션 텍스처를 만든다
        private static Texture2D CreateMockTexture(string imageId)
        {
            // ID 해시로 색상을 정한다
            const int width = 64;
            const int height = 64;
            float hue = (Math.Abs(imageId.GetHashCode()) % 360) / 360f;
            Color top = Color.HSVToRGB(hue, 0.45f, 0.55f);
            Color bottom = Color.HSVToRGB(hue, 0.6f, 0.25f);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = imageId };
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                Color32 row = Color.Lerp(bottom, top, y / (float)(height - 1));
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = row;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        // LRU 목록의 항목
        private sealed class Entry
        {
            public string Key;
            public Texture2D Texture;
            public long Bytes;
        }
    }
}
