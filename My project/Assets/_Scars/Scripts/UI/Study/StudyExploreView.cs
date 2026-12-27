using System;
using System.Collections.Generic;
using Scars.Audio;
using Scars.Clues;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI.Study
{
    // 서재 탐색 화면 (UI01 디자인): 승인된 서재 배경 한 장 + 투명 조사 영역 6개 + 상단 HUD + 하단 키 안내 + 회중시계
    // 탐색 중에는 그림을 넓게 보여 주고, 마우스가 가까이 갔을 때와 Space(누르는 동안)만 조사 대상의 고리를 표시한다 (고리 원 안을 누르면 조사)
    // 클릭 → 획득 단계(InspectionSession.Collect) → 관찰 카드. 심층 검식은 관찰 카드의 [자세히 조사]로 정밀 감식 화면을 연다
    // 씬에는 이 컴포넌트 하나만 둔다. UI는 Awake에서 코드로 만든다 (다른 Canvas보다 아래: sortingOrder -10)
    public class StudyExploreView : MonoBehaviour
    {
        [SerializeField] string locationTitle = "SCENE 02  |  에드워드 경의 서재";
        [Tooltip("조사 대상 배치. 좌표는 승인 배경 BG_Study_Approved_Current 기준 % (UI01 ClueAnchors.csv)")]
        [SerializeField] List<StudySpotLayout> spots = new List<StudySpotLayout>();
        [Tooltip("서재 문 (클릭하면 조사를 마치고 나간다). 열쇠구멍 단서보다 아래에 깔린다")]
        [SerializeField] StudySpotLayout door = new StudySpotLayout(null, 6f, 52f, 11f, 80f);

        readonly List<StudySpot> _spots = new List<StudySpot>();
        readonly InspectionSession _session = new InspectionSession();
        Canvas _canvas;
        RectTransform _stage;
        Text _count;
        GameObject _hud;
        StudySpot _doorSpot;

        CodeScreen _observation;
        Text _obTitle;
        Text _obBody;
        Text _obStatus;
        Image _obImage;
        GameObject _obTemporary;
        Button _obDeep;
        InspectableData _observed;

        CodeScreen _exitConfirm;
        PrecisionInspectionView _inspection;
        string _nearAmbience;
        FlowBinding _binding;
        ClueInventory _clues;
        bool _investigating;

        static GameFlow Flow => GameSession.Flow;

        // 이 장소의 조사 대상 (사건 수첩의 '미확인 단서' 칸 수)
        public IEnumerable<InspectableData> Inspectables
        {
            get
            {
                // 카드를 주지 않는 관찰 전용 대상(벽난로)은 단서 칸에 넣지 않는다
                foreach (var s in spots)
                    if (s != null && s.inspectable != null && !s.inspectable.IsObservationOnly) yield return s.inspectable;
            }
        }

        // 조사할 수 있는 순간: 조사 단계 · 시간 남음 · 대화 없음 · 위에 열린 화면 없음
        public static bool CanInteract
        {
            get
            {
                var flow = Flow;
                return flow != null && flow.CanInvestigate && flow.Dialogue == null && flow.Screens.IsEmpty;
            }
        }

        // 사건 수첩(미해결 질문)에서 정밀 감식으로 바로 갈 수 있는 때: 조사 단계 · 시간 남음 · 대화 없음
        public static bool CanInspectFromJournal
        {
            get
            {
                var flow = Flow;
                return flow != null && flow.CanInvestigate && flow.Dialogue == null;
            }
        }

        // 사건 수첩에서: 수첩을 닫은 뒤 그 대상의 정밀 감식 화면을 연다
        public void OpenInspection(InspectableData target)
        {
            if (target == null || !CanInteract) return;
            _inspection.Open(target);
        }

        void Awake()
        {
            Build();
            _binding = new FlowBinding(Attach, Detach);
        }

        void OnEnable()
        {
            _binding.Enable();
            if (_binding.Flow == null) RefreshVisibility();   // 게임 없이 씬만 Play: 조사 화면을 숨긴다
        }

        void OnDisable()
        {
            _binding.Disable();
            BindClues(null);
        }

        void Attach(GameFlow flow)
        {
            flow.PhaseChanged += OnPhaseChanged;
            flow.TimedOut += RefreshVisibility;
            OnPhaseChanged(flow.CurrentPhase);
        }

        void Detach(GameFlow flow)
        {
            flow.PhaseChanged -= OnPhaseChanged;
            flow.TimedOut -= RefreshVisibility;
            BindClues(null);
            RefreshVisibility();
        }

        // 새 게임이면 GameState(카드 목록)가 새로 생기므로 단계가 바뀔 때마다 다시 붙는다
        void OnPhaseChanged(PhaseData phase)
        {
            var flow = _binding.Flow;
            BindClues(flow != null && flow.State != null ? flow.State.Clues : null);
            RefreshVisibility();
        }

        void BindClues(ClueInventory clues)
        {
            if (clues == _clues) return;
            if (_clues != null)
            {
                _clues.Added -= OnClueChanged;
                _clues.Upgraded -= OnClueUpgraded;
                _clues.Removed -= OnClueChanged;
            }
            _clues = clues;
            if (_clues != null)
            {
                _clues.Added += OnClueChanged;
                _clues.Upgraded += OnClueUpgraded;
                _clues.Removed += OnClueChanged;
            }
        }

        void OnClueChanged(string clueId) { if (_investigating) RefreshCount(); }

        void OnClueUpgraded(string from, string to) { if (_investigating) RefreshCount(); }

        // 조사 단계에서만 HUD·조사 원·서재 문이 보인다. 시간 초과 뒤에는 조사 원·문을 숨긴다
        void RefreshVisibility()
        {
            var flow = _binding.Flow;
            _investigating = flow != null && flow.CurrentPhase != null && flow.CurrentPhase.Kind == PhaseKind.Investigation;
            bool open = _investigating && !flow.IsTimedOut;
            if (_hud.activeSelf != _investigating) _hud.SetActive(_investigating);
            foreach (var spot in _spots) spot.gameObject.SetActive(open);
            _doorSpot.gameObject.SetActive(open);
            if (_investigating) RefreshCount();
        }

        // 매 프레임 보는 것: 근접 환경음(열린 화면), 7분 시작 순간, Space 누르는 동안 고리 표시
        void Update()
        {
            UpdateNearAmbience(_investigating);
            if (!_investigating) return;

            // 마우스로 서재를 조작할 수 있게 되는 순간 7분이 흐르기 시작한다 (확정 10-06)
            var timer = Flow.Timer;
            if (timer != null && !timer.IsStarted && CanInteract) timer.Start();

            bool hint = CanInteract && Input.GetKey(KeyCode.Space);
            foreach (var spot in _spots) spot.SetHint(hint);
        }

        // 관찰 카드·정밀 감식 화면이 열린 동안 그 대상의 근접 환경음 (벽난로 앞 = amb_fireplace)
        void UpdateNearAmbience(bool investigating)
        {
            string id = null;
            if (investigating)
            {
                var target = _inspection != null && _inspection.IsOpen ? _inspection.Target
                    : _observation != null && _observation.IsOpen ? _observed : null;
                if (target != null && !string.IsNullOrEmpty(target.NearAmbienceId)) id = target.NearAmbienceId;
            }
            if (id == _nearAmbience) return;
            _nearAmbience = id;
            AudioManager.SetAmbienceLayer(id);
        }

        void Build()
        {
            _canvas = UIKit.Canvas("StudyExploreCanvas", transform, -10);
            var root = (RectTransform)_canvas.transform;

            var backdrop = UIKit.Image("Backdrop", root, (Sprite)null, Color.black);
            UIKit.Stretch(backdrop.rectTransform);
            // 그림 비율(1672×941 ≈ 16:9)을 지키며 화면에 맞춘다
            _stage = UIKit.Rect("Stage", root);
            UIKit.Stretch(_stage);
            var fitter = _stage.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var bgSprite = ScarsArt.Sprite(ScarsArt.StudyBackground);
            fitter.aspectRatio = bgSprite != null ? bgSprite.rect.width / bgSprite.rect.height : 16f / 9f;
            var background = UIKit.Image("Background", _stage, bgSprite, Color.white);
            UIKit.Stretch(background.rectTransform);

            _doorSpot = StudySpot.Create(_stage, "Door", rt => Place(rt, door), "서재 나가기");
            _doorSpot.CanInteract = () => CanInteract;
            _doorSpot.Clicked += _ => _exitConfirm.Show();

            foreach (var layout in spots)
            {
                if (layout == null || layout.inspectable == null) continue;
                var spot = StudySpot.CreateCircle(_stage, "Spot_" + layout.inspectable.Id, rt => Place(rt, layout));
                spot.Bind(layout.inspectable);
                spot.CanInteract = () => CanInteract;
                spot.Clicked += OnSpotClicked;
                _spots.Add(spot);
            }

            BuildHud(root);
            var overlay = UIKit.Rect("Overlay", root);
            UIKit.Stretch(overlay);
            PocketWatchView.Create(_hud.transform, overlay);
            BuildObservation(root);
            BuildExitConfirm(root);
            _inspection = PrecisionInspectionView.Create(transform);
        }

        static void Place(RectTransform rt, StudySpotLayout layout)
        {
            UIKit.AnchorPercent(rt, layout.centerX, layout.centerY, layout.width, layout.height);
        }

        void BuildHud(RectTransform root)
        {
            var hud = UIKit.Rect("HUD", root);
            UIKit.Stretch(hud);
            _hud = hud.gameObject;

            var top = UIKit.Image("Header", hud, ScarsArt.HudBar, new Color(0.8f, 0.8f, 0.8f, 0.85f));
            UIKit.Anchor(top, 0f, 0.913f, 1f, 1f);
            var location = UIKit.Text("Location", top.transform, locationTitle, 26, ScarsPalette.Parchment);
            UIKit.Anchor(location, 0.018f, 0.08f, 0.6f, 0.92f);
            _count = UIKit.Text("Count", top.transform, "발견 0 / 0", 21, ScarsPalette.Gold, TextAnchor.MiddleRight);
            UIKit.Anchor(_count, 0.5f, 0.07f, 0.66f, 0.93f);
            var journal = UIKit.Button("JournalButton", top.transform, "수첩 [Tab]", () => Router?.ToggleCaseJournal(), 21);
            UIKit.Anchor(journal, 0.674f, 0.17f, 0.824f, 0.84f);
            UIKit.AddIcon(journal, ScarsArt.IconJournal);
            var menu = UIKit.Button("MenuButton", top.transform, "메뉴 [ESC]", () => Router?.TogglePauseMenu(), 21);
            UIKit.Anchor(menu, 0.834f, 0.17f, 0.984f, 0.84f);
            UIKit.AddIcon(menu, ScarsArt.IconPause);

            var bottom = UIKit.Image("Footer", hud, ScarsArt.HudBar, new Color(0.8f, 0.8f, 0.8f, 0.85f));
            UIKit.Anchor(bottom, 0f, 0f, 1f, 0.06f);
            var keys = UIKit.Text("Keys", bottom.transform,
                "SPACE  잠시 단서 표시      TAB  사건 수첩      C  인물 일지      우클릭  닫기      ESC  메뉴",
                19, ScarsPalette.Parchment);
            UIKit.Anchor(keys, 0.02f, 0.05f, 0.98f, 0.95f);
        }

        // 관찰 카드 (단서 상세): 열려 있는 동안 조사 시간이 멈춘다
        void BuildObservation(RectTransform root)
        {
            var layer = UIKit.Rect("ObservationCard", root);
            UIKit.Stretch(layer);
            var dim = UIKit.Dimmer(layer, 0.45f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => _observation.Hide());

            var card = UIKit.Image("Card", layer, ScarsArt.PanelDark, new Color(1f, 1f, 1f, 0.97f), true);
            UIKit.Anchor(card, 0.25f, 0.2f, 0.75f, 0.8f);
            _obImage = UIKit.Image("Art", card.transform, (Sprite)null, Color.white);
            _obImage.preserveAspect = true;
            UIKit.Anchor(_obImage, 0.06f, 0.42f, 0.94f, 0.82f);
            _obTemporary = UIKit.TemporaryLabel(_obImage);
            _obTitle = UIKit.Text("Title", card.transform, "", 32, ScarsPalette.Gold, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(_obTitle, 0.06f, 0.84f, 0.94f, 0.96f);
            _obBody = UIKit.Text("Body", card.transform, "", 22, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Anchor(_obBody, 0.07f, 0.2f, 0.93f, 0.41f);
            _obStatus = UIKit.Text("Status", card.transform, "", 17, ScarsPalette.Gold, TextAnchor.MiddleCenter);
            UIKit.Anchor(_obStatus, 0.07f, 0.14f, 0.93f, 0.21f);

            _obDeep = UIKit.Button("DeepInspect", card.transform, "자세히 조사", OnDeepInspect, 21);
            UIKit.Anchor(_obDeep, 0.1f, 0.03f, 0.47f, 0.13f);
            var back = UIKit.Button("Back", card.transform, "현장으로 돌아가기", () => _observation.Hide(), 21);
            UiButtonSound.SetClickSound(back, SoundIds.UiWindowClose);
            UIKit.Anchor(back, 0.53f, 0.03f, 0.9f, 0.13f);
            UIKit.AddIcon(back, ScarsArt.IconBack);

            _observation = CodeScreen.Create(layer.gameObject, "clueDetail");
        }

        void BuildExitConfirm(RectTransform root)
        {
            var layer = UIKit.Rect("ExitConfirm", root);
            UIKit.Stretch(layer);
            UIKit.Dimmer(layer, 0.55f);
            var card = UIKit.Image("Card", layer, ScarsArt.PanelDark, Color.white, true);
            UIKit.Anchor(card, 0.33f, 0.36f, 0.67f, 0.64f);
            var text = UIKit.Text("Question", card.transform,
                "조사를 마치고 서재를 나가시겠습니까?\n<size=18>나가면 다시 들어와 단서를 모을 수 없습니다.</size>",
                25, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Anchor(text, 0.06f, 0.38f, 0.94f, 0.92f);
            var yes = UIKit.Button("Leave", card.transform, "나가기", LeaveStudy, 21, true);
            UIKit.Anchor(yes, 0.08f, 0.08f, 0.46f, 0.3f);
            var no = UIKit.Button("Stay", card.transform, "계속 조사", () => _exitConfirm.Hide(), 21);
            UiButtonSound.SetClickSound(no, SoundIds.UiCancel);
            UIKit.Anchor(no, 0.54f, 0.08f, 0.92f, 0.3f);
            _exitConfirm = CodeScreen.Create(layer.gameObject, null);
        }

        void OnSpotClicked(StudySpot spot)
        {
            var flow = Flow;
            if (flow == null || spot.Inspectable == null) return;
            _session.Begin(spot.Inspectable, flow.State);
            bool first = _session.Collect();
            // 새 단서 발견 (이미 본 대상은 관찰 카드 열림 소리만)
            AudioManager.Play(first ? SoundIds.StingClueFound : SoundIds.UiWindowOpen);
            ShowObservation(spot.Inspectable, first);
        }

        void ShowObservation(InspectableData inspectable, bool first)
        {
            var flow = Flow;
            _observed = inspectable;
            _session.Begin(inspectable, flow.State);
            var card = CurrentCard(inspectable, flow.State);
            // 기본 카드가 없는 대상(책상 서랍 등)은 심층 검식 전까지 대상의 이름·관찰 글을 보여 준다
            bool hasTitle = !string.IsNullOrEmpty(inspectable.Title);
            _obTitle.text = card != null ? card.Title : hasTitle ? inspectable.Title : inspectable.Id;
            _obBody.text = card != null ? card.Description : inspectable.Observation ?? "";
            // 카드 그림이 없으면 대상의 그림 (예: 책상 서랍 → 편지 임시 그림)
            bool cardArt = card != null && card.Image != null;
            _obImage.sprite = cardArt ? card.Image : inspectable.Image;
            _obImage.enabled = _obImage.sprite != null;
            _obTemporary.SetActive(_obImage.enabled && (cardArt ? card.ImageIsTemporary : inspectable.ImageIsTemporary));
            _obStatus.text = first ? "새로운 현장 관찰을 수첩에 기록했다."
                : _session.IsUpgraded ? "감식을 마친 대상이다."
                : _session.IsBaseCardKept ? "판단을 마친 대상이다."
                : card == null ? "" : "이미 관찰한 대상이다.";
            bool deep = _session.CanDeepInspect();
            _obDeep.gameObject.SetActive(deep);
            _observation.Show();
        }

        void OnDeepInspect()
        {
            var target = _observed;
            _observation.Hide();
            if (target != null) _inspection.Open(target);
        }

        void LeaveStudy()
        {
            _exitConfirm.Hide();
            GameSession.Flow?.CompletePhase();
        }

        // 지금 가진 카드: 업그레이드 카드가 있으면 그것, 아니면 기본 카드
        static ClueCardData CurrentCard(InspectableData inspectable, GameState state)
        {
            var db = Flow?.Database;
            if (db == null) return null;
            var upgraded = inspectable.HeldUpgradeClueId(state.Clues);
            if (upgraded != null) return db.Find<ClueCardData>(upgraded);
            return db.Find<ClueCardData>(inspectable.GrantClueId);
        }

        void RefreshCount()
        {
            var state = Flow.State;
            int found = 0, total = 0;
            foreach (var spot in _spots)
            {
                var i = spot.Inspectable;
                if (i.IsObservationOnly) continue;
                total++;
                if (state.Clues.Has(i.GrantClueId) || i.HeldUpgradeClueId(state.Clues) != null) found++;
            }
            _count.text = $"발견 {found} / {total}";
        }

        static InputRouter _router;
        static InputRouter Router => _router != null ? _router : _router = FindObjectOfType<InputRouter>();
    }
}
