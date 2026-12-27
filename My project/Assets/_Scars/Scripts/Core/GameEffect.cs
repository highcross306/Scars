using System.Collections.Generic;
using System;

namespace Scars.Core
{
    // 대사·선택·단계 진입 때 일어나는 일 (카드 지급, 플래그, 편지 상태, 엔딩, 다른 대화 묶음으로 넘어가기)
    [Serializable]
    public class GameEffect
    {
        [UnityEngine.SerializeField] string[] giveClueIds = new string[0];
        public IReadOnlyList<string> GiveClueIds { get => giveClueIds; internal set => giveClueIds = DataCopy.ToArray(value); }
        [UnityEngine.SerializeField] string[] setFlags = new string[0];
        public IReadOnlyList<string> SetFlags { get => setFlags; internal set => setFlags = DataCopy.ToArray(value); }
        [UnityEngine.Tooltip("편지 상태 바꾸기. 허용되지 않는 전이는 무시된다")]
        [UnityEngine.SerializeField] LetterEvent letterEvent;
        public LetterEvent LetterEvent { get => letterEvent; internal set => letterEvent = value; }
        [UnityEngine.SerializeField] string endingId;
        public string EndingId { get => endingId; internal set => endingId = value; }
        [UnityEngine.Tooltip("지금 대화를 끝내고 이 대화 묶음을 시작한다 (예: 심문 → E3 원고 진술). 엔딩이 있으면 엔딩이 먼저")]
        [UnityEngine.SerializeField] string nextDialogueId;
        public string NextDialogueId { get => nextDialogueId; internal set => nextDialogueId = value; }

        public bool HasEnding => !string.IsNullOrEmpty(endingId);

        public bool HasNextDialogue => !string.IsNullOrEmpty(nextDialogueId);

        // 카드·플래그·편지 상태만 반영한다. 엔딩 진입·다음 대화는 부른 쪽(DialogueRunner·GameFlow)이 처리한다
        public void Apply(GameState state)
        {
            if (state == null) return;
            if (giveClueIds != null)
                foreach (var id in giveClueIds) state.Clues.Add(id);
            if (setFlags != null)
                foreach (var flag in setFlags) state.SetFlag(flag);
            if (letterEvent != LetterEvent.None) state.ApplyLetter(letterEvent);
        }
    }
}
