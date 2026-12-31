using System;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Kit
{
    // 화면을 코드로 만드는 도구 (대화·가설·엔딩 등 아직 코드로 짓는 화면과 실행 중에 생기는 칸에 쓴다)
    // 사건 수첩·인물 일지·일시정지·서재·정밀 감식은 프리팹으로 옮겼다 (Prefabs/UI). 배치는 1920×1080 기준 비율 좌표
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
            // 화면 비율이 16:9가 아니어도 1920×1080 배치가 통째로 들어가도록 (남는 쪽으로 넓어진다)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

        // 글자 (TextMeshPro). 크기·정렬은 예전 uGUI Text와 같은 값으로 받는다
        public static TMP_Text Text(string name, Transform parent, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = bold ? ScarsArt.Bold : ScarsArt.Regular;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = Align(alignment);
            text.richText = true;
            text.enableWordWrapping = true;
            text.overflowMode = TextOverflowModes.Truncate;
            text.lineSpacing = LineSpacing(1.15f);
            text.raycastTarget = false;
            return text;
        }

        // uGUI 정렬(TextAnchor) → TMP 정렬
        public static TextAlignmentOptions Align(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        // uGUI 줄 간격(줄 높이의 배수, 1 = 기본) → TMP 줄 간격(기본 줄 높이에 더하는 값, em의 1/100)
        // 나눔명조의 줄 높이는 글자 크기의 약 1.16배라 배수를 그 높이에 곱해 더한다
        public const float FontLineHeightEm = 1.16f;

        public static float LineSpacing(float legacyMultiplier)
        {
            return (legacyMultiplier - 1f) * FontLineHeightEm * 100f;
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
                highlightedSprite = danger ? ScarsArt.ButtonDanger : ScarsArt.ButtonHover,
                pressedSprite = ScarsArt.ButtonPressed,
                disabledSprite = ScarsArt.ButtonDisabled,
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

        // 버튼 글자 왼쪽에 공식 아이콘을 붙인다 (아이콘과 글자를 한 묶음으로 가운데에)
        public static Image AddIcon(Button button, Sprite sprite, float size = 30f)
        {
            if (button == null) return null;
            var icon = Image("Icon", button.transform, sprite, Color.white);
            icon.preserveAspect = true;
            LayoutIconLabel(button, icon, LabelOf(button), size);
            return icon;
        }

        // 버튼 그림 네 귀퉁이 문양(9-slice 테두리 28px)보다 안쪽에만 아이콘·글자를 놓는다
        public const float ButtonOrnamentInset = 32f;
        public const float IconLabelSpacing = 10f;

        // 아이콘 + 글자 버튼: 'Content' 묶음(가로 배치) 안에 [아이콘][글자]를 넣고 묶음째 버튼 가운데에 놓는다.
        // 글자가 길면 묶음 폭 안에서 글자 크기를 줄인다 (공백으로 자리를 맞추지 않는다)
        public static RectTransform LayoutIconLabel(Button button, Image icon, TMP_Text label, float iconSize)
        {
            var content = button.transform.Find("Content") as RectTransform;
            if (content == null)
            {
                content = (RectTransform)new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup)).transform;
                content.SetParent(button.transform, false);
            }
            Stretch(content, ButtonOrnamentInset, 4f);
            var layout = content.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = IconLabelSpacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            icon.transform.SetParent(content, false);
            icon.transform.SetAsFirstSibling();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconSlot = GetOrAdd<LayoutElement>(icon.gameObject);
            iconSlot.minWidth = iconSlot.preferredWidth = iconSize;
            iconSlot.minHeight = iconSlot.preferredHeight = iconSize;
            iconSlot.flexibleWidth = iconSlot.flexibleHeight = 0f;

            if (label != null)
            {
                label.transform.SetParent(content, false);
                label.transform.SetAsLastSibling();
                label.alignment = TextAlignmentOptions.Center;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
                float size = label.fontSize;
                label.enableAutoSizing = true;
                label.fontSizeMax = size;
                label.fontSizeMin = Mathf.Max(12f, Mathf.Round(size * 0.7f));
                // 글자 칸은 늘 남는 폭까지만 (긴 글은 위의 자동 크기로 줄어든다)
                var labelSlot = GetOrAdd<LayoutElement>(label.gameObject);
                labelSlot.minWidth = 0f;
                labelSlot.flexibleWidth = 0f;
            }
            return content;
        }

        // (Unity 객체는 ?? 로 비교하면 안 된다: 없는 컴포넌트도 null이 아닌 것처럼 보일 수 있다)
        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        public static TMP_Text LabelOf(Button button)
        {
            return button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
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

        // 상자 테두리를 따라 번지는 흰 빛 (9-slice, 색은 Image에서). 바깥에서 14px 안쪽이 가장 진하므로 상자보다 사방 14 크게 놓는다
        public static Sprite GlowBorder => _glowBorder != null ? _glowBorder : _glowBorder = GlowBorderSprite();
        static Sprite _glowBorder;

        static Sprite GlowBorderSprite()
        {
            const int size = 72, border = 30;
            const float line = 14f, outside = 13f, inside = 9f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - line) / (d < line ? outside : inside));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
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

        // 클릭을 막는 반투명 배경 (팝업 뒤)
        public static Image Dimmer(Transform parent, float alpha = 0.62f)
        {
            var dim = Image("Dimmer", parent, (Sprite)null, new Color(0f, 0f, 0f, alpha), true);
            Stretch(dim.rectTransform);
            return dim;
        }
    }
}
