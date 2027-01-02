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
        bool _heldPaused;
        Coroutine _revealAudio;
        float _revealLeft;
        int _lastSecond = -1;
        bool _wasPaused;
        bool _askPending;
        Sprite _drawerOpen;
        string _heading;
        bool InFront => IsOpen && (GameSession.Screens == null || ReferenceEquals(GameSession.Screens.Top, screen));
        bool IsCovered => IsOpen && !InFront;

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
            record.color = instruction.color = status.color = ScarsPalette.Ink;
            record.fontSize = Mathf.Max(record.fontSize, 22f);
            instruction.fontSize = Mathf.Max(instruction.fontSize, 20f);
            status.fontSize = Mathf.Max(status.fontSize, 20f);
            _drawerOpen = Resources.Load<Sprite>("DrawerOpen");
            // Keep direction labels legible against the metal photograph.
            var backdrop = UIKit.Image("StrokeDirectionBackdrop", strokeArea, (Sprite)null, new Color(0.02f, 0.02f, 0.02f, 0.80f));
            UIKit.Stretch(backdrop.rectTransform, 0f, 0f);
            backdrop.transform.SetAsFirstSibling();
            strokeInside.color = strokeOutside.color = strokeKnot.color = ScarsPalette.Parchment;
        }

        // 시간이 다 된 순간: 하던 조작과 연출을 끊고 닫는다 (같은 프레임에 끝난 조작으로 카드를 얻지 않도록)
        public void CloseForTimeout()
        {
            StopBatch();
            CancelReveal();
            AudioManager.StopHeld();
            if (IsOpen) screen.Hide();
        }

        // 어떻게 닫히든 진행 중이던 일괄 연출과 그 소리를 끊는다 (진행은 남지 않는다)
        void OnClosed()
        {
            StopBatch();
            CancelReveal();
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
            _lastSecond = -1;
            _askPending = false;
            _revealLeft = 0f;
            dial.ResetTotal();
            strokeLine.color = Color.clear;
            status.text = "";
            Refresh();
            _overlayShown = overlay.enabled;
            screen.Show();
            Canvas.ForceUpdateCanvases();
            if (dial.gameObject.activeSelf) AlignDial();
            UpdateHeading();
            AudioManager.PlayFallback(SoundIds.UiWindowOpen, 1);
        }

        void Update()
        {
            if (!IsOpen) return;
            // 시간 초과가 되면 조사 입력은 잠긴다
            var flow = Flow;
            if (flow == null || !flow.CanInvestigate) { CloseForTimeout(); return; }
            UpdateHeading();
            bool covered = IsCovered;
            if (_batch != null && _heldPaused != covered) { _heldPaused = covered; AudioManager.PauseHeld(covered); }
            if (_askPending && !covered)
            {
                _revealLeft -= Time.unscaledDeltaTime;
                if (_revealLeft <= 0f) { _askPending = false; AskJudgment(); }
            }
            float pulse = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            bool waitingForCard = _session.AwaitingItem && !_animating && InFront;
            dropHighlight.color = new Color(1f, 0.85f, 0.5f, waitingForCard ? pulse : 0f);
        }

        void UpdateHeading()
        {
            var timer = Flow?.Timer;
            if (timer == null) { title.text = _heading; return; }
            int seconds = timer.DisplaySeconds;
            if (seconds == _lastSecond && timer.IsPaused == _wasPaused) return;
            _lastSecond = seconds;
            _wasPaused = timer.IsPaused;
            title.text = $"{_heading}   {seconds / 60:00}:{seconds % 60:00}  {(timer.IsPaused ? "시간 멈춤" : "시간 진행 중")}";
        }

        void CancelReveal()
        {
            _askPending = false;
            _revealLeft = 0f;
            AudioManager.CancelDelayed(_revealAudio);
            _revealAudio = null;
        }

        void AlignDial()
        {
            if (art.sprite == null) return;
            var rt = (RectTransform)dial.transform;
            var ar = art.rectTransform;
            rt.SetParent(ar, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float w = ar.rect.width, h = ar.rect.height;
            var size = art.sprite.rect.size;
            if (w <= 0f || h <= 0f || size.x <= 0f || size.y <= 0f) return;
            float k = Mathf.Min(w / size.x, h / size.y);
            w = size.x * k; h = size.y * k;
            // Source illustration centre (39%, 48.4% from top), inner dial radius ~19.75% width.
            rt.anchoredPosition = new Vector2(-0.107f * w, 0.018f * h);
            rt.sizeDelta = Vector2.one * (0.395f * w);
            var dialImage = dial.GetComponent<Image>();
            if (dialImage != null) { dialImage.preserveAspect = true; dialImage.color = new Color(1f, 1f, 1f, 0.62f); }
            rt.SetAsLastSibling();
        }

        void OnCardDropped(string cardId)
        {
            if (!InFront || _askPending) return;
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
            if (!InFront || _askPending) return;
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
            if (!InFront || _askPending) return;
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
            if (!BrushStep)
            {
                int percent = Mathf.Clamp(Mathf.RoundToInt(100f * Mathf.Abs(dx) / StrokeNeeded), 0, 100);
                status.text = dx < 0f ? $"바깥쪽 {percent}%  ·  방향이 맞지 않는다." : percent >= 100 ? "안쪽 100%  ·  지금 놓는다." : $"안쪽 {percent}%  ·  오른쪽으로 더 당긴다.";
            }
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
                status.text = BrushStep ? "조금 더 넓게 쓸어 본다." : "가운데 줄을 오른쪽으로 더 당겨 본다.";
                return;
            }
            bool brush = BrushStep;
            if (dx < 0f && !brush)
            {
                status.text = "바깥쪽은 맞지 않는다. 오른쪽 안쪽으로 당겨 본다.";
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
                if (!InFront || _askPending || _animating || !_session.CanDeepInspect() || !_session.StepsUnlocked || _session.StepsDone) return false;
                var step = CurrentStep;
                return IsStrokeStep(step) && !_target.IsBatchStep(step);
            }
        }

        void OnStepButton(string step)
        {
            if (!InFront || _askPending || _animating) return;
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
            _heldPaused = false;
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
            for (float t = 0f; t < seconds;)
            {
                // 화면을 닫으면 연출도 멈춘다 (진행은 남지 않는다)
                if (!IsOpen)
                {
                    _animating = false;
                    _batch = null;
                    yield break;
                }
                if (IsCovered) { yield return null; continue; }
                t += Time.unscaledDeltaTime;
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
            if (!InFront || _askPending) return;
            if (_target == null || string.IsNullOrEmpty(_target.ExtraActionLabel)) return;
            AudioManager.Play(_target.ExtraActionSoundId);
            if (!string.IsNullOrEmpty(_target.ExtraActionMessage)) status.text = _target.ExtraActionMessage;
        }

        void AskJudgment()
        {
            if (!InFront || !_session.CanDeepInspect() || !_session.ItemReady || !_session.StepsDone || _target.Judgment == null) return;
            judgment.Ask(_target.Judgment, answer =>
                {
                    bool truth = _session.Judge(answer);
                    status.text = truth ? "판단을 기록했다." : "겉보기 해석으로 기록했다.";
                    AudioManager.PlayFallback(SoundIds.StingInspectDone);
                    Refresh();
                    PlayReaction(_target.ReactionNodeFor(answer));
                });
        }

        void AfterAction()
        {
            // Reveal the image first; the judgment appears after the reveal (r2 observed ~1.1 s).
            Refresh();
            if (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone && _target.Judgment != null)
            {
                if (_target.OverlayBeforeJudgment) { _askPending = true; _revealLeft = 1.1f; }
                else AskJudgment();
            }
            if (_session.IsUpgraded)
            {
                status.text = "감식 결과를 수첩에 기록했다.";
                // 판별 없이 끝나는 대상 (예: 비밀 서랍 → 편지 본문과 공개·은닉 선택)
                if (_target.Judgment == null && !_completePlayed)
                {
                    _completePlayed = true;
                    AudioManager.PlayDelayed(SoundIds.StingInspectDone, 0.5f);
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

            _heading = "정밀 감식  |  " + (baseCard != null ? baseCard.Title : !string.IsNullOrEmpty(_target.Title) ? _target.Title : _target.Id);
            _lastSecond = -1;
            UpdateHeading();
            // 카드 그림 → 기본 카드 그림 → 대상의 그림 (기본 카드가 없는 책상 서랍은 닫힌 서랍)
            // 서랍은 꺼내기만 남으면 안에 든 것이 드러났으므로 그때부터 얻을 카드의 그림
            var artCard = card != null && card.Image != null ? card : baseCard != null && baseCard.Image != null ? baseCard : null;
            if (artCard == null && _session.OnlyLastStepLeft) artCard = db.Find<ClueCardData>(_target.UpgradeClueId);
            art.sprite = artCard != null ? artCard.Image : _target.Image;
            if (_target.Id == "inspect-letter" && _session.StepProgress == 1 && _drawerOpen != null)
            {
                art.sprite = _drawerOpen;
                status.text = "열린 서랍 안쪽에 황동 스위치가 보인다.";
            }
            else if (_target.Id == "inspect-letter" && _session.StepProgress == 2)
                status.text = "황동 스위치를 누르자 서랍 바닥 아래에서 닥터 로이의 편지가 드러났다.";
            art.enabled = art.sprite != null;
            artTemporary.SetActive(art.enabled && (artCard != null ? artCard.ImageIsTemporary : _target.ImageIsTemporary));
            overlay.sprite = _target.ResultOverlay;
            // 보통은 업그레이드 뒤에, overlayBeforeJudgment면 도구·조작을 마친 순간부터 (판별 전·기본 카드 유지도)
            bool revealed = _session.IsUpgraded || (_target.OverlayBeforeJudgment
                && (_session.IsBaseCardKept || (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone)));
            overlay.enabled = revealed && _target.ResultOverlay != null;
            if (overlay.enabled && !_overlayShown && IsOpen && _target.OverlayBeforeJudgment)
                _revealAudio = AudioManager.PlayDelayed(_target.RevealSoundId, 0.26f);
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
            if (dialStep) { Canvas.ForceUpdateCanvases(); AlignDial(); instruction.text = "금고 그림의 눈금을 잡고 120° 돌린다."; }
            strokeArea.gameObject.SetActive(strokeStep);
            if (strokeStep) { SetStrokeLabels(step); if (!BrushStep) instruction.text = "가운데 줄을 잡고 좌우로 끌어 마찰 방향을 찾는다. 100%에서 놓는다."; }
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
