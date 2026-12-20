using System;
using Scars.Data;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scars.UI.Study
{
    // 서재 그림 위 조사 대상 하나의 배치 (UI01 ClueAnchors.csv와 같은 표기: 그림 기준 %, y는 위에서부터)
    [Serializable]
    public class StudySpotLayout
    {
        public InspectableData inspectable;
        [Tooltip("중심 x (%)")] public float centerX;
        [Tooltip("중심 y (%, 위에서부터)")] public float centerY;
        [Tooltip("폭 (%)")] public float width = 10f;
        [Tooltip("높이 (%)")] public float height = 10f;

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

    // 투명한 클릭 영역. 호버하면 초점 고리와 "조사하기", Space를 누르는 동안 모든 대상의 고리가 보인다 (UI01 방식)
    // 발견하기 전에는 이름이 보이지 않는다
    public class StudySpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        GameObject _ring;
        GameObject _tooltip;
        Text _tooltipText;
        bool _hovering;
        bool _hint;

        public InspectableData Inspectable { get; private set; }
        public Func<bool> CanInteract;
        public event Action<StudySpot> Clicked;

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

            var tip = UIKit.Image("Tooltip", area.transform, ScarsArt.ButtonNormal, Color.white);
            var tipRect = tip.rectTransform;
            tipRect.anchorMin = tipRect.anchorMax = new Vector2(0.5f, 1f);
            tipRect.pivot = new Vector2(0.5f, 0f);
            tipRect.sizeDelta = new Vector2(220f, 52f);
            tipRect.anchoredPosition = new Vector2(0f, 6f);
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

        public void OnPointerEnter(PointerEventData eventData) { _hovering = true; Refresh(); }
        public void OnPointerExit(PointerEventData eventData) { _hovering = false; Refresh(); }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (CanInteract != null && !CanInteract()) return;
            Clicked?.Invoke(this);
        }

        void Update()
        {
            // 대화·팝업이 뜨면 호버 표시를 끈다
            if (_hovering || _hint) Refresh();
        }

        void Refresh()
        {
            bool active = CanInteract == null || CanInteract();
            if (_ring != null) _ring.SetActive(active && (_hint || _hovering));
            if (_tooltip != null) _tooltip.SetActive(active && _hovering);
        }
    }
}
