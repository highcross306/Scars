namespace Scars.Hypothesis
{
    // [행위자] 은/는 [수단] 을/를 통해 [동기] 을/를 꾀했다
    public enum HypothesisSlot { Actor, Means, Motive }

    public enum HypothesisKind { Consistent, Contradiction }

    // 가설 판정 결과. HypothesisBoard가 만들고, 다른 곳은 읽기만 한다
    public class HypothesisResult
    {
        // 판정에 쓴 규칙. 규칙에 없는 조합이나 빈 칸 제출이면 null
        public Scars.Data.HypothesisRuleData Rule { get; internal set; }
        public HypothesisKind Kind { get; internal set; }
        public string ResultKey { get; internal set; }
        public string Sentence { get; internal set; }
        public string Warning { get; internal set; }
        // 빈 칸이 있는 채로 강제 제출됨 (시간 초과). 문장은 없다
        public bool Incomplete { get; internal set; }
    }
}
