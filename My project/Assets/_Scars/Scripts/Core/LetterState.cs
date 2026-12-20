namespace Scars.Core
{
    // 로이의 편지 (FINAL v1.0). 공개·파기는 되돌릴 수 없다
    public enum LetterState
    {
        NotFound,   // 아직 못 찾음
        Found,      // 찾음 (조사 중 서랍에서)
        Hidden,     // 숨김 (조사 중에만 고를 수 있다). 카드는 가지고 있다
        Public,     // 공개
        Destroyed,  // 거래를 받아들여 넘김. 카드가 사라진다
    }

    // 편지 상태를 바꾸는 일
    public enum LetterEvent
    {
        None,
        Discover,   // NotFound → Found (조사 중에만. 편지 카드를 얻어도 같다)
        Hide,       // Found → Hidden (조사 중에만)
        Publish,    // Found·Hidden → Public
        Decline,    // 독대에서 거래 거절: Hidden → Public
        Accept,     // 독대에서 거래 수락: Hidden → Destroyed (카드 제거)
    }
}
