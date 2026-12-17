using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ConquerorOfDimension.UI
{
    public class SettlementDragButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private SettlementType settlementType;
        private Action<SettlementType> onBeginDrag;
        private Action<Vector2> onDrag;
        private Action<SettlementType, Vector2> onEndDrag;

        public void Initialize(
            SettlementType type,
            Action<SettlementType> onBeginDrag,
            Action<Vector2> onDrag,
            Action<SettlementType, Vector2> onEndDrag)
        {
            settlementType = type;
            this.onBeginDrag = onBeginDrag;
            this.onDrag = onDrag;
            this.onEndDrag = onEndDrag;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            onBeginDrag?.Invoke(settlementType);
        }

        public void OnDrag(PointerEventData eventData)
        {
            onDrag?.Invoke(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            onEndDrag?.Invoke(settlementType, eventData.position);
        }
    }
}
