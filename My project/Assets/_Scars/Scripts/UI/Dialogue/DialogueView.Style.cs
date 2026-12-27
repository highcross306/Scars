using Scars.Data;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI
{
    // 대화창을 다른 화면(UI01~04)과 같은 공식 그림·글꼴로 맞춘다. 진행 규칙은 그대로
    // 그림은 skin 에셋(DialogueSkin)에 지정하고, 여기서는 9-slice·글자색·글꼴과 초상화 자리만 정한다
    // 초상화는 아래쪽이 그려지지 않은 원화가 있어, 아래 부분이 대사 상자에 가려지도록 상자 뒤로 내린다
    public partial class DialogueView
    {
        void ApplyKitStyle()
        {
            if (root == null) return;

            if (box != null) Slice(box);
            if (nameBackground != null) Slice(nameBackground);
            if (nameText != null)
            {
                nameText.font = ScarsArt.Bold;
                nameText.color = ScarsPalette.Gold;
            }
            if (lineText != null)
            {
                lineText.font = ScarsArt.Regular;
                lineText.color = ScarsPalette.Parchment;
                lineText.lineSpacing = 1.2f;
            }
            if (nextMarker != null) nextMarker.color = ScarsPalette.Gold;

            if (evidencePanel != null)
            {
                var panel = evidencePanel.GetComponent<Image>();
                if (panel != null)
                {
                    panel.sprite = ScarsArt.Sprite(ScarsArt.PanelDark);
                    panel.color = Color.white;
                    Slice(panel);
                }
            }
            if (evidenceTitle != null)
            {
                evidenceTitle.font = ScarsArt.Bold;
                evidenceTitle.color = ScarsPalette.Gold;
            }
            if (evidenceMessage != null) evidenceMessage.color = ScarsPalette.Danger;
            if (presentButton != null)
            {
                presentButton.Bind(skin.PresentText, skin.ChoiceSprite, skin.EvidenceChoiceColor, Present);
                StyleButton(presentButton, ScarsPalette.Parchment);
            }
            if (cancelButton != null)
            {
                cancelButton.Bind(skin.CancelText, skin.ChoiceSprite, skin.ChoiceColor, CancelEvidence);
                StyleButton(cancelButton, ScarsPalette.Parchment);
            }

            if (portrait != null && box != null)
            {
                portrait.preserveAspect = true;
                var rt = portrait.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(PortraitBaseWidth, PortraitBaseHeight);
                // 상자(아래 40~340) 뒤에서 아래 220px가 가려진다
                rt.anchoredPosition = PortraitBasePosition;
                // 같은 부모 안에서 상자보다 먼저 그려야(앞 순서) 상자 뒤에 깔린다.
                // 상자보다 뒤 순서에 있을 때만 상자 자리로 옮긴다 (앞 순서인데 상자 자리로 옮기면 오히려 상자 위로 올라간다)
                portrait.raycastTarget = false;
                if (portrait.transform.parent == box.transform.parent
                    && portrait.transform.GetSiblingIndex() > box.transform.GetSiblingIndex())
                    portrait.transform.SetSiblingIndex(box.transform.GetSiblingIndex());
            }

            foreach (var text in root.GetComponentsInChildren<Text>(true))
                if (text.font != ScarsArt.Bold) text.font = ScarsArt.Regular;
        }

        // 초상화 기본 자리 (아서 기준). 인물마다 CharacterProfileData.portraitScale·portraitOffset으로 맞춘다
        const float PortraitBaseWidth = 520f;
        const float PortraitBaseHeight = 700f;
        static readonly Vector2 PortraitBasePosition = new Vector2(380f, 120f);

        // 그림 비율대로 높이 = 700 × 배율, 너비 = 높이 × 그림 비율. 아래 가운데를 기준으로 놓는다
        void PlacePortrait(CharacterProfileData speaker)
        {
            if (portrait == null || !useKitStyle) return;
            var sprite = portrait.sprite;
            var rt = portrait.rectTransform;
            float scale = speaker != null && speaker.PortraitScale > 0f ? speaker.PortraitScale : 1f;
            float height = PortraitBaseHeight * scale;
            float width = sprite != null && sprite.rect.height > 0f
                ? height * sprite.rect.width / sprite.rect.height
                : PortraitBaseWidth * scale;
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = PortraitBasePosition + (speaker != null ? speaker.PortraitOffset : Vector2.zero);
        }

        // ── 글자 길이 맞추기 (대사 상자 · 선택지) ──
        // 글이 칸에 다 안 들어가면 먼저 칸을 위로 키우고(최대 높이까지), 그래도 넘치면 글자를 2씩 줄인다 (최소 크기까지)
        // 매번 기본 크기로 되돌린 뒤 재므로, 짧은 글은 원래 모양으로 돌아온다
        const float BoxMaxHeight = 400f;
        const int LineMinFontSize = 26;
        const float ChoiceMaxHeight = 140f;
        const int ChoiceMinFontSize = 24;
        // 선택지 버튼 그림 네 귀퉁이 문양과 겹치지 않도록 글자를 띄운다
        static readonly Vector2 ChoiceTextInset = new Vector2(40f, 6f);

        float _boxBaseHeight = -1f;
        int _lineBaseFontSize;

        void FitLine()
        {
            if (box == null || lineText == null) return;
            if (_boxBaseHeight < 0f)
            {
                _boxBaseHeight = box.rectTransform.sizeDelta.y;
                _lineBaseFontSize = lineText.fontSize;
            }
            FitText(lineText, box.rectTransform, _boxBaseHeight, BoxMaxHeight, _lineBaseFontSize, LineMinFontSize);
        }

        // 선택지 하나: 새로 만든 버튼이라 프리팹의 높이·글자 크기가 기본값이다
        static void FitChoice(LabelButton button)
        {
            var label = button != null ? button.Label : null;
            if (label == null) return;
            var rt = label.rectTransform;
            rt.offsetMin = ChoiceTextInset;
            rt.offsetMax = -ChoiceTextInset;
            var buttonRt = (RectTransform)button.transform;
            FitText(label, buttonRt, buttonRt.sizeDelta.y, ChoiceMaxHeight, label.fontSize, ChoiceMinFontSize);
        }

        static void FitText(Text text, RectTransform container, float baseHeight, float maxHeight, int baseFontSize, int minFontSize)
        {
            text.fontSize = baseFontSize;
            SetHeight(container, baseHeight);
            // 글자 칸은 담는 칸보다 이만큼 작다 (프리팹의 여백)
            float inset = baseHeight - text.rectTransform.rect.height;
            float width = text.rectTransform.rect.width;
            if (width <= 0f || string.IsNullOrEmpty(text.text)) return;

            float needed = PreferredHeight(text, width);
            if (needed <= text.rectTransform.rect.height) return;

            float height = Mathf.Max(baseHeight, Mathf.Min(maxHeight, Mathf.Ceil(needed + inset)));
            SetHeight(container, height);
            float available = height - inset;
            while (needed > available && text.fontSize > minFontSize)
            {
                text.fontSize -= 2;
                needed = PreferredHeight(text, width);
            }
        }

        static void SetHeight(RectTransform rt, float height)
        {
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        }

        static float PreferredHeight(Text text, float width)
        {
            var settings = text.GetGenerationSettings(new Vector2(width, 0f));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            return text.cachedTextGeneratorForLayout.GetPreferredHeight(text.text, settings) / text.pixelsPerUnit;
        }

        // 선택지·증거 버튼: 9-slice + 글자색·글꼴
        static void StyleButton(LabelButton button, Color labelColor)
        {
            foreach (var image in button.GetComponentsInChildren<Image>(true)) Slice(image);
            foreach (var text in button.GetComponentsInChildren<Text>(true))
            {
                text.font = ScarsArt.Regular;
                text.color = labelColor;
            }
        }

        static void Slice(Image image)
        {
            if (image.sprite != null && image.sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        }
    }
}
