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
                presentButton.Bind(skin.presentText, skin.choiceSprite, skin.evidenceChoiceColor, Present);
                StyleButton(presentButton, ScarsPalette.Parchment);
            }
            if (cancelButton != null)
            {
                cancelButton.Bind(skin.cancelText, skin.choiceSprite, skin.choiceColor, CloseEvidence);
                StyleButton(cancelButton, ScarsPalette.Parchment);
            }

            if (portrait != null && box != null)
            {
                portrait.preserveAspect = true;
                var rt = portrait.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(520f, 700f);
                // 상자(아래 40~340) 뒤에서 아래 220px가 가려진다
                rt.anchoredPosition = new Vector2(380f, 120f);
                portrait.transform.SetSiblingIndex(box.transform.GetSiblingIndex());
            }

            foreach (var text in root.GetComponentsInChildren<Text>(true))
                if (text.font != ScarsArt.Bold) text.font = ScarsArt.Regular;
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
