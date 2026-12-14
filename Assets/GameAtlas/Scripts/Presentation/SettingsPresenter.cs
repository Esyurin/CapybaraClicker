using System;
using System.IO;
using Cysharp.Threading.Tasks;
using GameAtlas.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 설정 화면. 세션 인증 정보 입력·연결 테스트, 데이터 소스 전환, 캐시 관리를 맡는다
    public sealed class SettingsPresenter
    {
        private readonly GameAtlasUI _ui;
        private readonly GameAtlasServices _services;
        private readonly TextField _clientId;
        private readonly TextField _clientSecret;
        private readonly Label _status;
        private readonly Label _paths;
        private readonly Label _cache;
        private readonly Button _connect;
        private readonly Button _useLive;
        private readonly Button _useMock;

        public SettingsPresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;
            _services = ui.Services;

            // 요소를 찾는다
            _clientId = root.Q<TextField>("settings-client-id");
            _clientSecret = root.Q<TextField>("settings-client-secret");
            _status = root.Q<Label>("settings-status");
            _paths = root.Q<Label>("settings-paths");
            _cache = root.Q<Label>("settings-cache");
            _connect = root.Q<Button>("settings-connect");
            _useLive = root.Q<Button>("settings-use-live");
            _useMock = root.Q<Button>("settings-use-mock");

            // 버튼을 연결한다
            _connect.clicked += () => GameAtlasUI.Run(ConnectAsync());
            root.Q<Button>("settings-env").clicked += ReloadEnvironment;
            root.Q<Button>("settings-clear").clicked += ClearCredentials;
            _useLive.clicked += UseLive;
            _useMock.clicked += () => _services.Catalog.SetUseMock(true);
            root.Q<Button>("settings-clear-cache").clicked += ClearCache;
            root.Q<Button>("settings-open-folder").clicked += () => Application.OpenURL("file:///" + AppPaths.Root.Replace('\\', '/'));
            _services.Catalog.SourceChanged += RefreshModeButtons;
        }

        // 화면을 열 때 현재 상태를 채운다
        public void Show()
        {
            // 입력칸에는 Client ID만 보이고 Secret은 비워 둔다
            _clientId.SetValueWithoutNotify(_services.Credentials.ClientId);
            _clientSecret.SetValueWithoutNotify("");
            SetStatus(DescribeCredentials(), null);
            _paths.text = $"사용자 데이터: {AppPaths.Data}\n이미지 캐시: {AppPaths.ImageCache}\n메타데이터 캐시: {AppPaths.MetadataCache}";
            RefreshCache();
            RefreshModeButtons();
        }

        // 입력한 값으로 토큰을 받고 IGDB에 작은 요청을 보내 확인한다
        private async UniTask ConnectAsync()
        {
            // 새로 입력한 Secret이 있으면 세션 인증 정보로 바꾼다
            string secret = _clientSecret.value;
            if (!string.IsNullOrWhiteSpace(secret) || _clientId.value != _services.Credentials.ClientId)
            {
                _services.Credentials.Set(_clientId.value, string.IsNullOrWhiteSpace(secret) ? _services.Credentials.ClientSecret : secret, "직접 입력(세션)");
            }

            _clientSecret.SetValueWithoutNotify("");
            if (!_services.Credentials.IsComplete)
            {
                SetStatus("Client ID와 Client Secret을 모두 입력하세요.", false);
                return;
            }

            // 토큰과 게임 한 건 조회로 연결을 확인한다
            _connect.SetEnabled(false);
            SetStatus("연결 확인 중...", null);
            try
            {
                await _services.Auth.GetTokenAsync(_services.Lifetime);
                await _services.Igdb.PostAsync("games", "fields name;limit 1;", _services.Lifetime);
                SetStatus($"연결되었습니다. 토큰 만료: {_services.Auth.ExpiresAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}", true);
                _services.Catalog.SetUseMock(false);
                _ui.ShowToast("IGDB에 연결되었습니다");
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                SetStatus(exception.Message, false);
            }
            finally
            {
                _connect.SetEnabled(true);
            }
        }

        // 환경 변수를 다시 읽는다
        private void ReloadEnvironment()
        {
            if (_services.Credentials.TryLoadFromEnvironment())
            {
                _clientId.SetValueWithoutNotify(_services.Credentials.ClientId);
                SetStatus("환경 변수에서 인증 정보를 읽었습니다. \"연결 테스트\"를 누르세요.", null);
            }
            else
            {
                SetStatus("환경 변수 IGDB_CLIENT_ID, IGDB_CLIENT_SECRET을 찾지 못했습니다. 환경 변수를 바꿨다면 Unity/앱을 다시 실행해야 할 수 있습니다.", false);
            }
        }

        // 메모리의 인증 정보를 지우고 Mock으로 돌아간다
        private void ClearCredentials()
        {
            _services.Credentials.Clear();
            _clientId.SetValueWithoutNotify("");
            _clientSecret.SetValueWithoutNotify("");
            _services.Catalog.SetUseMock(true);
            SetStatus("인증 정보를 지웠습니다.", null);
        }

        // 인증 정보가 있을 때만 실제 API로 바꾼다
        private void UseLive()
        {
            if (!_services.Credentials.IsComplete)
            {
                SetStatus("실제 IGDB를 쓰려면 먼저 인증 정보를 입력하세요.", false);
                return;
            }

            _services.Catalog.SetUseMock(false);
        }

        // 이미지·메타데이터 캐시를 지운다. 사용자 데이터(Data)는 그대로 둔다
        private void ClearCache()
        {
            try
            {
                _services.Images.ClearDisk();
                if (Directory.Exists(AppPaths.MetadataCache))
                {
                    Directory.Delete(AppPaths.MetadataCache, true);
                }

                AppPaths.EnsureCreated();
                _services.Igdb.ClearCache();
                _services.Catalog.ClearMemoryCache();
                _ui.ShowToast("캐시를 삭제했습니다. 저장한 레퍼런스는 그대로입니다.");
            }
            catch (IOException exception)
            {
                _ui.ShowToast("캐시 삭제 실패: " + exception.Message, true);
            }

            RefreshCache();
        }

        private void RefreshCache()
        {
            double diskMb = _services.Images.GetDiskBytes() / (1024.0 * 1024.0);
            double memoryMb = _services.Images.MemoryBytes / (1024.0 * 1024.0);
            _cache.text = $"디스크 이미지 캐시 {diskMb:0.0} MB · 메모리 텍스처 {_services.Images.CachedTextureCount}개 ({memoryMb:0.0} MB)";
        }

        private void RefreshModeButtons()
        {
            bool mock = _services.Catalog.UseMock;
            _useLive.EnableInClassList("primary", !mock);
            _useMock.EnableInClassList("primary", mock);
        }

        private string DescribeCredentials()
        {
            if (!_services.Credentials.IsComplete)
            {
                return "인증 정보 없음 · 지금은 " + (_services.Catalog.UseMock ? "Mock 모드" : "IGDB 모드(인증 필요)");
            }

            string token = _services.Auth.HasValidToken ? $" · 토큰 만료 {_services.Auth.ExpiresAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}" : " · 토큰 미발급";
            return $"인증 정보 출처: {_services.Credentials.Source}{token}";
        }

        // 상태 문구와 색을 바꾼다. ok가 null이면 중립색이다
        private void SetStatus(string text, bool? ok)
        {
            _status.text = text;
            _status.EnableInClassList("ok", ok == true);
            _status.EnableInClassList("error", ok == false);
        }
    }
}
