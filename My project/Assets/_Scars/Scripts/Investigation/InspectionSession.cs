using Scars.Core;
using Scars.Data;
using Scars.Quiz;

namespace Scars.Investigation
{
    // 조사 대상 하나: 획득 단계(기본 카드) → 인터랙션 및 심층 검식(도구 → 조작 순서 → 판별) → 업그레이드 카드
    // itemAfterSteps인 대상은 조작 순서 → 도구 순서 (예: 유리 조각 들기 → 시약, 바닥 쓸기 → 줄 카드 대조)
    // 도구 사용·조작 진행은 확대 화면을 나가면 사라지고, 판별 결과(업그레이드 카드 획득 / 기본 카드 유지)는 GameState에 남는다
    public class InspectionSession
    {
        InspectableData _target;
        GameState _state;
        bool _itemUsed;
        int _step;
        string _keptBaseFlag;
        readonly QuizSession _quiz = new QuizSession();

        public void Begin(InspectableData target, GameState state)
        {
            _target = target;
            _state = state;
            _itemUsed = false;
            _step = 0;
            // 화면이 매 프레임 IsBaseCardKept를 읽어도 문자열을 새로 만들지 않도록 한 번만 만든다
            _keptBaseFlag = target != null ? "inspect-kept-base:" + target.Id : null;
            _quiz.Begin(target != null ? target.Judgment : null);
        }

        // 획득 단계: 기본 카드를 새로 얻었으면 true
        public bool Collect() { return IsReady && _state.Clues.Add(_target.GrantClueId); }

        public bool HasDeepInspection => IsReady && _target.HasUpgrade;

        // 업그레이드 카드를 획득한 상태
        public bool IsUpgraded => HasDeepInspection && _target.HeldUpgradeClueId(_state.Clues) != null;

        // 가진 업그레이드 카드 (판별 결과가 여럿인 대상은 고른 쪽). 없으면 null
        public string UpgradedClueId => IsReady ? _target.HeldUpgradeClueId(_state.Clues) : null;

        // 판별에서 겉보기 해석을 골라 기본 카드 유지로 확정된 상태 (판별은 한 번)
        public bool IsBaseCardKept => HasDeepInspection && _state.HasFlag(KeptBaseFlag);

        // 기본 카드가 있는 대상은 기본 카드를 먼저 가져야 한다
        public bool CanDeepInspect()
        {
            if (!HasDeepInspection || IsUpgraded || IsBaseCardKept) return false;
            return string.IsNullOrEmpty(_target.GrantClueId) || _state.Clues.Has(_target.GrantClueId);
        }

        public bool NeedsItem => IsReady && !string.IsNullOrEmpty(_target.RequiredItemId);

        public bool ItemReady => !NeedsItem || _itemUsed;

        // 도구 카드를 받을 차례 (도구가 필요하고 아직 안 썼고, itemAfterSteps면 조작 순서를 마친 뒤)
        public bool AwaitingItem => CanDeepInspect() && NeedsItem && !_itemUsed && (!_target.ItemAfterSteps || StepsDone);

        // 조작 순서를 진행할 수 있다 (보통은 도구를 쓴 뒤, itemAfterSteps면 처음부터)
        public bool StepsUnlocked => IsReady && (ItemReady || _target.ItemAfterSteps);

        // 맞는 도구를 가지고 있으면 true. 같은 실물의 다른 기록 상태(alternativeItemIds)도 받는다
        public bool UseItem(string itemId)
        {
            if (!CanDeepInspect() || !NeedsItem || _itemUsed) return false;
            if (_target.ItemAfterSteps && !StepsDone) return false;
            if (!_target.AcceptsItem(itemId) || !_state.Clues.Has(itemId)) return false;
            _itemUsed = true;
            FinishIfNoJudgment();
            return true;
        }

        public int StepCount => IsReady && _target.Steps != null ? _target.Steps.Count : 0;

        public int StepProgress => _step;

        public bool StepsDone => IsReady && _step >= StepCount;

        // 조작이 여럿인 대상에서 마지막 하나(꺼내기 등)만 남았다
        public bool OnlyLastStepLeft => CanDeepInspect() && StepCount > 1 && _step == StepCount - 1;

        // 다음 순서의 대상이면 true. 다른 대상이면 진행은 그대로
        public bool ClickStep(string stepId)
        {
            if (!CanDeepInspect() || !StepsUnlocked || StepsDone) return false;
            if (string.IsNullOrEmpty(stepId) || stepId != _target.Steps[_step]) return false;
            _step++;
            FinishIfNoJudgment();
            return true;
        }

        // 판별: 심층 진실을 고르면 업그레이드 카드 획득(true), 겉보기 해석을 고르면 기본 카드 유지(false). 판별은 한 번
        // 빈 값·보기에 없는 값은 판별로 치지 않는다 (false, 기본 카드 유지로 확정되지 않음)
        public bool Judge(string answer)
        {
            if (!CanDeepInspect() || !ItemReady || !StepsDone || _target.Judgment == null) return false;
            if (_target.HasJudgmentOutcomes) return JudgeOutcome(answer);
            _quiz.ClearAnswer(0);
            if (!_quiz.SetAnswer(0, answer)) return false;
            if (_quiz.Submit() == _quiz.SlotCount)
            {
                Finish();
                return true;
            }
            _state.SetFlag(KeptBaseFlag);
            return false;
        }

        // 판별 답마다 결과 카드가 다른 대상: 표에 있는 답이면 그 카드로 업그레이드(true), 보기에 있지만 표에 없는 답이면 기본 카드 유지(false)
        bool JudgeOutcome(string answer)
        {
            if (string.IsNullOrEmpty(answer)) return false;
            var options = _target.Judgment.Options;
            if (options != null && options.Count > 0 && !Contains(options, answer)) return false;
            var clueId = _target.OutcomeFor(answer);
            if (clueId != null)
            {
                Finish(clueId);
                return true;
            }
            _state.SetFlag(KeptBaseFlag);
            return false;
        }

        static bool Contains(System.Collections.Generic.IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == value) return true;
            return false;
        }

        bool IsReady => _target != null && _state != null;

        string KeptBaseFlag => _keptBaseFlag;

        void FinishIfNoJudgment()
        {
            if (_target.Judgment == null && ItemReady && StepsDone) Finish();
        }

        void Finish() { Finish(_target.UpgradeClueId); }

        void Finish(string toId)
        {
            if (!string.IsNullOrEmpty(_target.GrantClueId) && _state.Clues.Has(_target.GrantClueId))
                _state.Clues.Upgrade(_target.GrantClueId, toId);
            else
                _state.Clues.Add(toId);
        }
    }
}
