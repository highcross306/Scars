using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scars.UI.Kit
{
    // 카드(단서·도구)를 끌어서 놓는 토큰. 끄는 동안 반투명 복사본이 마우스를 따라간다
    public class CardDragToken : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string CardId;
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

    // 마우스로 잡고 돌리는 다이얼 (UI02 ScarsSafeDialDrag와 같은 방식). 돌린 각도를 누적한다
    public class DialDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public Action<float> Turned;
        // 잡고 돌리기 시작할 때 (다이얼 소리)
        public Action Began;
        public float TotalDegrees { get; private set; }
        float _lastAngle;

        public void ResetTotal()
        {
            TotalDegrees = 0f;
            transform.localRotation = Quaternion.identity;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _lastAngle = AngleOf(eventData);
            Began?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            float angle = AngleOf(eventData);
            float delta = Mathf.DeltaAngle(_lastAngle, angle);
            _lastAngle = angle;
            transform.Rotate(0f, 0f, delta);
            TotalDegrees += Mathf.Abs(delta);
            Turned?.Invoke(TotalDegrees);
        }

        float AngleOf(PointerEventData eventData)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, transform.position);
            Vector2 v = eventData.position - center;
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        }
    }
}

namespace Scars.UI.Kit
{
    // 한 방향으로 끌어 당기기 (피아노 줄 당김 궤적). 끄는 동안 가로 이동량을, 놓을 때 최종 이동량을 알린다 (오른쪽 +)
    public class StrokeDrag : UnityEngine.MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public System.Action<float> Dragging;
        public System.Action<float> Released;
        // 끌기 시작할 때 (줄 긁힘·솔질 소리)
        public System.Action Began;
        UnityEngine.Vector2 _start;

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _start = eventData.position;
            Began?.Invoke();
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData) { Dragging?.Invoke(Delta(eventData)); }

        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData) { Released?.Invoke(Delta(eventData)); }

        // 화면 크기와 상관없이 1920 기준 픽셀로
        float Delta(UnityEngine.EventSystems.PointerEventData eventData)
        {
            float scale = UnityEngine.Screen.width > 0 ? 1920f / UnityEngine.Screen.width : 1f;
            return (eventData.position.x - _start.x) * scale;
        }
    }
}
