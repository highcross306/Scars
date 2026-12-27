using System.Collections.Generic;
using System;

namespace Scars.Core
{
    // 무언가가 열리는 조건 (선택지, 메모, 가설 카드, 가설 증거 등). 모두 만족해야 열린다
    [Serializable]
    public class Condition
    {
        [UnityEngine.SerializeField] string[] requiredFlags = new string[0];
        public IReadOnlyList<string> RequiredFlags { get => requiredFlags; internal set => requiredFlags = DataCopy.ToArray(value); }
        [UnityEngine.SerializeField] string[] requiredClueIds = new string[0];
        public IReadOnlyList<string> RequiredClueIds { get => requiredClueIds; internal set => requiredClueIds = DataCopy.ToArray(value); }
        [UnityEngine.Tooltip("이 중 하나 이상을 가지고 있어야 한다 (예: 유언장 기본 카드 또는 훼손 카드)")]
        [UnityEngine.SerializeField] string[] anyOfClueIds = new string[0];
        public IReadOnlyList<string> AnyOfClueIds { get => anyOfClueIds; internal set => anyOfClueIds = DataCopy.ToArray(value); }
        [UnityEngine.Tooltip("이 카드를 가지고 있으면 열리지 않는다 (예: A 가설은 피아노 줄 심층 카드가 있으면 성립 안 함)")]
        [UnityEngine.SerializeField] string[] forbiddenClueIds = new string[0];
        public IReadOnlyList<string> ForbiddenClueIds { get => forbiddenClueIds; internal set => forbiddenClueIds = DataCopy.ToArray(value); }
        [UnityEngine.SerializeField] string[] forbiddenFlags = new string[0];
        public IReadOnlyList<string> ForbiddenFlags { get => forbiddenFlags; internal set => forbiddenFlags = DataCopy.ToArray(value); }
        [UnityEngine.Tooltip("편지 상태가 이 중 하나여야 한다. 비우면 상관없음")]
        [UnityEngine.SerializeField] LetterState[] letterStates = new LetterState[0];
        public IReadOnlyList<LetterState> LetterStates { get => letterStates; internal set => letterStates = DataCopy.ToArray(value); }

        // 빈 칸(인스펙터에서 남은 빈 항목)은 무시한다. 조건이 하나도 없으면 항상 true
        public bool IsMet(GameState state)
        {
            if (requiredFlags != null)
                foreach (var flag in requiredFlags)
                    if (!string.IsNullOrEmpty(flag) && (state == null || !state.HasFlag(flag))) return false;
            if (requiredClueIds != null)
                foreach (var id in requiredClueIds)
                    if (!string.IsNullOrEmpty(id) && (state == null || !state.Clues.Has(id))) return false;
            if (!AnyOfMet(state)) return false;
            if (state != null && forbiddenClueIds != null)
                foreach (var id in forbiddenClueIds)
                    if (state.Clues.Has(id)) return false;
            if (state != null && forbiddenFlags != null)
                foreach (var flag in forbiddenFlags)
                    if (state.HasFlag(flag)) return false;
            if (letterStates != null && letterStates.Length > 0)
                if (state == null || Array.IndexOf(letterStates, state.Letter) < 0) return false;
            return true;
        }

        bool AnyOfMet(GameState state)
        {
            if (anyOfClueIds == null) return true;
            bool any = false;
            foreach (var id in anyOfClueIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                any = true;
                if (state != null && state.Clues.Has(id)) return true;
            }
            return !any;
        }
    }
}
