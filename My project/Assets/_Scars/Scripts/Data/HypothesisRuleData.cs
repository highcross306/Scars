using Scars.Core;
using Scars.Hypothesis;
using UnityEngine;

namespace Scars.Data
{
    // 카드 3장 조합 하나의 판정. 규칙에 없는 조합은 모순으로 본다
    [CreateAssetMenu(menuName = "Scars/Hypothesis Rule")]
    public class HypothesisRuleData : DataAsset
    {
        [SerializeField] string actorCardId;
        public string ActorCardId { get => actorCardId; internal set => actorCardId = value; }
        [SerializeField] string meansCardId;
        public string MeansCardId { get => meansCardId; internal set => meansCardId = value; }
        [SerializeField] string motiveCardId;
        public string MotiveCardId { get => motiveCardId; internal set => motiveCardId = value; }
        [SerializeField] HypothesisKind kind;
        public HypothesisKind Kind { get => kind; internal set => kind = value; }
        [Tooltip("심문 분기에 쓰는 결과 이름")]
        [SerializeField] string resultKey;
        public string ResultKey { get => resultKey; internal set => resultKey = value; }
        [Tooltip("완성 문장. 비우면 카드 표현으로 자동 조립")]
        [SerializeField] [TextArea] string sentence;
        public string Sentence { get => sentence; internal set => sentence = value; }
        [Tooltip("모순일 때 보여줄 경고")]
        [SerializeField] [TextArea] string warning;
        public string Warning { get => warning; internal set => warning = value; }
        [Tooltip("정합 가설이 성립하는 증거 조건. 확정 때 만족하지 않으면 증거 부족 모순(E2)으로 처리한다. 비우면 조건 없음")]
        [SerializeField] Condition evidence = new Condition();
        public Condition Evidence { get => evidence; internal set => evidence = value; }
    }
}
