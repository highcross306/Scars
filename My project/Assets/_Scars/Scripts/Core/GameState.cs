using System;
using System.Collections.Generic;
using Scars.Clues;

namespace Scars.Core
{
    public class GameState
    {
        readonly HashSet<string> _flags = new HashSet<string>();

        public GameState() : this(null) { }

        // letterClueId: 편지 카드 id. 이 카드를 얻으면 편지가 Found가 되고, Accept로 파기하면 카드가 사라진다
        public GameState(string letterClueId)
        {
            LetterClueId = letterClueId;
            Clues.Added += OnClueAdded;
        }

        public ClueInventory Clues { get; } = new ClueInventory();

        public string LetterClueId { get; }

        public LetterState Letter { get; private set; } = LetterState.NotFound;

        // 단서를 모을 수 있는 동안 true (GameFlow가 CanInvestigate에 맞춰 둔다). 숨김·발견은 이때만 된다
        public bool InvestigationOpen { get; set; }

        public event Action<LetterState> LetterChanged;

        public void SetFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag)) _flags.Add(flag);
        }

        public void ClearFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag)) _flags.Remove(flag);
        }

        public bool HasFlag(string flag) { return !string.IsNullOrEmpty(flag) && _flags.Contains(flag); }

        public bool CanApplyLetter(LetterEvent letterEvent) { return NextLetter(letterEvent).HasValue; }

        // 허용된 전이면 바꾸고 true. 아니면 그대로 false
        public bool ApplyLetter(LetterEvent letterEvent)
        {
            var next = NextLetter(letterEvent);
            if (!next.HasValue) return false;
            if (letterEvent == LetterEvent.Discover && !string.IsNullOrEmpty(LetterClueId) && Clues.Add(LetterClueId))
                return true; // 카드를 얻으면서 OnClueAdded가 Found로 바꿨다
            SetLetter(next.Value);
            if (next.Value == LetterState.Destroyed) Clues.Remove(LetterClueId);
            return true;
        }

        LetterState? NextLetter(LetterEvent letterEvent)
        {
            switch (letterEvent)
            {
                case LetterEvent.Discover:
                    return Letter == LetterState.NotFound && InvestigationOpen ? LetterState.Found : (LetterState?)null;
                case LetterEvent.Hide:
                    return Letter == LetterState.Found && InvestigationOpen ? LetterState.Hidden : (LetterState?)null;
                case LetterEvent.Publish:
                    return Letter == LetterState.Found || Letter == LetterState.Hidden ? LetterState.Public : (LetterState?)null;
                case LetterEvent.Decline:
                    return Letter == LetterState.Hidden ? LetterState.Public : (LetterState?)null;
                case LetterEvent.Accept:
                    return Letter == LetterState.Hidden ? LetterState.Destroyed : (LetterState?)null;
                default:
                    return null;
            }
        }

        void OnClueAdded(string id)
        {
            if (Letter == LetterState.NotFound && !string.IsNullOrEmpty(LetterClueId) && id == LetterClueId)
                SetLetter(LetterState.Found);
        }

        void SetLetter(LetterState state)
        {
            if (Letter == state) return;
            Letter = state;
            LetterChanged?.Invoke(state);
        }
    }
}
