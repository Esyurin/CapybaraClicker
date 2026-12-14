using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // 반복해서 찍어 내는 UXML 템플릿 묶음. 인스펙터에서 연결한다
    [Serializable]
    public sealed class UiTemplates
    {
        [SerializeField] private VisualTreeAsset _gameCard;
        [SerializeField] private VisualTreeAsset _imageTile;
        [SerializeField] private VisualTreeAsset _referenceItem;
        [SerializeField] private VisualTreeAsset _listItem;
        [SerializeField] private VisualTreeAsset _factRow;

        public VisualElement GameCard() => Create(_gameCard);
        public VisualElement ImageTile() => Create(_imageTile);
        public VisualElement ReferenceItem() => Create(_referenceItem);
        public VisualElement ListItem() => Create(_listItem);
        public VisualElement FactRow() => Create(_factRow);

        // 템플릿을 찍고 TemplateContainer를 벗긴 첫 요소를 돌려준다
        private static VisualElement Create(VisualTreeAsset asset)
        {
            TemplateContainer container = asset.Instantiate();
            return container.childCount == 1 ? container[0] : container;
        }
    }
}
