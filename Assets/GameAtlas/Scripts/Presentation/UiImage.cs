using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameAtlas.Infrastructure.Caching;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // VisualElement 배경에 캐시 이미지를 비동기로 채우고, 로딩·실패 동안 플레이스홀더를 보이는 도우미
    public static class UiImage
    {
        private const string PlaceholderName = "img-placeholder";

        // 요소에 이미지를 연결한다. 토큰이 취소되면 결과를 버린다
        public static void Bind(VisualElement target, ImageCache cache, string imageId, string size, CancellationToken cancellationToken)
        {
            BindAsync(target, cache, imageId, size, cancellationToken).Forget();
        }

        private static async UniTaskVoid BindAsync(VisualElement target, ImageCache cache, string imageId, string size, CancellationToken cancellationToken)
        {
            // 플레이스홀더를 먼저 보인다
            target.style.backgroundImage = StyleKeyword.Null;
            target.RemoveFromClassList("img-failed");
            if (string.IsNullOrEmpty(imageId))
            {
                SetPlaceholder(target, "이미지 없음", "img-failed");
                return;
            }

            SetPlaceholder(target, "", "img-loading");

            // 캐시에서 텍스처를 받는다
            Texture2D texture;
            try
            {
                texture = await cache.GetAsync(imageId, size, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[GameAtlas] 이미지 로드 오류 {imageId}: {exception.Message}");
                texture = null;
            }

            // 그사이 다른 이미지로 바뀌었으면 버린다
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            if (texture == null)
            {
                SetPlaceholder(target, "이미지를 불러오지 못했습니다", "img-failed");
                return;
            }

            target.RemoveFromClassList("img-loading");
            target.Q<Label>(PlaceholderName)?.RemoveFromHierarchy();
            target.style.backgroundImage = new StyleBackground(Background.FromTexture2D(texture));
        }

        // 플레이스홀더 문구와 상태 클래스를 붙인다
        private static void SetPlaceholder(VisualElement target, string text, string stateClass)
        {
            Label label = target.Q<Label>(PlaceholderName);
            if (label == null)
            {
                label = new Label { name = PlaceholderName, pickingMode = PickingMode.Ignore };
                label.AddToClassList("img-placeholder-label");
                target.Add(label);
            }

            label.text = text;
            target.RemoveFromClassList("img-loading");
            target.AddToClassList(stateClass);
        }
    }
}
