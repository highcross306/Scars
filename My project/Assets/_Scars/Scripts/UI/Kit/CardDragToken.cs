using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Scars.UI.Kit
{
    // 카드(단서·도구)를 끌어서 놓는 토큰. 끄는 동안 반투명 복사본이 마우스를 따라간다
    public class CardDragToken : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("끌어 놓을 때 넘겨줄 카드 id (복제할 때 코드가 채운다)")]
        [FormerlySerializedAs("CardId")]
        [SerializeField] string cardId;

        public string CardId { get => cardId; internal set => cardId = value; }
        RectTransform _ghost;
        Canvas _canvas;
        // 이번 끌기에서 받는 곳에 놓였는지 (OnDrop이 OnEndDrag보다 먼저 온다)
        internal static bool DroppedOnTarget;

        public void OnBeginDrag(PointerEventData eventData)
        {
            DroppedOnTarget = false;
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas == null) return;
            _canvas = _canvas.rootCanvas;
            var copy = Instantiate(gameObject, _canvas.transform);
            Destroy(copy.GetComponent<CardDragToken>());
            foreach (var graphic in copy.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            var group = copy.AddComponent<CanvasGroup>();
            group.alpha = 0.8f;
            group.blocksRaycasts = false;
            _ghost = (RectTransform)copy.transform;
            _ghost.anchorMin = _ghost.anchorMax = new Vector2(0.5f, 0.5f);
            _ghost.sizeDelta = ((RectTransform)transform).rect.size;
            Move(eventData);
        }

        public void OnDrag(PointerEventData eventData) { Move(eventData); }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            // 받는 곳 밖에 놓으면 카드가 제자리로 돌아간다
            if (!DroppedOnTarget) Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiCancel);
        }

        void OnDisable()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
        }

        void Move(PointerEventData eventData)
        {
            if (_ghost == null || _canvas == null) return;
            var parent = (RectTransform)_canvas.transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, eventData.position,
                    _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera, out var local))
                _ghost.localPosition = local;
        }
    }
}
