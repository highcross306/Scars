using Scars.Core;
using Scars.Hypothesis;
using UnityEngine;

namespace Scars.Data
{
    // 가설 슬롯에 넣는 카드. 단서를 모으면 열린다
    [CreateAssetMenu(menuName = "Scars/Hypothesis Card")]
    public class HypothesisCardData : DataAsset
    {
        [SerializeField] HypothesisSlot slot;
        public HypothesisSlot Slot { get => slot; internal set => slot = value; }
        [SerializeField] string label;
        public string Label { get => label; internal set => label = value; }
        [Tooltip("문장에 들어갈 표현 (조사 은/는·을/를은 자동으로 붙음)")]
        [SerializeField] string phrase;
        public string Phrase { get => phrase; internal set => phrase = value; }
        [SerializeField] Condition unlock = new Condition();
        public Condition Unlock { get => unlock; internal set => unlock = value; }
        [Tooltip("카드 그림. 비우면 글자(label)만 나온다")]
        [SerializeField] Sprite image;
        public Sprite Image { get => image; internal set => image = value; }
    }
}
