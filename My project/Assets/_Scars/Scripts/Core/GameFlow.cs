using System;
using Scars.Controls;
using Scars.Data;
using Scars.Dialogue;
using Scars.Hypothesis;
using Scars.Investigation;

namespace Scars.Core
{
    // 게임 진행 로직 (GameManager가 들고 있고, 매 프레임 Tick을 부른다)
    // 단계(PhaseData)를 넘기고, 단계의 대화·조사 제한 시간·가설 확정·엔딩을 묶는다. 추리에 실패해도 게임오버 없이 이어진다
    public class GameFlow
    {
        // 가설 확정 때 남기는 플래그. 심문 대화의 선택지 조건(Condition.requiredFlags)으로 쓴다
        public const string HypothesisFlagPrefix = "hypothesis:";
        // 시간 초과가 났을 때 남는 플래그
        public const string TimeoutFlag = "investigation-timeout";
        // 정합 조합이지만 증거 조건(HypothesisRuleData.evidence)이 모자라 모순으로 확정됐을 때 (hypothesis:EvidenceShort)
        public const string EvidenceShortKey = "EvidenceShort";
        const string DialoguePause = "dialogue";

        readonly GameDatabase _database;
        bool _inTimeoutDialogue;
        // 단계의 시작 대화. 대화 단계(의뢰·인물 대면)는 이 대화가 끝나면 다음 단계로 넘어간다
        DialogueRunner _phaseDialogue;

        public GameFlow(GameDatabase database)
        {
            _database = database;
        }

        // 단계가 바뀌었을 때 (씬 전환은 GameManager가 sceneName을 보고 한다)
        public event Action<PhaseData> PhaseChanged;
        // 새 대화가 시작됐을 때 (DialogueView가 Dialogue를 그린다)
        public event Action<DialogueRunner> DialogueStarted;
        // 조사 시간이 끝났을 때 (타임아웃 연출 시작 신호)
        public event Action TimedOut;
        public event Action<string> EndingReached;

        public GameState State { get; private set; } = new GameState();

        // View가 데이터(가설 카드·규칙 등)를 찾을 때
        public GameDatabase Database => _database;

        // 열린 화면들 (일지·가설·확대 조사·메뉴). InputRouter가 우클릭·Tab·C·ESC를 여기로 보낸다
        public ScreenStack Screens { get; } = new ScreenStack();

        public PhaseData CurrentPhase { get; private set; }

        // 지금 진행 중인 대화. 없으면 null
        public DialogueRunner Dialogue { get; private set; }

        // 제한 시간이 있는 단계에서만 있다. 시작(Start)은 방향 조작이 가능해지는 순간 화면 쪽이 부른다
        // 멈춤: 대화는 GameFlow가, 일지·단서 상세·가설·ESC 메뉴·판별 질문은 Screens가 (View는 Pause/Resume을 직접 부르지 않는다)
        public InvestigationTimer Timer { get; private set; }

        public bool IsTimedOut { get; private set; }

        // 단서를 모을 수 있는 상태. 시간 초과 뒤에는 false
        public bool CanInvestigate => !IsEnded && CurrentPhase != null && CurrentPhase.kind == PhaseKind.Investigation && !IsTimedOut;

        public string EndingId { get; private set; }

        public bool IsEnded => !string.IsNullOrEmpty(EndingId);

        // 상태를 새로 만들고 첫 단계로 간다
        public bool NewGame(string firstPhaseId)
        {
            State = new GameState(_database != null ? _database.letterClueId : null);
            CurrentPhase = null;
            Dialogue = null;
            Timer = null;
            IsTimedOut = false;
            EndingId = null;
            _inTimeoutDialogue = false;
            _phaseDialogue = null;
            return GoTo(firstPhaseId);
        }

        // 없는 단계거나 엔딩 뒤면 false
        public bool GoTo(string phaseId)
        {
            if (IsEnded || _database == null) return false;
            var phase = _database.Find<PhaseData>(phaseId);
            if (phase == null) return false;

            Timer?.Stop();
            Timer = null;
            Dialogue = null;
            _phaseDialogue = null;
            IsTimedOut = false;
            _inTimeoutDialogue = false;
            // 열린 화면은 단계가 바뀌면 모두 닫는다 (씬이 바뀌면 화면도 사라지고, 시간 초과 뒤 가설 단계는 빈 화면에서 시작)
            Screens.Clear();
            CurrentPhase = phase;
            SyncInvestigation();

            if (phase.HasTimeLimit)
            {
                Timer = new InvestigationTimer(phase.timeLimitSeconds);
                Timer.Expired += OnTimerExpired;
            }
            // 일지·가설·메뉴 등 화면이 열린 동안 멈춘다 (화면의 PauseReason)
            Screens.Timer = Timer;

            phase.onEnter?.Apply(State);
            PhaseChanged?.Invoke(phase);
            if (phase.onEnter != null && phase.onEnter.HasEnding)
            {
                ReachEnding(phase.onEnter.endingId);
                return true;
            }
            StartDialogue(phase.startDialogueId, true);
            return true;
        }

        // 지금 단계의 다음 단계로 (대화 단계를 마칠 때, 조사 단계에서 서재 문으로 스스로 나갈 때)
        public bool CompletePhase()
        {
            if (CurrentPhase == null || IsTimedOut) return false;
            return GoTo(CurrentPhase.nextPhaseId);
        }

        // 대화 시작. 제한 시간 중이면 대화하는 동안 멈춘다
        public bool StartDialogue(string dialogueId) { return StartDialogue(dialogueId, false, null); }

