using UnityEngine;

namespace Scars.UI
{
    // 가설 조립창의 그림·색·버튼 글자. 실제 UI 이미지가 오면 이 에셋의 칸만 바꾼다 (그림이 비면 색만 쓴다)
    [CreateAssetMenu(menuName = "Scars/UI/Hypothesis Board Skin")]
    public class HypothesisBoardSkin : ScriptableObject
    {
        [Header("슬롯")]
        [SerializeField] Sprite slotSprite;
        public Sprite SlotSprite { get => slotSprite; internal set => slotSprite = value; }
        [SerializeField] Color slotColor = new Color(0.25f, 0.25f, 0.25f);
        public Color SlotColor { get => slotColor; internal set => slotColor = value; }
        [Tooltip("잡거나 고른 카드가 들어갈 수 있는 슬롯에서 반짝이는 테두리")]
        [SerializeField] Color slotHighlightColor = Color.white;
        public Color SlotHighlightColor { get => slotHighlightColor; internal set => slotHighlightColor = value; }

        [Header("카드")]
        [SerializeField] Sprite cardSprite;
        public Sprite CardSprite { get => cardSprite; internal set => cardSprite = value; }
        [SerializeField] Color cardColor = new Color(0.9f, 0.88f, 0.8f);
        public Color CardColor { get => cardColor; internal set => cardColor = value; }

        [Header("제출 버튼")]
        [SerializeField] Sprite confirmSprite;
        public Sprite ConfirmSprite { get => confirmSprite; internal set => confirmSprite = value; }
        [Tooltip("정합 가설: 황금")]
        [SerializeField] Color confirmColor = new Color(0.85f, 0.68f, 0.2f);
        public Color ConfirmColor { get => confirmColor; internal set => confirmColor = value; }
        [SerializeField] string confirmText = "가설 확정";
        public string ConfirmText { get => confirmText; internal set => confirmText = value; }
        [SerializeField] Sprite pushSprite;
        public Sprite PushSprite { get => pushSprite; internal set => pushSprite = value; }
        [Tooltip("모순 가설: 붉은")]
        [SerializeField] Color pushColor = new Color(0.7f, 0.15f, 0.15f);
        public Color PushColor { get => pushColor; internal set => pushColor = value; }
        [SerializeField] string pushText = "이 억지 가설로 밀어붙이기 (위험)";
        public string PushText { get => pushText; internal set => pushText = value; }
        [Tooltip("시간 초과 뒤 빈 칸이 있는 채로 제출")]
        [SerializeField] string incompleteText = "이대로 제출";
        public string IncompleteText { get => incompleteText; internal set => incompleteText = value; }
    }
}
