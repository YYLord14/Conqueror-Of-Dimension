using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ConquerorOfDimension.UI
{
    public class GridCellHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public int gridX;
        public int gridY;

        private Action<int, int> onEnter;
        private Action onExit;
        private Action<int, int> onClick;

        public void Initialize(int x, int y, Action<int, int> onEnter, Action onExit, Action<int, int> onClick)
        {
            gridX = x;
            gridY = y;
            this.onEnter = onEnter;
            this.onExit = onExit;
            this.onClick = onClick;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            onEnter?.Invoke(gridX, gridY);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            onExit?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            onClick?.Invoke(gridX, gridY);
        }
    }
}
