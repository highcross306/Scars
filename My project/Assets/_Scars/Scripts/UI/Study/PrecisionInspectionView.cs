using System.Collections.Generic;
using System.Collections;
using Scars.Audio;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Study
{
    // 정밀 감식 (UI02 디자인): 단서 확대 원화 + 오른쪽 감식 기록지
    // 순서는 InspectionSession을 그대로 따른다: (도구: 카드를 원화 위로 끌어 놓기) → (조작 순서: 버튼 · 다이얼) → (판별 질문) → 업그레이드 카드
    // 확대·시약·드래그·다이얼은 물리적 조사라 시간이 계속 흐른다 (PauseReason 없음). 판별 질문 팝업만 멈춘다
    // 소리 (사운드 R2 가이드): 단계마다 InspectableData의 소리 id. 서랍·피아노 줄은 일괄형/분리형 중 하나(stepStyle)
    // 실패(맞지 않는 카드·순서)는 ui_error, 감식이 끝나면 sting_inspect_done (더 구체적인 소리가 같은 프레임에 나면 생략)
    public class PrecisionInspectionView : MonoBehaviour
    {
        const float DialDegreesNeeded = 120f;
        const float StrokeNeeded = 260f;

        readonly InspectionSession _session = new InspectionSession();
        InspectableData _target;
        // 화면은 프리팹 Prefabs/UI/PrecisionInspection에서 꾸민다. 코드는 칸을 채우고 조작을 잇는다
        [SerializeField] CodeScreen screen;
        [SerializeField] JudgmentView judgment;
        [SerializeField] TMP_Text title;
        [SerializeField] Image art;
        [SerializeField] GameObject artTemporary;
        [Tooltip("감식 결과 그림 (InspectableData.resultOverlay)")]
        [SerializeField] Image overlay;
        [Tooltip("도구 카드를 받는 원화 칸")]
        [SerializeField] CardDropTarget dropTarget;
        [SerializeField] Image dropHighlight;
        [SerializeField] TMP_Text record;
        [SerializeField] TMP_Text instruction;
        [SerializeField] TMP_Text status;
        // 가진 카드 칸: 카드가 많으면 위아래로 굴려 본다 (toolTray는 그 안의 내용)
        [SerializeField] ScrollRect toolScroll;
        [SerializeField] RectTransform toolTray;
        [SerializeField] TMP_Text toolTrayTitle;
        [Tooltip("가진 카드 한 장 견본 (Templates 아래 꺼진 칸)")]
        [SerializeField] CardDragToken toolTemplate;
        [SerializeField] RectTransform stepArea;
        [Tooltip("조작 순서 버튼 견본 (Templates 아래 꺼진 칸)")]
        [SerializeField] Button stepTemplate;
        [SerializeField] DialDrag dial;
        [SerializeField] RectTransform strokeArea;
        [SerializeField] StrokeDrag strokeTrack;
        [SerializeField] Image strokeLine;
        [SerializeField] TMP_Text strokeOutside;
        [SerializeField] TMP_Text strokeInside;
        [SerializeField] TMP_Text strokeKnot;
        [Tooltip("진행과 상관없는 확인 동작 (예: 피아노 줄 튕기기)")]
        [SerializeField] Button extra;
        [SerializeField] Button closeButton;
        int _presses;
        bool _animating;
        bool _overlayShown;
        Coroutine _batch;

        public InspectableData Target => IsOpen ? _target : null;

        static GameFlow Flow => GameSession.Flow;

        void Awake()
        {
            dropTarget.Dropped += OnCardDropped;
            dial.Turned += OnDialTurned;
            dial.Began += OnStepGrabbed;
            strokeTrack.Dragging += OnStrokeDragging;
            strokeTrack.Released += OnStrokeReleased;
            strokeTrack.Began += OnStepGrabbed;
            extra.onClick.AddListener(OnExtraAction);
            closeButton.onClick.AddListener(() => screen.Hide());
            screen.Closed += OnClosed;
        }

        // 시간이 다 된 순간: 하던 조작과 연출을 끊고 닫는다 (같은 프레임에 끝난 조작으로 카드를 얻지 않도록)
        public void CloseForTimeout()
        {
            StopBatch();
            if (IsOpen) screen.Hide();
        }

        // 어떻게 닫히든 진행 중이던 일괄 연출과 그 소리를 끊는다 (진행은 남지 않는다)
        void OnClosed()
        {
            if (_batch == null) return;
            StopBatch();
            AudioManager.StopHeld();
        }

        public bool IsOpen => screen != null && screen.IsOpen;

        public void Open(InspectableData target)
        {
            var flow = Flow;
            if (target == null || flow == null) return;
            _target = target;
            _session.Begin(target, flow.State);
            _completePlayed = _session.IsUpgraded;
            StopBatch();
            _presses = 0;
            dial.ResetTotal();
            strokeLine.color = Color.clear;
            status.text = "";
            Refresh();
            _overlayShown = overlay.enabled;
            screen.Show();
            AudioManager.PlayFallback(SoundIds.UiWindowOpen, 1);
        }

        void Update()
        {
            if (!IsOpen) return;
            // 시간 초과가 되면 조사 입력은 잠긴다
            var flow = Flow;
            if (flow == null || !flow.CanInvestigate) screen.Hide();
            float pulse = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            bool waitingForCard = _session.AwaitingItem && !_animating;
            dropHighlight.color = new Color(1f, 0.85f, 0.5f, waitingForCard ? pulse : 0f);
        }

        void OnCardDropped(string cardId)
        {
            if (_animating || !_session.CanDeepInspect() || _session.ItemReady) return;
            if (!_session.AwaitingItem)
            {
                // 조작 순서를 먼저 해야 하는 대상 (itemAfterSteps)
                status.text = "아직 도구를 쓸 때가 아니다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            if (_session.UseItem(cardId))
            {
                status.text = "반응이 나타났다.";
                AudioManager.Play(_target.ItemSoundId);
            }
            else
            {
                status.text = "아무 반응이 없다.";
                AudioManager.Play(SoundIds.UiError);
            }
            AfterAction();
        }

        void OnDialTurned(float total)
        {
            if (_animating || !_session.CanDeepInspect() || !_session.StepsUnlocked || _session.StepsDone) return;
            string step = CurrentStep;
            if (step == null || !step.StartsWith("dial")) return;
            if (total < DialDegreesNeeded)
            {
                status.text = $"회전량 {Mathf.RoundToInt(total)}° / {DialDegreesNeeded:0}°";
                return;
            }
            CompleteStep(step);
            dial.ResetTotal();
            status.text = "다이얼 틈에서 무언가가 묻어 나왔다.";
            AfterAction();
        }

        // 다이얼을 잡거나 줄·솔을 끌기 시작할 때 (그 단계의 시작음)
        void OnStepGrabbed()
        {
            if (_animating || !_session.CanDeepInspect() || !_session.StepsUnlocked || _session.StepsDone) return;
            var step = CurrentStep;
            if (step == null || _target.IsBatchStep(step)) return;
            if (!step.StartsWith("dial") && !IsStrokeStep(step)) return;
            AudioManager.Play(_target.StepStartSoundId(_session.StepProgress));
        }

        static bool IsStrokeStep(string step) { return step != null && (step.StartsWith("drag") || step.StartsWith("brush")); }

        // 솔질(brush…)은 방향 상관없이 쓸어 낸다. 줄 당김(drag…)은 오른쪽(방 안쪽)만 맞다
        bool BrushStep => CurrentStep != null && CurrentStep.StartsWith("brush");

        void OnStrokeDragging(float dx)
        {
            if (!StrokeStepActive) return;
            float width = Mathf.Min(Mathf.Abs(dx), 760f);
            var rt = strokeLine.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(dx >= 0f ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(width, 6f);
            rt.anchoredPosition = Vector2.zero;
            // 안쪽은 푸른 활성화, 바깥쪽은 붉은 경고선 (솔질은 먼지가 걷히는 옅은 색)
            strokeLine.color = BrushStep ? new Color(0.9f, 0.85f, 0.7f, 0.8f)
                : dx >= 0f ? new Color(0.45f, 0.7f, 1f, 0.95f) : new Color(0.9f, 0.2f, 0.2f, 0.95f);
        }

        void OnStrokeReleased(float dx)
        {
            if (!StrokeStepActive) return;
            if (Mathf.Abs(dx) < StrokeNeeded)
            {
                strokeLine.color = Color.clear;
                status.text = BrushStep ? "조금 더 넓게 쓸어 본다." : "줄을 끝까지 당겨 본다.";
                return;
            }
            bool brush = BrushStep;
            if (dx < 0f && !brush)
            {
                status.text = string.IsNullOrEmpty(_target.StepFailMessage) ? "각도가 맞지 않는다." : _target.StepFailMessage;
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            CompleteStep(CurrentStep);
            status.text = brush ? "먼지 아래에서 손자국이 드러났다." : "줄이 지나간 홈의 각도와 맞아떨어진다.";
            AfterAction();
        }

        bool StrokeStepActive
        {
            get
            {
                if (_animating || !_session.CanDeepInspect() || !_session.StepsUnlocked || _session.StepsDone) return false;
                var step = CurrentStep;
                return IsStrokeStep(step) && !_target.IsBatchStep(step);
            }
        }

        void OnStepButton(string step)
        {
            if (_animating) return;
            if (_target.IsBatchStep(step))
            {
                StartBatch(step);
                return;
            }
            if (step != CurrentStep || !_session.StepsUnlocked)
            {
                status.text = "지금은 할 수 없다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            // 분리형: 정해진 횟수만큼 누른다 (서랍 1·2·3단)
            int presses = _target.SplitPresses(step);
            if (presses > 1)
            {
                AudioManager.Play(_target.SplitSoundIds[_presses]);
                _presses++;
                if (_presses < presses)
                {
                    status.text = $"조금 더 당긴다. ({_presses}/{presses})";
                    return;
                }
                _presses = 0;
                _session.ClickStep(step);
            }
            else if (!CompleteStep(step))
            {
                status.text = "지금은 할 수 없다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            status.text = "";
            AfterAction();
        }

        // 단계 하나를 마치고 그 단계의 소리를 낸다
        bool CompleteStep(string step)
        {
            int i = _session.StepProgress;
            if (!_session.ClickStep(step)) return false;
            AudioManager.Play(_target.StepSoundId(i));
            return true;
        }

        // 일괄형: 한 번 누르면 연출 소리와 함께 자동으로 진행된다 (서랍 3단 이동, 줄 자동 당김)
        void StartBatch(string step)
        {
            StopBatch();
            _batch = StartCoroutine(Batch(step));
        }

        void StopBatch()
        {
            if (_batch != null) StopCoroutine(_batch);
            _batch = null;
            _animating = false;
        }

        IEnumerator Batch(string step)
        {
            _animating = true;
            ClearStepButtons();
            AudioManager.PlayHeld(_target.BatchSoundId);
            bool stroke = IsStrokeStep(step);
            if (stroke)
            {
                strokeArea.gameObject.SetActive(true);
                SetStrokeLabels(step);
            }
            float seconds = Mathf.Max(0.1f, _target.BatchSeconds);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                // 화면을 닫으면 연출도 멈춘다 (진행은 남지 않는다)
                if (!IsOpen)
                {
                    _animating = false;
                    _batch = null;
                    yield break;
                }
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                if (stroke) DrawStroke(k * StrokeNeeded * 1.4f, new Color(0.45f, 0.7f, 1f, 0.95f));
                else status.text = k < 0.34f ? "서랍을 당긴다…" : k < 0.67f ? "서랍을 당긴다… …" : "서랍을 당긴다… … …";
                yield return null;
            }
            _animating = false;
            _batch = null;
            // 마지막 프레임 사이에 닫혔거나 시간이 다 됐으면 결과를 남기지 않는다
            var flow = Flow;
            if (!IsOpen || flow == null || !flow.CanInvestigate) yield break;
            if (!_session.ClickStep(step)) { Refresh(); yield break; }
            status.text = stroke ? "줄이 지나간 홈의 각도와 맞아떨어진다." : "서랍이 끝까지 열렸다.";
            AfterAction();
        }

        void DrawStroke(float dx, Color color)
        {
            float width = Mathf.Min(Mathf.Abs(dx), 760f);
            var rt = strokeLine.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(dx >= 0f ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(width, 6f);
            rt.anchoredPosition = Vector2.zero;
            strokeLine.color = color;
        }

        void SetStrokeLabels(string step)
        {
            bool brush = step != null && step.StartsWith("brush");
            strokeOutside.gameObject.SetActive(!brush);
            strokeInside.gameObject.SetActive(!brush);
            strokeKnot.text = brush ? "← 바닥 먼지 쓸기 →" : "● 줄";
            var rt = strokeKnot.rectTransform;
            rt.anchorMin = new Vector2(brush ? 0.1f : 0.42f, 0f);
            rt.anchorMax = new Vector2(brush ? 0.9f : 0.58f, 1f);
        }

        void OnExtraAction()
        {
            if (_target == null || string.IsNullOrEmpty(_target.ExtraActionLabel)) return;
            AudioManager.Play(_target.ExtraActionSoundId);
            if (!string.IsNullOrEmpty(_target.ExtraActionMessage)) status.text = _target.ExtraActionMessage;
        }

        void AfterAction()
        {
            if (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone && _target.Judgment != null)
                judgment.Ask(_target.Judgment, answer =>
                {
                    bool truth = _session.Judge(answer);
                    status.text = truth ? "판단을 기록했다." : "겉보기 해석으로 기록했다.";
                    AudioManager.PlayFallback(SoundIds.StingInspectDone);
                    Refresh();
                    PlayReaction(_target.ReactionNodeFor(answer));
                });
            if (_session.IsUpgraded)
            {
                status.text = "감식 결과를 수첩에 기록했다.";
                // 판별 없이 끝나는 대상 (예: 비밀 서랍 → 편지 본문과 공개·은닉 선택)
                if (_target.Judgment == null && !_completePlayed)
                {
                    _completePlayed = true;
                    AudioManager.PlayFallback(SoundIds.StingInspectDone);
                    PlayReaction(_target.CompleteNodeId);
                }
            }
            Refresh();
        }

        bool _completePlayed;

        // 반응 대사가 있으면 감식 화면을 닫고 대화로 띄운다 (대화 중에는 조사 시간이 멈춘다)
        void PlayReaction(string nodeId)
        {
            var flow = Flow;
            if (flow == null || string.IsNullOrEmpty(nodeId) || string.IsNullOrEmpty(_target.ReactionDialogueId)) return;
            // 빈 반응(지나가는 노드)이면 바로 끝나므로 감식 화면은 그대로 둔다
            if (flow.StartDialogueAt(_target.ReactionDialogueId, nodeId) && flow.Dialogue != null) screen.Hide();
        }

        string CurrentStep
        {
            get
            {
                var steps = _target != null ? _target.Steps : null;
                int i = _session.StepProgress;
                return steps != null && i < steps.Count ? steps[i] : null;
            }
        }

        void Refresh()
        {
            var flow = Flow;
            if (_target == null || flow == null) return;
            var db = flow.Database;
            var card = _session.IsUpgraded ? db.Find<ClueCardData>(_session.UpgradedClueId) : db.Find<ClueCardData>(_target.GrantClueId);
            var baseCard = db.Find<ClueCardData>(_target.GrantClueId);

            title.text = "정밀 감식  |  " + (baseCard != null ? baseCard.Title : !string.IsNullOrEmpty(_target.Title) ? _target.Title : _target.Id);
            // 카드 그림 → 기본 카드 그림 → 대상의 그림 (기본 카드가 없는 책상 서랍은 닫힌 서랍)
            // 서랍은 꺼내기만 남으면 안에 든 것이 드러났으므로 그때부터 얻을 카드의 그림
            var artCard = card != null && card.Image != null ? card : baseCard != null && baseCard.Image != null ? baseCard : null;
            if (artCard == null && _session.OnlyLastStepLeft) artCard = db.Find<ClueCardData>(_target.UpgradeClueId);
            art.sprite = artCard != null ? artCard.Image : _target.Image;
            art.enabled = art.sprite != null;
            artTemporary.SetActive(art.enabled && (artCard != null ? artCard.ImageIsTemporary : _target.ImageIsTemporary));
            overlay.sprite = _target.ResultOverlay;
            // 보통은 업그레이드 뒤에, overlayBeforeJudgment면 도구·조작을 마친 순간부터 (판별 전·기본 카드 유지도)
            bool revealed = _session.IsUpgraded || (_target.OverlayBeforeJudgment
                && (_session.IsBaseCardKept || (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone)));
            overlay.enabled = revealed && _target.ResultOverlay != null;
            if (overlay.enabled && !_overlayShown && IsOpen && _target.OverlayBeforeJudgment)
                AudioManager.PlayDelayed(_target.RevealSoundId, 0.5f);
            _overlayShown = overlay.enabled;
            record.text = card != null ? card.Description : _target.Observation ?? "";

            bool deep = _session.CanDeepInspect();
            instruction.text = _session.IsUpgraded ? "감식을 마쳤다."
                : _session.IsBaseCardKept ? "판단을 마쳤다. 다시 감식할 수 없다."
                : !_session.HasDeepInspection ? "더 감식할 것이 없다. 관찰 내용만 수첩에 남는다."
                : deep ? _target.Instruction : "먼저 현장에서 이 대상을 관찰해야 한다.";

            bool needCard = _session.AwaitingItem && !_animating;
            bool trayWasOpen = toolScroll.gameObject.activeSelf;
            toolScroll.gameObject.SetActive(needCard);
            toolTrayTitle.gameObject.SetActive(needCard);
            if (needCard)
            {
                FillTools(flow);
                // 새로 열 때만 맨 위로 (굴려 보는 중에 다시 채워져도 자리를 지킨다)
                if (!trayWasOpen) toolTray.anchoredPosition = Vector2.zero;
            }

            extra.gameObject.SetActive(!string.IsNullOrEmpty(_target.ExtraActionLabel));
            UIKit.LabelOf(extra).text = _target.ExtraActionLabel ?? "";
            if (_animating) return;

            string step = deep && _session.StepsUnlocked && !_session.StepsDone ? CurrentStep : null;
            bool batch = step != null && _target.IsBatchStep(step);
            bool dialStep = step != null && !batch && step.StartsWith("dial");
            bool strokeStep = step != null && !batch && IsStrokeStep(step);
            dial.gameObject.SetActive(dialStep);
            strokeArea.gameObject.SetActive(strokeStep);
            if (strokeStep) SetStrokeLabels(step);
            ClearStepButtons();
            if (step != null && !dialStep && !strokeStep) AddStepButton(step);
        }

        void FillTools(GameFlow flow)
        {
            UIKit.DestroyChildren(toolTray);
            foreach (var id in flow.State.Clues.All)
            {
                var card = flow.Database.Find<ClueCardData>(id);
                var token = Instantiate(toolTemplate, toolTray);
                token.name = "Card_" + id;
                token.GetComponentInChildren<TMP_Text>(true).text = card != null ? card.Title : id;
                token.CardId = id;
            }
        }

        readonly List<GameObject> _stepButtons = new List<GameObject>();

        void ClearStepButtons()
        {
            foreach (var b in _stepButtons) Destroy(b);
            _stepButtons.Clear();
        }

        void AddStepButton(string step)
        {
            int i = _session.StepProgress;
            var labels = _target.StepLabels;
            string text = labels != null && i < labels.Count && !string.IsNullOrEmpty(labels[i]) ? labels[i] : step;
            if (_target.IsBatchStep(step) && !string.IsNullOrEmpty(_target.BatchLabel)) text = _target.BatchLabel;
            // 견본 버튼은 확인음이 없다 (단계 소리가 따로 난다)
            var button = Instantiate(stepTemplate, stepArea);
            button.name = "Step_" + step;
            UIKit.LabelOf(button).text = text;
            button.onClick.AddListener(() => OnStepButton(step));
            _stepButtons.Add(button.gameObject);
        }
    }
}