        // 대화 묶음의 특정 대사부터 (예: 판별 답에 따른 반응 대사)
        public bool StartDialogueAt(string dialogueId, string startNodeId) { return StartDialogue(dialogueId, false, startNodeId); }

        bool StartDialogue(string dialogueId, bool phaseStart) { return StartDialogue(dialogueId, phaseStart, null); }

        bool StartDialogue(string dialogueId, bool phaseStart, string startNodeId)
        {
            if (IsEnded || _database == null) return false;
            var data = _database.Find<DialogueData>(dialogueId);
            if (data == null) return false;

            var runner = new DialogueRunner();
            runner.EndingReached += ReachEnding;
            Dialogue = runner;
            if (phaseStart) _phaseDialogue = runner;
            Timer?.Pause(DialoguePause);
            DialogueStarted?.Invoke(runner);
            runner.Start(data, State, startNodeId);
            if (Dialogue == runner && runner.IsFinished) FinishDialogue();
            return true;
        }

        // 매 프레임. 시간을 흘리고, 끝난 대화를 정리한다
        public void Tick(float deltaTime)
        {
            if (IsEnded) return;
            if (Dialogue != null && Dialogue.IsFinished) FinishDialogue();
            Timer?.Tick(deltaTime);
        }

        // 시간 초과로 들어온 가설 단계. 창을 닫을 수 없고(가설 View의 IScreen.CanClose = !IsForcedHypothesis), 빈 칸이 있어도 제출(HypothesisBoard.EvaluateForced)할 수 있다
        public bool IsForcedHypothesis => !IsEnded && CurrentPhase != null && CurrentPhase.kind == PhaseKind.Hypothesis && State.HasFlag(TimeoutFlag);

        // 가설 확정 (정합이든 모순 밀어붙이기든). 결과를 플래그로 남기고 다음 단계(심문)로 간다
        // 빈 칸 제출은 강제 가설 단계에서만 받는다
        // 정합 조합이라도 규칙의 증거 조건을 못 채웠으면 모순 + EvidenceShort로 확정하고 결과 이름(resultKey)은 남기지 않는다 (FINAL v1.0: E2)
        public bool ConfirmHypothesis(HypothesisResult result)
        {
            if (result == null || IsEnded || CurrentPhase == null) return false;
            if (result.Incomplete && !IsForcedHypothesis) return false;
            if (IsEvidenceShort(result))
            {
                State.SetFlag(HypothesisFlagPrefix + HypothesisKind.Contradiction);
                State.SetFlag(HypothesisFlagPrefix + EvidenceShortKey);
            }
            else
            {
                State.SetFlag(HypothesisFlagPrefix + result.Kind);
                if (result.Incomplete) State.SetFlag(HypothesisFlagPrefix + "Incomplete");
                if (!string.IsNullOrEmpty(result.ResultKey)) State.SetFlag(HypothesisFlagPrefix + result.ResultKey);
            }
            GoTo(CurrentPhase.nextPhaseId);
            return true;
        }

        // 정합 조합인데 지금 가진 증거로는 성립하지 않는다
        public bool IsEvidenceShort(HypothesisResult result)
        {
            return result != null && result.Kind == HypothesisKind.Consistent && result.Rule != null
                && result.Rule.evidence != null && !result.Rule.evidence.IsMet(State);
        }

        // 편지 상태 바꾸기 (화면의 숨김·공개 버튼 등). 대화에서는 GameEffect.letterEvent로 바꾼다
        public bool ChangeLetter(LetterEvent letterEvent)
        {
            if (IsEnded) return false;
            return State.ApplyLetter(letterEvent);
        }

        // 엔딩 진입. 이후 진행은 멈춘다 (한 번만)
        public void ReachEnding(string endingId)
        {
            if (IsEnded || string.IsNullOrEmpty(endingId)) return;
            EndingId = endingId;
            Timer?.Stop();
            SyncInvestigation();
            EndingReached?.Invoke(endingId);
        }

        void SyncInvestigation() { State.InvestigationOpen = CanInvestigate; }

        void OnTimerExpired()
        {
            IsTimedOut = true;
            State.SetFlag(TimeoutFlag);
            SyncInvestigation();
            TimedOut?.Invoke();
            if (IsEnded) return;
            // 타임아웃 대화가 없으면 바로 가설 단계로
            _inTimeoutDialogue = true;
            if (StartDialogue(CurrentPhase.timeoutDialogueId)) return;
            _inTimeoutDialogue = false;
            GoTo(CurrentPhase.timeoutPhaseId);
        }

        void FinishDialogue()
        {
            var finished = Dialogue;
            var next = finished != null ? finished.NextDialogueId : null;
            Dialogue = null;
            Timer?.Resume(DialoguePause);
            bool wasPhaseDialogue = finished != null && finished == _phaseDialogue;
            // 다른 대화 묶음으로 이어진다. 이어진 묶음은 원래 묶음의 역할(단계 시작 대화·타임아웃 대화)을 물려받는다
            if (!IsEnded && !string.IsNullOrEmpty(next) && StartDialogue(next, wasPhaseDialogue)) return;
            // 대화 단계는 시작 대화가 끝나면 다음 단계로 (엔딩이 났거나 다음 단계가 없으면 그대로)
            if (wasPhaseDialogue)
            {
                _phaseDialogue = null;
                if (!IsEnded && CurrentPhase != null && CurrentPhase.kind == PhaseKind.Dialogue) CompletePhase();
                return;
            }
            if (!_inTimeoutDialogue || IsEnded) return;
            _inTimeoutDialogue = false;
            GoTo(CurrentPhase.timeoutPhaseId);
        }
    }
}
