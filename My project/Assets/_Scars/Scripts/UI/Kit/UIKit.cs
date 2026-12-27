using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scars.UI.Kit
{
    // 화면을 코드로 만드는 도구. 씬에는 View 컴포넌트 하나만 두고, 그 View가 Awake에서 자기 UI를 만든다
    // (씬·프리팹 YAML을 손으로 고치지 않아도 그림·배치가 바뀐다. 배치는 1920×1080 기준 비율 좌표)
    public static class UIKit
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        // 화면 전체를 덮는 Canvas (Screen Space Overlay). 정렬 순서가 클수록 위
        public static Canvas Canvas(string name, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            EnsureEventSystem();
            return canvas;
        }

        // 클릭을 받으려면 씬에 하나 필요하다 (예전 Input Manager용 StandaloneInputModule)
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // sprite가 9-slice 테두리를 가지면 Sliced로 그린다
        public static Image Image(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static Image Image(string name, Transform parent, string spritePath, Color color, bool raycast = false)
        {
            return Image(name, parent, ScarsArt.Sprite(spritePath), color, raycast);
        }

        // 그림 위 가운데에 작게 붙는 "임시 이미지" 표시 (반투명 검은 띠 + 글자). 처음에는 꺼져 있다
        public static GameObject TemporaryLabel(Image art)
        {
            var back = Image("TemporaryLabel", art.transform, (Sprite)null, new Color(0f, 0f, 0f, 0.6f));
            back.raycastTarget = false;
            var rt = back.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(120f, 24f);
            rt.anchoredPosition = new Vector2(0f, -4f);
            var text = Text("Text", back.transform, "임시 이미지", 16, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            back.gameObject.SetActive(false);
            return back.gameObject;
        }

        public static Text Text(string name, Transform parent, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = bold ? ScarsArt.Bold : ScarsArt.Regular;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.lineSpacing = 1.15f;
            text.raycastTarget = false;
            return text;
        }

        // 공식 버튼 그림(보통·호버·누름·비활성)으로 그린 글자 버튼
        public static Button Button(string name, Transform parent, string label, Action onClick, int fontSize = 22,
            bool danger = false)
        {
            var image = Image(name, parent, danger ? ScarsArt.ButtonDanger : ScarsArt.ButtonNormal, Color.white, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = danger ? ScarsArt.Sprite(ScarsArt.ButtonDanger) : ScarsArt.Sprite(ScarsArt.ButtonHover),
                pressedSprite = ScarsArt.Sprite(ScarsArt.ButtonPressed),
                disabledSprite = ScarsArt.Sprite(ScarsArt.ButtonDisabled),
            };
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            // 소리: 커서 진입음, 누르면 일반 확인음 (그 클릭에서 더 구체적인 소리가 나면 생략)
            image.gameObject.AddComponent<Scars.Audio.UiButtonSound>();
            var text = Text("Label", image.transform, label, fontSize, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, 12f, 4f);
            return button;
        }

        // 버튼 글자 왼쪽에 공식 아이콘을 붙이고 글자를 그만큼 오른쪽으로 민다
        public static Image AddIcon(Button button, string spritePath, float size = 30f)
        {
            if (button == null) return null;
            var icon = Image("Icon", button.transform, spritePath, Color.white);
            icon.preserveAspect = true;
            var rt = icon.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(14f, 0f);
            var label = LabelOf(button);
            if (label != null) label.rectTransform.offsetMin = new Vector2(14f + size + 4f, label.rectTransform.offsetMin.y);
            return icon;
        }

        public static Text LabelOf(Button button)
        {
            return button != null ? button.GetComponentInChildren<Text>(true) : null;
        }

        // 부모를 꽉 채운다 (안쪽 여백 x, y)
        public static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        // 부모 안의 비율 좌표 (왼쪽 아래가 0,0)
        public static void Anchor(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Anchor(Component c, float xMin, float yMin, float xMax, float yMax)
        {
            Anchor((RectTransform)c.transform, xMin, yMin, xMax, yMax);
        }

        // 그림 기준 좌표(중심 x·y %, 위에서부터 y, 폭·높이 %) → 비율 좌표. UI01 ClueAnchors.csv와 같은 표기
        public static void AnchorPercent(RectTransform rt, float centerX, float centerYFromTop, float width, float height)
        {
            float cx = centerX / 100f, cy = 1f - centerYFromTop / 100f;
            Anchor(rt, Mathf.Clamp01(cx - width / 200f), Mathf.Clamp01(cy - height / 200f),
                Mathf.Clamp01(cx + width / 200f), Mathf.Clamp01(cy + height / 200f));
        }

        // 세로로 쌓는 목록 (자식 크기는 LayoutElement로)
        public static VerticalLayoutGroup VerticalList(RectTransform rt, float spacing, float pad = 0f)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset((int)pad, (int)pad, (int)pad, (int)pad);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static LayoutElement Height(Component c, float height)
        {
            var element = c.gameObject.GetComponent<LayoutElement>();
            if (element == null) element = c.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            return element;
        }

        public static void DestroyChildren(Transform parent)
        {
            // Destroy는 프레임 끝에 지우므로 먼저 꺼서 같은 프레임의 배치에서 빠지게 한다
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        // 씬에 미리 놓인 자리 표시 패널(검은 반투명 + 이름 글자)을 코드 화면의 뿌리로 쓴다
        // 자리 표시 그림·글자를 지우고, 화면 전체로 늘리고, 다른 Canvas 위에 그려지도록 정렬 순서를 준다
        public static RectTransform ClaimPlaceholder(GameObject placeholder, int sortingOrder)
        {
            var rt = (RectTransform)placeholder.transform;
            var image = placeholder.GetComponent<Image>();
            if (image != null) image.enabled = false;
            var text = placeholder.GetComponent<Text>();
            if (text != null) text.enabled = false;
            for (int i = rt.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(rt.GetChild(i).gameObject);
            Stretch(rt);
            var canvas = placeholder.GetComponent<Canvas>();
            if (canvas == null) canvas = placeholder.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            if (placeholder.GetComponent<GraphicRaycaster>() == null) placeholder.AddComponent<GraphicRaycaster>();
            return rt;
        }

        // 클릭을 막는 반투명 배경 (팝업 뒤)
        public static Image Dimmer(Transform parent, float alpha = 0.62f)
        {
            var dim = Image("Dimmer", parent, (Sprite)null, new Color(0f, 0f, 0f, alpha), true);
            Stretch(dim.rectTransform);
            return dim;
        }
    }
}
