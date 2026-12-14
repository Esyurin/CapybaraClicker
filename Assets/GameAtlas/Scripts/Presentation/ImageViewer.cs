using System;
using System.Collections.Generic;
using System.Threading;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 이미지 확대 보기 오버레이. 고해상도 이미지와 원본 게임 정보를 보이고 앞뒤로 넘긴다
    public sealed class ImageViewer : IDisposable
    {
        private readonly GameAtlasUI _ui;
        private readonly VisualElement _overlay;
        private readonly VisualElement _stage;
        private readonly Label _title;
        private readonly Label _meta;
        private readonly Button _prev;
        private readonly Button _next;
        private readonly Button _sourceButton;

        private List<MediaAsset> _items = new List<MediaAsset>();
        private int _index;
        private string _sourceUrl;
        private CancellationTokenSource _cts;

        public ImageViewer(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;

            // 요소를 찾고 버튼을 연결한다
            _overlay = root.Q("viewer");
            _stage = root.Q("viewer-stage");
            _title = root.Q<Label>("viewer-title");
            _meta = root.Q<Label>("viewer-meta");
            _prev = root.Q<Button>("viewer-prev");
            _next = root.Q<Button>("viewer-next");
            _sourceButton = root.Q<Button>("viewer-source");
            _prev.clicked += () => Step(-1);
            _next.clicked += () => Step(1);
            root.Q<Button>("viewer-close").clicked += Close;
            root.Q<Button>("viewer-save").clicked += () => ImageTileFactory.OpenSave(_ui, Current, _sourceUrl);
            root.Q<Button>("viewer-detail").clicked += OpenGame;
            _sourceButton.clicked += OpenOriginal;
            root.Q("viewer-loading").RemoveFromHierarchy();
        }

        public bool IsOpen => _overlay.ClassListContains("visible");
        private MediaAsset Current => _items[_index];

        // 목록과 시작 위치로 확대 보기를 연다
        public void Open(List<MediaAsset> items, int index, string sourceUrl)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            _items = items;
            _index = Mathf.Clamp(index, 0, items.Count - 1);
            _sourceUrl = sourceUrl;
            _overlay.AddToClassList("visible");
            ShowCurrent();
        }

        // 앞뒤 이미지로 넘긴다
        public void Step(int delta)
        {
            if (!IsOpen || _items.Count == 0)
            {
                return;
            }

            _index = (_index + delta + _items.Count) % _items.Count;
            ShowCurrent();
        }

        // 닫고 고해상도 로딩을 취소한다
        public void Close()
        {
            _cts?.Cancel();
            _overlay.RemoveFromClassList("visible");
            _stage.style.backgroundImage = StyleKeyword.Null;
        }

        public void Dispose()
        {
            _cts?.Cancel();
        }

        // 지금 이미지를 1080p로 불러오고 정보를 채운다
        private void ShowCurrent()
        {
            // 이전 로딩을 취소하고 새로 불러온다
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            MediaAsset asset = Current;
            UiImage.Bind(_stage, _ui.Services.Images, asset.ImageId, IgdbImage.Hd, _cts.Token);

            // 원본 게임 정보와 위치를 보인다
            bool mock = IgdbImage.IsMock(asset.ImageId);
            _title.text = asset.GameName;
            string size = asset.Width > 0 ? $" · 원본 {asset.Width}×{asset.Height}" : "";
            _meta.text = $"{ImageTileFactory.KindLabel(asset.Kind)}{size} · {_index + 1}/{_items.Count} · {(mock ? "MOCK 이미지(실제 아님)" : "출처: IGDB")} · ←/→ 이동";
            bool many = _items.Count > 1;
            _prev.style.display = many ? DisplayStyle.Flex : DisplayStyle.None;
            _next.style.display = many ? DisplayStyle.Flex : DisplayStyle.None;
            _sourceButton.SetEnabled(!mock);
        }

        // 원본 게임 상세로 간다
        private void OpenGame()
        {
            long gameId = Current.GameId;
            Close();
            _ui.OpenDetail(gameId);
        }

        // 원본 크기 이미지를 브라우저로 연다
        private void OpenOriginal()
        {
            if (!IgdbImage.IsMock(Current.ImageId))
            {
                Application.OpenURL(IgdbImage.BuildUrl(Current.ImageId, "original"));
            }
        }
    }
}
