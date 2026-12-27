using System.Collections;
using System.Collections.Generic;
using Scars.Audio;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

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
        CodeScreen _screen;
        JudgmentView _judgment;

        Text _title;
        Image _art;
        Image _overlay;
        GameObject _artTemporary;
        Text _record;
        Text _instruction;
        Text _status;
        RectTransform _toolTray;
        Text _toolTrayTitle;
        RectTransform _stepArea;
        DialDrag _dial;
        RectTransform _strokeArea;
        Image _strokeLine;
        Image _dropHighlight;
        Text _strokeOutside;
        Text _strokeInside;
        Text _strokeKnot;
        Button _extra;
        int _presses;
        bool _animating;
        bool _overlayShown;
        Coroutine _batch;

        public InspectableData Target => IsOpen ? _target : null;

        static GameFlow Flow => GameManager.Instance != null ? GameManager.Instance.Flow : null;

        public static PrecisionInspectionView Create(Transform parent)
        {
            var canvas = UIKit.Canvas("PrecisionInspectionCanvas", parent, 5);
            var view = canvas.gameObject.AddComponent<PrecisionInspectionView>();
            view.Build((RectTransform)canvas.transform);
            view._judgment = JudgmentView.Create(parent);
            return view;
        }

        public bool IsOpen => _screen != null && _screen.IsOpen;

        public void Open(InspectableData target)
        {
            var flow = Flow;
            if (target == null || flow == null) return;
            _target = target;
            _session.Begin(target, flow.State);
            _completePlayed = _session.IsUpgraded;
            StopBatch();
            _presses = 0;
            _dial.ResetTotal();
            _strokeLine.color = Color.clear;
            _status.text = "";
            Refresh();
            _overlayShown = _overlay.enabled;
            _screen.Show();
            AudioManager.PlayFallback(SoundIds.UiWindowOpen, 1);
        }

        void Build(RectTransform root)
        {
            var layer = UIKit.Rect("Inspection", root);
            UIKit.Stretch(layer);
            UIKit.Dimmer(layer, 0.7f);

            var frame = UIKit.Image("Frame", layer, ScarsArt.PanelDark, Color.white, true);
            UIKit.Anchor(frame, 0.04f, 0.07f, 0.96f, 0.93f);

            var titleBar = UIKit.Image("TitleBar", frame.transform, (Sprite)null, new Color32(52, 30, 26, 235));
            UIKit.Anchor(titleBar, 0.02f, 0.9f, 0.66f, 0.975f);
            _title = UIKit.Text("Title", titleBar.transform, "", 28, ScarsPalette.Parchment, TextAnchor.MiddleLeft, true);
            UIKit.Stretch(_title.rectTransform, 18f, 0f);

            // 원화 (도구 카드를 받는 곳)
            var artFrame = UIKit.Image("ArtFrame", frame.transform, (Sprite)null, new Color32(12, 10, 10, 255), true);
            UIKit.Anchor(artFrame, 0.02f, 0.04f, 0.66f, 0.88f);
            var outline = artFrame.gameObject.AddComponent<Outline>();
            outline.effectColor = ScarsPalette.Gold;
            outline.effectDistance = new Vector2(2f, -2f);
            _art = UIKit.Image("Art", artFrame.transform, (Sprite)null, Color.white);
            _art.preserveAspect = true;
            UIKit.Stretch(_art.rectTransform, 6f, 6f);
            _artTemporary = UIKit.TemporaryLabel(_art);
            _overlay = UIKit.Image("ResultOverlay", artFrame.transform, (Sprite)null, new Color(1f, 1f, 1f, 0.85f));
            _overlay.preserveAspect = true;
            UIKit.Anchor(_overlay, 0.28f, 0.2f, 0.72f, 0.8f);
            _dropHighlight = UIKit.Image("DropHighlight", artFrame.transform, ScarsArt.HintRing, new Color(1f, 0.85f, 0.5f, 0.0f));
            _dropHighlight.preserveAspect = true;
            UIKit.Anchor(_dropHighlight, 0.35f, 0.3f, 0.65f, 0.7f);
            var drop = artFrame.gameObject.AddComponent<CardDropTarget>();
            drop.Dropped = OnCardDropped;

            // 조작 순서 (다이얼 또는 버튼)
            _stepArea = UIKit.Rect("Steps", artFrame.transform);
            UIKit.Anchor(_stepArea, 0.6f, 0.08f, 0.98f, 0.6f);
            var dial = UIKit.Image("Dial", _stepArea, ScarsArt.DialHandle, Color.white, true);
            dial.preserveAspect = true;
            UIKit.Stretch(dial.rectTransform);
            _dial = dial.gameObject.AddComponent<DialDrag>();
            _dial.Turned = OnDialTurned;
            _dial.Began = OnStepGrabbed;

            // 당김 궤적 (피아노 줄): 가운데에서 왼쪽(방 바깥쪽) 또는 오른쪽(방 안쪽)으로 끌어 당긴다
            _strokeArea = UIKit.Rect("Stroke", artFrame.transform);
            UIKit.Anchor(_strokeArea, 0.06f, 0.4f, 0.94f, 0.6f);
            var track = UIKit.Image("Track", _strokeArea, (Sprite)null, new Color(0f, 0f, 0f, 0.45f), true);
            UIKit.Stretch(track.rectTransform);
            _strokeLine = UIKit.Image("Line", _strokeArea, (Sprite)null, Color.clear);
            _strokeLine.raycastTarget = false;
            _strokeOutside = UIKit.Text("Outside", _strokeArea, "← 방 바깥쪽", 19, ScarsPalette.Parchment, TextAnchor.MiddleLeft);
            UIKit.Anchor(_strokeOutside, 0.02f, 0f, 0.4f, 1f);
            _strokeOutside.raycastTarget = false;
            _strokeInside = UIKit.Text("Inside", _strokeArea, "방 안쪽 →", 19, ScarsPalette.Parchment, TextAnchor.MiddleRight);
            UIKit.Anchor(_strokeInside, 0.6f, 0f, 0.98f, 1f);
            _strokeInside.raycastTarget = false;
            _strokeKnot = UIKit.Text("Knot", _strokeArea, "● 줄", 20, ScarsPalette.Gold, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(_strokeKnot, 0.42f, 0f, 0.58f, 1f);
            _strokeKnot.raycastTarget = false;
            var stroke = track.gameObject.AddComponent<StrokeDrag>();
            stroke.Dragging = OnStrokeDragging;
            stroke.Released = OnStrokeReleased;
            stroke.Began = OnStepGrabbed;

            // 진행과 상관없는 확인 동작 (예: 피아노 줄 튕기기)
            _extra = UIKit.Button("ExtraAction", artFrame.transform, "", OnExtraAction, 19);
            UIKit.Anchor(_extra, 0.04f, 0.03f, 0.34f, 0.12f);
            UiButtonSound.SetClickSound(_extra, null);

            // 감식 기록지
            var paper = UIKit.Image("Record", frame.transform, ScarsArt.PanelPaper, Color.white);
            UIKit.Anchor(paper, 0.68f, 0.33f, 0.98f, 0.975f);
            var head = UIKit.Text("Head", paper.transform, "감식 기록", 22, ScarsPalette.Burgundy, TextAnchor.UpperLeft, true);
            UIKit.Anchor(head, 0.08f, 0.88f, 0.92f, 0.95f);
            _record = UIKit.Text("Body", paper.transform, "", 21, ScarsPalette.Ink, TextAnchor.UpperLeft);
            UIKit.Anchor(_record, 0.08f, 0.36f, 0.92f, 0.86f);
            _instruction = UIKit.Text("Instruction", paper.transform, "", 19, ScarsPalette.InkFaint, TextAnchor.UpperLeft);
            UIKit.Anchor(_instruction, 0.08f, 0.16f, 0.92f, 0.35f);
            _status = UIKit.Text("Status", paper.transform, "", 18, ScarsPalette.Burgundy, TextAnchor.UpperLeft, true);
            UIKit.Anchor(_status, 0.08f, 0.03f, 0.92f, 0.16f);

            // 도구 칸: 가진 카드를 원화 위로 끌어 놓는다
            _toolTrayTitle = UIKit.Text("ToolTitle", frame.transform, "가진 카드 (원화 위로 끌어 놓기)", 18, ScarsPalette.Gold);
            UIKit.Anchor(_toolTrayTitle, 0.68f, 0.27f, 0.98f, 0.32f);
            _toolTray = UIKit.Rect("ToolTray", frame.transform);
            UIKit.Anchor(_toolTray, 0.68f, 0.12f, 0.98f, 0.27f);
            var grid = _toolTray.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(250f, 50f);
            grid.spacing = new Vector2(10f, 8f);

            var close = UIKit.Button("Close", frame.transform, "현장으로 돌아가기", () => _screen.Hide(), 21);
            UiButtonSound.SetClickSound(close, SoundIds.UiWindowClose);
            UIKit.Anchor(close, 0.74f, 0.025f, 0.98f, 0.1f);
            UIKit.AddIcon(close, ScarsArt.IconBack);

            _screen = CodeScreen.Create(layer.gameObject, null);
        }

        void Update()
        {
            if (!IsOpen) return;
            // 시간 초과가 되면 조사 입력은 잠긴다
            var flow = Flow;
            if (flow == null || !flow.CanInvestigate) _screen.Hide();
            float pulse = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            bool waitingForCard = _session.AwaitingItem && !_animating;
            _dropHighlight.color = new Color(1f, 0.85f, 0.5f, waitingForCard ? pulse : 0f);
        }

        void OnCardDropped(string cardId)
        {
            if (_animating || !_session.CanDeepInspect() || _session.ItemReady) return;
            if (!_session.AwaitingItem)
            {
                // 조작 순서를 먼저 해야 하는 대상 (itemAfterSteps)
                _status.text = "아직 도구를 쓸 때가 아니다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            if (_session.UseItem(cardId))
            {
                _status.text = "반응이 나타났다.";
                AudioManager.Play(_target.itemSoundId);
            }
            else
            {
                _status.text = "아무 반응이 없다.";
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
                _status.text = $"회전량 {Mathf.RoundToInt(total)}° / {DialDegreesNeeded:0}°";
                return;
            }
            CompleteStep(step);
            _dial.ResetTotal();
            _status.text = "다이얼 틈에서 무언가가 묻어 나왔다.";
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
            var rt = _strokeLine.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(dx >= 0f ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(width, 6f);
            rt.anchoredPosition = Vector2.zero;
            // 안쪽은 푸른 활성화, 바깥쪽은 붉은 경고선 (솔질은 먼지가 걷히는 옅은 색)
            _strokeLine.color = BrushStep ? new Color(0.9f, 0.85f, 0.7f, 0.8f)
                : dx >= 0f ? new Color(0.45f, 0.7f, 1f, 0.95f) : new Color(0.9f, 0.2f, 0.2f, 0.95f);
        }

        void OnStrokeReleased(float dx)
        {
            if (!StrokeStepActive) return;
            if (Mathf.Abs(dx) < StrokeNeeded)
            {
                _strokeLine.color = Color.clear;
                _status.text = BrushStep ? "조금 더 넓게 쓸어 본다." : "줄을 끝까지 당겨 본다.";
                return;
            }
            bool brush = BrushStep;
            if (dx < 0f && !brush)
            {
                _status.text = string.IsNullOrEmpty(_target.stepFailMessage) ? "각도가 맞지 않는다." : _target.stepFailMessage;
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            CompleteStep(CurrentStep);
            _status.text = brush ? "먼지 아래에서 손자국이 드러났다." : "줄이 지나간 홈의 각도와 맞아떨어진다.";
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
                _status.text = "지금은 할 수 없다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            // 분리형: 정해진 횟수만큼 누른다 (서랍 1·2·3단)
            int presses = _target.SplitPresses(step);
            if (presses > 1)
            {
                AudioManager.Play(_target.splitSoundIds[_presses]);
                _presses++;
                if (_presses < presses)
                {
                    _status.text = $"조금 더 당긴다. ({_presses}/{presses})";
                    return;
                }
                _presses = 0;
                _session.ClickStep(step);
            }
            else if (!CompleteStep(step))
            {
                _status.text = "지금은 할 수 없다.";
                AudioManager.Play(SoundIds.UiError);
                return;
            }
            _status.text = "";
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
            AudioManager.Play(_target.batchSoundId);
            bool stroke = IsStrokeStep(step);
            if (stroke)
            {
                _strokeArea.gameObject.SetActive(true);
                SetStrokeLabels(step);
            }
            float seconds = Mathf.Max(0.1f, _target.batchSeconds);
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
                else _status.text = k < 0.34f ? "서랍을 당긴다…" : k < 0.67f ? "서랍을 당긴다… …" : "서랍을 당긴다… … …";
                yield return null;
            }
            _animating = false;
            _batch = null;
            if (!_session.ClickStep(step)) { Refresh(); yield break; }
            _status.text = stroke ? "줄이 지나간 홈의 각도와 맞아떨어진다." : "서랍이 끝까지 열렸다.";
            AfterAction();
        }

        void DrawStroke(float dx, Color color)
        {
            float width = Mathf.Min(Mathf.Abs(dx), 760f);
            var rt = _strokeLine.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(dx >= 0f ? 0f : 1f, 0.5f);
            rt.sizeDelta = new Vector2(width, 6f);
            rt.anchoredPosition = Vector2.zero;
            _strokeLine.color = color;
        }

        void SetStrokeLabels(string step)
        {
            bool brush = step != null && step.StartsWith("brush");
            _strokeOutside.gameObject.SetActive(!brush);
            _strokeInside.gameObject.SetActive(!brush);
            _strokeKnot.text = brush ? "← 바닥 먼지 쓸기 →" : "● 줄";
            var rt = _strokeKnot.rectTransform;
            rt.anchorMin = new Vector2(brush ? 0.1f : 0.42f, 0f);
            rt.anchorMax = new Vector2(brush ? 0.9f : 0.58f, 1f);
        }

        void OnExtraAction()
        {
            if (_target == null || string.IsNullOrEmpty(_target.extraActionLabel)) return;
            AudioManager.Play(_target.extraActionSoundId);
            if (!string.IsNullOrEmpty(_target.extraActionMessage)) _status.text = _target.extraActionMessage;
        }

        void AfterAction()
        {
            if (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone && _target.judgment != null)
                _judgment.Ask(_target.judgment, answer =>
                {
                    bool truth = _session.Judge(answer);
                    _status.text = truth ? "판단을 기록했다." : "겉보기 해석으로 기록했다.";
                    AudioManager.PlayFallback(SoundIds.StingInspectDone);
                    Refresh();
                    PlayReaction(_target.ReactionNodeFor(answer));
                });
            if (_session.IsUpgraded)
            {
                _status.text = "감식 결과를 수첩에 기록했다.";
                // 판별 없이 끝나는 대상 (예: 비밀 서랍 → 편지 본문과 공개·은닉 선택)
                if (_target.judgment == null && !_completePlayed)
                {
                    _completePlayed = true;
                    AudioManager.PlayFallback(SoundIds.StingInspectDone);
                    PlayReaction(_target.completeNodeId);
                }
            }
            Refresh();
        }

        bool _completePlayed;

        // 반응 대사가 있으면 감식 화면을 닫고 대화로 띄운다 (대화 중에는 조사 시간이 멈춘다)
        void PlayReaction(string nodeId)
        {
            var flow = Flow;
            if (flow == null || string.IsNullOrEmpty(nodeId) || string.IsNullOrEmpty(_target.reactionDialogueId)) return;
            // 빈 반응(지나가는 노드)이면 바로 끝나므로 감식 화면은 그대로 둔다
            if (flow.StartDialogueAt(_target.reactionDialogueId, nodeId) && flow.Dialogue != null) _screen.Hide();
        }

        string CurrentStep
        {
            get
            {
                var steps = _target != null ? _target.steps : null;
                int i = _session.StepProgress;
                return steps != null && i < steps.Length ? steps[i] : null;
            }
        }

        void Refresh()
        {
            var flow = Flow;
            if (_target == null || flow == null) return;
            var db = flow.Database;
            var card = _session.IsUpgraded ? db.Find<ClueCardData>(_session.UpgradedClueId) : db.Find<ClueCardData>(_target.grantClueId);
            var baseCard = db.Find<ClueCardData>(_target.grantClueId);

            _title.text = "정밀 감식  |  " + (baseCard != null ? baseCard.title : !string.IsNullOrEmpty(_target.title) ? _target.title : _target.Id);
            // 카드 그림 → 기본 카드 그림 → 대상의 그림 (기본 카드가 없는 책상 서랍은 처음부터 편지 임시 그림)
            var artCard = card != null && card.image != null ? card : baseCard != null && baseCard.image != null ? baseCard : null;
            _art.sprite = artCard != null ? artCard.image : _target.image;
            _art.enabled = _art.sprite != null;
            _artTemporary.SetActive(_art.enabled && (artCard != null ? artCard.imageIsTemporary : _target.imageIsTemporary));
            _overlay.sprite = _target.resultOverlay;
            // 보통은 업그레이드 뒤에, overlayBeforeJudgment면 도구·조작을 마친 순간부터 (판별 전·기본 카드 유지도)
            bool revealed = _session.IsUpgraded || (_target.overlayBeforeJudgment
                && (_session.IsBaseCardKept || (_session.CanDeepInspect() && _session.ItemReady && _session.StepsDone)));
            _overlay.enabled = revealed && _target.resultOverlay != null;
            if (_overlay.enabled && !_overlayShown && IsOpen && _target.overlayBeforeJudgment)
                AudioManager.PlayDelayed(_target.revealSoundId, 0.5f);
            _overlayShown = _overlay.enabled;
            _record.text = card != null ? card.description : _target.observation ?? "";

            bool deep = _session.CanDeepInspect();
            _instruction.text = _session.IsUpgraded ? "감식을 마쳤다."
                : _session.IsBaseCardKept ? "판단을 마쳤다. 다시 감식할 수 없다."
                : !_session.HasDeepInspection ? "더 감식할 것이 없다. 관찰 내용만 수첩에 남는다."
                : deep ? _target.instruction : "먼저 현장에서 이 대상을 관찰해야 한다.";

            bool needCard = _session.AwaitingItem && !_animating;
            _toolTray.gameObject.SetActive(needCard);
            _toolTrayTitle.gameObject.SetActive(needCard);
            if (needCard) FillTools(flow);

            _extra.gameObject.SetActive(!string.IsNullOrEmpty(_target.extraActionLabel));
            UIKit.LabelOf(_extra).text = _target.extraActionLabel ?? "";
            if (_animating) return;

            string step = deep && _session.StepsUnlocked && !_session.StepsDone ? CurrentStep : null;
            bool batch = step != null && _target.IsBatchStep(step);
            bool dialStep = step != null && !batch && step.StartsWith("dial");
            bool strokeStep = step != null && !batch && IsStrokeStep(step);
            _dial.gameObject.SetActive(dialStep);
            _strokeArea.gameObject.SetActive(strokeStep);
            if (strokeStep) SetStrokeLabels(step);
            ClearStepButtons();
            if (step != null && !dialStep && !strokeStep) AddStepButton(step);
        }

        void FillTools(GameFlow flow)
        {
            UIKit.DestroyChildren(_toolTray);
            foreach (var id in flow.State.Clues.All)
            {
                var card = flow.Database.Find<ClueCardData>(id);
                var token = UIKit.Image("Card_" + id, _toolTray, ScarsArt.ButtonNormal, Color.white, true);
                var label = UIKit.Text("Label", token.transform, card != null ? card.title : id, 17, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
                UIKit.Stretch(label.rectTransform, 10f, 2f);
                token.gameObject.AddComponent<CardDragToken>().CardId = id;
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
            var labels = _target.stepLabels;
            string text = labels != null && i < labels.Length && !string.IsNullOrEmpty(labels[i]) ? labels[i] : step;
            if (_target.IsBatchStep(step) && !string.IsNullOrEmpty(_target.batchLabel)) text = _target.batchLabel;
            var button = UIKit.Button("Step_" + step, _stepArea, text, () => OnStepButton(step), 20);
            // 단계 소리가 따로 난다 (확인음 없음)
            UiButtonSound.SetClickSound(button, null);
            UIKit.Anchor(button, 0.05f, 0.02f, 0.95f, 0.2f);
            _stepButtons.Add(button.gameObject);
        }
    }
}
