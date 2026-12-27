using UnityEngine;

namespace Scars.UI
{
    // 대화창의 그림·색·고정 글자. 실제 UI 이미지가 오면 이 에셋의 칸만 바꾼다 (그림이 비면 색만 쓴다)
    [CreateAssetMenu(menuName = "Scars/UI/Dialogue Skin")]
    public class DialogueSkin : ScriptableObject
    {
        [Header("대사 상자")]
        [SerializeField] Sprite boxSprite;
        public Sprite BoxSprite { get => boxSprite; internal set => boxSprite = value; }
        [SerializeField] Color boxColor = new Color(0.08f, 0.08f, 0.1f, 0.95f);
        public Color BoxColor { get => boxColor; internal set => boxColor = value; }
        [SerializeField] Sprite nameSprite;
        public Sprite NameSprite { get => nameSprite; internal set => nameSprite = value; }
        [SerializeField] Color nameColor = new Color(0.3f, 0.25f, 0.18f);
        public Color NameColor { get => nameColor; internal set => nameColor = value; }
        [Tooltip("선택지가 없을 때 대사 끝에 보이는 표시")]
        [SerializeField] string nextMarker = "▼";
        public string NextMarker { get => nextMarker; internal set => nextMarker = value; }

        [Header("선택지")]
        [SerializeField] Sprite choiceSprite;
        public Sprite ChoiceSprite { get => choiceSprite; internal set => choiceSprite = value; }
        [SerializeField] Color choiceColor = new Color(0.2f, 0.2f, 0.24f, 0.95f);
        public Color ChoiceColor { get => choiceColor; internal set => choiceColor = value; }
        [Tooltip("증거 제시 선택지")]
        [SerializeField] Color evidenceChoiceColor = new Color(0.35f, 0.25f, 0.12f, 0.95f);
        public Color EvidenceChoiceColor { get => evidenceChoiceColor; internal set => evidenceChoiceColor = value; }

        [Header("증거 제시")]
        [SerializeField] Sprite evidenceSprite;
        public Sprite EvidenceSprite { get => evidenceSprite; internal set => evidenceSprite = value; }
        [SerializeField] Color evidenceColor = new Color(0.28f, 0.28f, 0.32f);
        public Color EvidenceColor { get => evidenceColor; internal set => evidenceColor = value; }
        [SerializeField] Color evidenceSelectedColor = new Color(0.75f, 0.55f, 0.15f);
        public Color EvidenceSelectedColor { get => evidenceSelectedColor; internal set => evidenceSelectedColor = value; }
        [SerializeField] string evidenceTitle = "제시할 단서를 고르세요";
        public string EvidenceTitle { get => evidenceTitle; internal set => evidenceTitle = value; }
        [SerializeField] string presentText = "제시하기";
        public string PresentText { get => presentText; internal set => presentText = value; }
        [SerializeField] string cancelText = "취소";
        public string CancelText { get => cancelText; internal set => cancelText = value; }
        [SerializeField] string noEvidenceText = "가진 단서가 없다";
        public string NoEvidenceText { get => noEvidenceText; internal set => noEvidenceText = value; }
        [Tooltip("맞지 않는 카드를 냈을 때")]
        [SerializeField] string noReactionText = "반응이 없다";
        public string NoReactionText { get => noReactionText; internal set => noReactionText = value; }
    }
}
