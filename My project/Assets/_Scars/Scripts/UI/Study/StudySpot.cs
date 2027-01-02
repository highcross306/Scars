using System;
using Scars.Data;
using Scars.UI.Kit;
using TMPro;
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
    // · 사각형(서재 문): 영역 전체가 호버·클릭, 호버하면 안내 글자
    // Space를 누르는 동안에는 모든 단서의 고리가 보인다. 발견하기 전에는 이름이 보이지 않는다
    public class StudySpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ICanvasRaycastFilter
    {
        // 고리가 보이기 시작하는 거리 (고리 반지름의 배수)
        const float ShowRadiusScale = 1.6f;

        GameObject _ring;
        RectTransform _ringRect;
        GameObject _tooltip;
        TMP_Text _tooltipText;
        bool _hovering;
        bool _near;
        bool _hint;
        bool _circular;

        public InspectableData Inspectable { get; private set; }
        public event Action<StudySpot> Clicked;
        Func<bool> _canInteract;

        // 지금 누를 수 있는지 정하는 조건 (null이면 항상). 조건이 거짓이면 고리·안내도 숨긴다
        public void SetInteractCondition(Func<bool> canInteract) { _canInteract = canInteract; }

        bool Interactable => _canInteract == null || _canInteract();

        // 원 모양 조사 대상 (단서): 안내 글자 없이 고리만
        public static StudySpot CreateCircle(Transform parent, string name, Action<RectTransform> place)
        {
            var spot = Create(parent, name, place, null);
            spot._circular = true;
            spot.Refresh();
            return spot;
        }

        public static StudySpot Create(Transform parent, string name, Action<RectTransform> place, string tooltip)
        {
            var area = UIKit.Image(name, parent, (Sprite)null, new Color(1f, 1f, 1f, 0.003f), true);
            place(area.rectTransform);
            var spot = area.gameObject.AddComponent<StudySpot>();

            var ring = UIKit.Image("FocusRing", area.transform, ScarsArt.FocusRing, Color.white);
            ring.type = Image.Type.Simple;
            ring.preserveAspect = true;
            UIKit.Anchor(ring, 0.3f, 0.3f, 0.7f, 0.7f);
            spot._ring = ring.gameObject;
            spot._ringRect = ring.rectTransform;
            if (tooltip == null)
            {
                spot.Refresh();
                return spot;
            }

            var tip = UIKit.Image("Tooltip", area.transform, ScarsArt.ButtonNormal, Color.white);
            var tipRect = tip.rectTransform;
            // 안내 글은 영역 오른쪽에 (문 위·아래는 열쇠구멍 실·약병 조사 지점이라 가리지 않게)
            tipRect.anchorMin = tipRect.anchorMax = new Vector2(0.5f, 0.5f);
            tipRect.pivot = new Vector2(0.5f, 0.5f);
            tipRect.sizeDelta = new Vector2(220f, 52f);
            tipRect.anchoredPosition = new Vector2(0f, -48f);
            spot._tooltipText = UIKit.Text("Label", tip.transform, tooltip, 20, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Stretch(spot._tooltipText.rectTransform, 8f, 2f);
            spot._tooltip = tip.gameObject;

            spot.Refresh();
            return spot;
        }

        public void Bind(InspectableData inspectable) { Inspectable = inspectable; }

        public void SetTooltip(string text)
        {
            if (_tooltipText != null) _tooltipText.text = text;
        }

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

        // 원 모양이면 고리 원 안에서만 클릭을 받는다 (그 밖은 아래 그림·서재 문으로 지나간다)
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            return !_circular || InCircle(screenPoint, RingRadius);
        }

        void Update()
        {
            if (_circular)
            {
                bool near = InCircle(Input.mousePosition, RingRadius * ShowRadiusScale);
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
            bool focus = _circular ? _near : _hovering;
            if (_ring != null) _ring.SetActive(active && (_hint || focus));
            if (_tooltip != null) _tooltip.SetActive(active && (!_circular || _hovering));
        }
    }
}
