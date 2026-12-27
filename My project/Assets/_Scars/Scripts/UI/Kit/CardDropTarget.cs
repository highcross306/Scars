using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scars.UI.Kit
{
    // 카드를 받는 영역 (UI 그래픽에 raycastTarget이 켜져 있어야 한다)
    public class CardDropTarget : MonoBehaviour, IDropHandler
    {
        public Action<string> Dropped;

        public void OnDrop(PointerEventData eventData)
        {
            var token = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CardDragToken>() : null;
            if (token == null || string.IsNullOrEmpty(token.CardId)) return;
            CardDragToken.DroppedOnTarget = true;
            Dropped?.Invoke(token.CardId);
        }
    }
}
