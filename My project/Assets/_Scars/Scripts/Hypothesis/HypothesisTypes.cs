namespace Scars.Hypothesis
{
    // [행위자] 은/는 [수단] 을/를 통해 [동기] 을/를 꾀했다
    public enum HypothesisSlot { Actor, Means, Motive }

    public enum HypothesisKind { Consistent, Contradiction }

    public class HypothesisResult
    {
        // 판정에 쓴 규칙. 규칙에 없는 조합이나 빈 칸 제출이면 null
        public Scars.Data.HypothesisRuleData Rule;
        public HypothesisKind Kind;
        public string ResultKey;
        public string Sentence;
        public string Warning;
        // 빈 칸이 있는 채로 강제 제출됨 (시간 초과). 문장은 없다
        public bool Incomplete;
    }
}
