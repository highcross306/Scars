using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scars.UI.Kit
{
    // 마우스로 잡고 돌리는 다이얼 (UI02 ScarsSafeDialDrag와 같은 방식). 돌린 각도를 누적한다
    public class DialDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        // 돌릴 때마다 (누적 각도)
        public event Action<float> Turned;
        // 잡고 돌리기 시작할 때 (다이얼 소리)
        public event Action Began;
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
