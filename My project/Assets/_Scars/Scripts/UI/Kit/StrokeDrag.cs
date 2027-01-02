namespace Scars.UI.Kit
{
    // 한 방향으로 끌어 당기기 (피아노 줄 당김 궤적). 끄는 동안 가로 이동량을, 놓을 때 최종 이동량을 알린다 (오른쪽 +)
    public class StrokeDrag : UnityEngine.MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler,
        UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler
    {
        public event System.Action<float> Dragging;
        public event System.Action<float> Released;
        // 끌기 시작할 때 (줄 긁힘·솔질 소리)
        public event System.Action Began;
        UnityEngine.Vector2 _start;

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _start = eventData.pressPosition;
            Began?.Invoke();
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData) { Dragging?.Invoke(Delta(eventData)); }

        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData) { Released?.Invoke(Delta(eventData)); }

        // 화면 픽셀 → 이 Canvas의 배치 단위(1920×1080 기준). 16:9가 아닌 화면에서도 그려지는 줄이 커서와 맞는다
        float Delta(UnityEngine.EventSystems.PointerEventData eventData)
        {
            var canvas = GetComponentInParent<UnityEngine.Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            return (eventData.position.x - _start.x) / (scale > 0f ? scale : 1f);
        }
    }
}
