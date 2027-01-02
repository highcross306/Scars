using System;
using Scars.Data;
using Scars.UI.Kit;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Study
{
    // 서재 그림 위 조사 대상 하나의 배치 (UI01 ClueAnchors.csv와 같은 표기: 그림 기준 %, y는 위에서부터)
    [Serializable]
    public class StudySpotLayout
    {
        [SerializeField] InspectableData inspectable;
        [Tooltip("중심 x (%)")] [SerializeField] float centerX;
        [Tooltip("중심 y (%, 위에서부터)")] [SerializeField] float centerY;
        [Tooltip("폭 (%)")] [SerializeField] float width = 10f;
        [Tooltip("높이 (%)")] [SerializeField] float height = 10f;

        public InspectableData Inspectable => inspectable;
        public float CenterX => centerX;
        public float CenterY => centerY;
        public float Width => width;
        public float Height => height;

        public StudySpotLayout() { }

        public StudySpotLayout(InspectableData inspectable, float centerX, float centerY, float width, float height)
        {
            this.inspectable = inspectable;
            this.centerX = centerX;
            this.centerY = centerY;
            this.width = width;
            this.height = height;
        }
    }

    // 조사 대상 하나. 호버 영역은 두 가지:
    // · 원(circular, 단서): 마우스가 원 가까이 와야 초점 고리가 보이고, 고리 원 안을 정확히 눌러야 조사한다 (밖을 누르면 아래로 지나간다)
    // · 문(서재 나가기): 문 그림 모양 안에서만 호버·클릭. 고리 없이 안내 글자가 커서를 따라다니고, 문을 벗어나면 사라진다
    // Space를 누르는 동안에는 모든 단서의 고리가 보인다. 발견하기 전에는 이름이 보이지 않는다
    public class StudySpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ICanvasRaycastFilter
    {
        // 고리가 보이기 시작하는 거리 (고리 반지름의 배수)
        const float ShowRadiusScale = 1.6f;

        GameObject _ring;
        RectTransform _ringRect;
        GameObject _tooltip;
        RectTransform _tooltipRect;
        bool _hovering;
        bool _near;
        bool _hint;
        bool _circular;
        Vector2[] _outline;
        Func<Vector2, bool> _excluded;

        public InspectableData Inspectable { get; private set; }
        public event Action<StudySpot> Clicked;
        Func<bool> _canInteract;

        // 지금 누를 수 있는지 정하는 조건 (null이면 항상). 조건이 거짓이면 고리·안내도 숨긴다
        public void SetInteractCondition(Func<bool> canInteract) { _canInteract = canInteract; }

        bool Interactable => _canInteract == null || _canInteract();

        // 원 모양 조사 대상 (단서): 안내 글자 없이 고리만
        public static StudySpot CreateCircle(Transform parent, string name, Action<RectTransform> place)
        {
            var spot = CreateArea(parent, name, place);
            spot._circular = true;
            var ring = UIKit.Image("FocusRing", spot.transform, ScarsArt.FocusRing, Color.white);
            ring.type = Image.Type.Simple;
            ring.preserveAspect = true;
            UIKit.Anchor(ring, 0.3f, 0.3f, 0.7f, 0.7f);
            spot._ring = ring.gameObject;
            spot._ringRect = ring.rectTransform;
            spot.Refresh();
            return spot;
        }

        // 서재 문: outline은 그림 기준 %(y는 위에서부터)의 꼭짓점. excluded가 참인 자리(단서 근처)는 문으로 치지 않는다
        public static StudySpot CreateDoor(Transform parent, string name, Vector2[] outline, string tooltip, Func<Vector2, bool> excluded)
        {
            var spot = CreateArea(parent, name, rt => UIKit.Stretch(rt));
            spot._outline = outline;
            spot._excluded = excluded;

            var tip = UIKit.Image("Tooltip", spot.transform, ScarsArt.ButtonNormal, Color.white);
            spot._tooltipRect = tip.rectTransform;
            spot._tooltipRect.anchorMin = spot._tooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
            spot._tooltipRect.pivot = new Vector2(0f, 1f);
            spot._tooltipRect.sizeDelta = new Vector2(180f, 52f);
            var label = UIKit.Text("Label", tip.transform, tooltip, 20, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Stretch(label.rectTransform, 8f, 2f);
            spot._tooltip = tip.gameObject;
            spot.Refresh();
            return spot;
        }

        static StudySpot CreateArea(Transform parent, string name, Action<RectTransform> place)
        {
            var area = UIKit.Image(name, parent, (Sprite)null, new Color(1f, 1f, 1f, 0.003f), true);
            place(area.rectTransform);
            return area.gameObject.AddComponent<StudySpot>();
        }

        public void Bind(InspectableData inspectable) { Inspectable = inspectable; }

        public void SetHint(bool on)
        {
            if (_hint == on) return;
            _hint = on;
            Refresh();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovering = true;
            if (!_circular) PlayHover();
            Refresh();
        }

        // 커서가 새 항목에 들어올 때만 (원은 고리가 보이기 시작할 때). 조사할 수 없을 때·터치는 생략
        void PlayHover()
        {
            if (Input.touchCount > 0 || !Interactable) return;
            Scars.Audio.AudioManager.PlayLight(Scars.Audio.SoundIds.UiHover);
        }
        public void OnPointerExit(PointerEventData eventData) { _hovering = false; Refresh(); }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (!Interactable) return;
            if (_circular && !InCircle(eventData.position, RingRadius)) return;
            Clicked?.Invoke(this);
        }

        // 원은 고리 원 안에서만, 문은 문 그림 안에서만 마우스를 받는다 (그 밖은 아래로 지나간다)
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (_circular) return InCircle(screenPoint, RingRadius);
            return _outline == null || InDoor(screenPoint);
        }

        // 고리가 보이는 거리 안인지 (단서)
        public bool IsNear(Vector2 screenPoint) { return InCircle(screenPoint, RingRadius * ShowRadiusScale); }

        bool InDoor(Vector2 screenPoint)
        {
            if (_excluded != null && _excluded(screenPoint)) return false;
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, null, out var local)) return false;
            var r = rt.rect;
            if (r.width <= 0f || r.height <= 0f) return false;
            return Contains(_outline, new Vector2((local.x - r.xMin) / r.width * 100f, (r.yMax - local.y) / r.height * 100f));
        }

        // 점이 다각형 안에 있는지
        internal static bool Contains(Vector2[] outline, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                var a = outline[i];
                var b = outline[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }

        // 안내 글자를 커서 오른쪽 아래에 둔다. 그림 밖으로 나가지 않게 안쪽으로 민다
        void FollowCursor()
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Input.mousePosition, null, out var local)) return;
            var r = rt.rect;
            var size = _tooltipRect.rect.size;
            float x = Mathf.Clamp(local.x + 22f, r.xMin, r.xMax - size.x);
            float y = Mathf.Clamp(local.y - 22f, r.yMin + size.y, r.yMax);
            _tooltipRect.anchoredPosition = new Vector2(x, y) - r.center;
        }

        // 숨겨지는 동안에는 나감 알림이 오지 않는다: 다시 켜졌을 때 안내가 남아 있지 않게
        void OnDisable()
        {
            _hovering = _near = false;
            Refresh();
        }

        void Update()
        {
            if (_circular)
            {
                bool near = IsNear(Input.mousePosition);
                if (near != _near)
                {
                    _near = near;
                    if (near) PlayHover();
                    Refresh();
                }
            }
            // 대화·팝업이 뜨면 호버 표시를 끈다
            if (_hovering || _hint || _near) Refresh();
        }

        // 고리 그림의 반지름 (화면에 그려진 크기, 이 영역의 로컬 단위)
        float RingRadius
        {
            get
            {
                if (_ringRect == null) return 0f;
                var r = _ringRect.rect;
                return Mathf.Min(r.width, r.height) * 0.5f;
            }
        }

        bool InCircle(Vector2 screenPoint, float radius)
        {
            if (_ringRect == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_ringRect, screenPoint, null, out var local)) return false;
            return (local - _ringRect.rect.center).sqrMagnitude <= radius * radius;
        }

        void Refresh()
        {
            bool active = Interactable;
            if (_ring != null) _ring.SetActive(active && (_hint || _near));
            if (_tooltip == null) return;
            bool show = active && _hovering;
            if (show) FollowCursor();
            _tooltip.SetActive(show);
        }
    }
}
