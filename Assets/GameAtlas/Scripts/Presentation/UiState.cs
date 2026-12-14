using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 로딩·빈 결과·오류를 보여 주는 상태 패널 하나를 다루는 도우미
    public sealed class UiState
    {
        private readonly VisualElement _panel;
        private readonly Label _title;
        private readonly Label _text;
        private readonly Button _action;

        public UiState(VisualElement root, string prefix, string actionName = null)
        {
            _panel = root.Q(prefix + "-state");
            _title = root.Q<Label>(prefix + "-state-title");
            _text = root.Q<Label>(prefix + "-state-text");
            _action = actionName == null ? null : root.Q<Button>(actionName);
        }

        // 패널을 숨긴다
        public void Hide()
        {
            _panel.RemoveFromClassList("visible");
        }

        // 로딩 문구를 보인다
        public void Loading(string text = "불러오는 중...")
        {
            Show(text, "", false, false);
        }

        // 빈 결과 문구를 보인다
        public void Empty(string title, string text, bool showAction = false)
        {
            Show(title, text, false, showAction);
        }

        // 오류 문구를 보인다
        public void Error(string text, bool showAction = true)
        {
            Show("문제가 생겼습니다", text, true, showAction);
        }

        private void Show(string title, string text, bool isError, bool showAction)
        {
            // 문구와 오류 표시를 바꾸고 패널을 보인다
            _title.text = title;
            _text.text = text;
            _text.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            _panel.EnableInClassList("error", isError);
            if (_action != null)
            {
                _action.style.display = showAction ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _panel.AddToClassList("visible");
        }
    }
}
