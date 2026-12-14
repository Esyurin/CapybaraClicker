using System.Collections.Generic;
using System.Threading;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 스크린샷·아트워크 타일을 만드는 도우미. 상세와 Archive가 함께 쓴다
    public static class ImageTileFactory
    {
        // 타일을 만들고, 누르면 확대 보기, 저장 버튼은 이미지 레퍼런스 저장을 연다
        public static VisualElement Create(GameAtlasUI ui, MediaAsset asset, List<MediaAsset> gallery, string sourceUrl, CancellationToken token)
        {
            // 템플릿에 종류와 출처를 채운다
            VisualElement tile = ui.Templates.ImageTile();
            Label badge = tile.Q<Label>("badge");
            badge.text = KindLabel(asset.Kind);
            badge.AddToClassList(asset.Kind == MediaKind.Artwork ? "artwork" : "screenshot");
            tile.Q<Label>("caption").text = asset.Width > 0 ? $"{asset.GameName} · {asset.Width}×{asset.Height}" : asset.GameName;
            UiImage.Bind(tile.Q("image"), ui.Services.Images, asset.ImageId, IgdbImage.ThumbnailSize(asset.Kind), token);

            // 확대 보기와 저장을 연결한다
            tile.RegisterCallback<ClickEvent>(_ => ui.Viewer.Open(gallery, gallery.IndexOf(asset), sourceUrl));
            Button save = tile.Q<Button>("save");
            save.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
            save.clicked += () => OpenSave(ui, asset, sourceUrl);
            return tile;
        }

        // 이미지 레퍼런스 저장 대화상자를 연다
        public static void OpenSave(GameAtlasUI ui, MediaAsset asset, string sourceUrl)
        {
            Reference draft = ReferenceFactory.ForImage(asset, sourceUrl, ui.Services.Catalog.UseMock);
            ui.SaveDialog.Open(draft, $"{KindLabel(asset.Kind)} · {asset.GameName}");
        }

        public static string KindLabel(MediaKind kind)
        {
            return kind switch
            {
                MediaKind.Artwork => "아트워크",
                MediaKind.Screenshot => "스크린샷",
                _ => "커버"
            };
        }
    }
}
