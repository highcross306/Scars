using System.Collections.Generic;
using System;
using Scars.Audio;
using Scars.Clues;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Study
{
    // 서재 탐색 화면 (UI01 디자인): 승인된 서재 배경 한 장 + 투명 조사 영역 6개 + 상단 HUD + 하단 키 안내 + 회중시계
    // 탐색 중에는 그림을 넓게 보여 주고, 마우스가 가까이 갔을 때와 Space(누르는 동안)만 조사 대상의 고리를 표시한다 (고리 원 안을 누르면 조사)
    // 클릭 → 획득 단계(InspectionSession.Collect) → 관찰 카드. 심층 검식은 관찰 카드의 [자세히 조사]로 정밀 감식 화면을 연다
    // 화면은 프리팹 Prefabs/UI/StudyExplore에서 꾸민다 (Canvas 정렬 -10: 다른 Canvas보다 아래)
    // 조사 원과 문은 아래 배치 표(spots·door)대로 Awake에서 무대 위에 놓는다
    public class StudyExploreView : MonoBehaviour
    {
        [SerializeField] string locationTitle = "SCENE 02  |  에드워드 경의 서재";
        [Tooltip("조사 대상 배치. 좌표는 승인 배경 BG_Study_Approved_Current 기준 % (UI01 ClueAnchors.csv)")]
        [SerializeField] List<StudySpotLayout> spots = new List<StudySpotLayout>();
        [Tooltip("서재 문 (클릭하면 조사를 마치고 나간다). 열쇠구멍 단서보다 아래에 깔린다")]
        [SerializeField] StudySpotLayout door = new StudySpotLayout(null, 6f, 52f, 11f, 80f);

        [Header("화면 (프리팹 안)")]
        [Tooltip("배경 그림 비율을 지키는 무대. 조사 원·문이 여기에 놓인다")]
        [SerializeField] RectTransform stage;
        [SerializeField] GameObject hud;
        [SerializeField] TMP_Text location;
        [SerializeField] TMP_Text count;
        [SerializeField] Button journalButton;
        [SerializeField] Button menuButton;
        [Header("관찰 카드")]
        [SerializeField] CodeScreen observation;
        [SerializeField] Button observationDimmer;
        [SerializeField] TMP_Text obTitle;
        [SerializeField] TMP_Text obBody;
        [SerializeField] TMP_Text obStatus;
        [SerializeField] Image obImage;
        [SerializeField] GameObject obTemporary;
        [SerializeField] Button obDeep;
        [SerializeField] Button obBack;
        [Header("서재 나가기 확인")]
        [SerializeField] CodeScreen exitConfirm;
        [SerializeField] Button leaveButton;
        [SerializeField] Button stayButton;
        [Header("정밀 감식 (중첩 프리팹)")]
        [SerializeField] PrecisionInspectionView inspection;

        readonly List<StudySpot> _spots = new List<StudySpot>();
        readonly InspectionSession _session = new InspectionSession();
        StudySpot _doorSpot;
        StudySpot _upperDoorSpot;
        [SerializeField] StudySpotLayout upperDoor = new StudySpotLayout(null, 7.5f, 36.5f, 12f, 9f);
        float _hintElapsed;
        float _hintRemaining;
        int _lastMissing = -1;
        InspectableData _observed;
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
                    if (s != null && s.Inspectable != null && !s.Inspectable.IsObservationOnly) yield return s.Inspectable;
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

        // 사건 수첩(미해결 질문)에서 정밀 감식으로 바로 갈 수 있는 때: 조사 단계 · 시간 남음 · 대화 없음 · 판별 중 아님
        public static bool CanInspectFromJournal
        {
            get
            {
                var flow = Flow;
                return flow != null && flow.CanInvestigate && flow.Dialogue == null && flow.Screens.CanCloseAll;
            }
        }

        // 사건 수첩에서: 수첩을 닫은 뒤 그 대상의 정밀 감식 화면을 연다. 수첩 아래에 열려 있던 관찰 카드 등은 닫는다
        public void OpenInspection(InspectableData target)
        {
            if (target == null || !CanInspectFromJournal) return;
            // 그 대상을 이미 감식하던 중이면 하던 화면으로 돌아간다 (진행이 처음으로 돌아가지 않도록)
            if (inspection.Target == target) return;
            Flow.Screens.Clear();
            inspection.Open(target);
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
            flow.TimedOut += OnTimedOut;
            OnPhaseChanged(flow.CurrentPhase);
        }

        void Detach(GameFlow flow)
        {
            flow.PhaseChanged -= OnPhaseChanged;
            flow.TimedOut -= OnTimedOut;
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

        // 나가기 확인 창은 시간이 흐르는 화면이라 열린 채 시간이 다 될 수 있다: 닫아야 시간 초과 대사를 Space로 넘길 수 있다
        void OnTimedOut()
        {
            exitConfirm.Hide();
            inspection.CloseForTimeout();
            RefreshVisibility();
        }

        void OnClueChanged(string clueId) { if (_investigating) RefreshCount(); }

        void OnClueUpgraded(string from, string to) { if (_investigating) RefreshCount(); }

        // 조사 단계에서만 HUD·조사 원·서재 문이 보인다. 시간 초과 뒤에는 조사 원·문을 숨긴다
        void RefreshVisibility()
        {
            var flow = _binding.Flow;
            _investigating = flow != null && flow.CurrentPhase != null && flow.CurrentPhase.Kind == PhaseKind.Investigation;
            bool open = _investigating && !flow.IsTimedOut;
            if (hud.activeSelf != _investigating) hud.SetActive(_investigating);
            foreach (var spot in _spots) spot.gameObject.SetActive(open);
            _doorSpot.gameObject.SetActive(open);
            if (_upperDoorSpot != null) _upperDoorSpot.gameObject.SetActive(open);
            if (_investigating) RefreshCount();
        }

        // 매 프레임 보는 것: 근접 환경음(열린 화면), 7분 시작 순간, Space 누르는 동안 고리 표시
        void Update()
        {
            UpdateNearAmbience(_investigating);
            if (!_investigating) return;

            // 마우스로 서재를 조작할 수 있게 되는 순간 7분이 흐르기 시작한다 (확정 10-06)
            var timer = Flow.Timer;
            if (timer != null && !timer.IsStarted && CanInteract) { timer.Start(); _hintRemaining = 3f; }

            bool can = CanInteract;
            if (can && timer != null && timer.IsRunning)
            {
                _hintElapsed += Time.unscaledDeltaTime;
                _hintRemaining = Mathf.Max(0f, _hintRemaining - Time.unscaledDeltaTime);
                if (_hintElapsed >= 30f) { _hintElapsed = 0f; _hintRemaining = 3f; }
            }
            bool space = can && Input.GetKey(KeyCode.Space);
            foreach (var spot in _spots)
            {
                var i = spot.Inspectable;
                bool missing = i != null && !i.IsObservationOnly && !Flow.State.Clues.Has(i.GrantClueId) && i.HeldUpgradeClueId(Flow.State.Clues) == null;
                spot.SetHint(space || (can && _hintRemaining > 0f && missing));
            }
        }

        // 관찰 카드·정밀 감식 화면이 열린 동안 그 대상의 근접 환경음 (벽난로 앞 = amb_fireplace)
        void UpdateNearAmbience(bool investigating)
        {
            string id = null;
            if (investigating)
            {
                var target = inspection != null && inspection.IsOpen ? inspection.Target
                    : observation != null && observation.IsOpen ? _observed : null;
                if (target != null && !string.IsNullOrEmpty(target.NearAmbienceId)) id = target.NearAmbienceId;
            }
            if (id == _nearAmbience) return;
            _nearAmbience = id;
            AudioManager.SetAmbienceLayer(id);
        }

        void Build()
        {
            location.text = locationTitle;
            journalButton.onClick.AddListener(() => Router?.ToggleCaseJournal());
            menuButton.onClick.AddListener(() => Router?.TogglePauseMenu());
            observationDimmer.onClick.AddListener(() => observation.Hide());
            obDeep.onClick.AddListener(OnDeepInspect);
            obBack.onClick.AddListener(() => observation.Hide());
            leaveButton.onClick.AddListener(LeaveStudy);
            stayButton.onClick.AddListener(() => exitConfirm.Hide());

            _doorSpot = StudySpot.Create(stage, "Door", rt => Place(rt, door), "서재 나가기");
            _doorSpot.SetInteractCondition(() => CanInteract);
            _doorSpot.Clicked += _ => exitConfirm.Show();
            _upperDoorSpot = StudySpot.Create(stage, "UpperDoor", rt => Place(rt, upperDoor), null);
            _upperDoorSpot.SetInteractCondition(() => CanInteract);
            _upperDoorSpot.Clicked += _ => exitConfirm.Show();

            foreach (var layout in spots)
            {
                if (layout == null || layout.Inspectable == null) continue;
                var spot = StudySpot.CreateCircle(stage, "Spot_" + layout.Inspectable.Id, rt => Place(rt, layout));
                spot.Bind(layout.Inspectable);
                spot.SetInteractCondition(() => CanInteract);
                spot.Clicked += OnSpotClicked;
                _spots.Add(spot);
            }
        }

        static void Place(RectTransform rt, StudySpotLayout layout)
        {
            UIKit.AnchorPercent(rt, layout.CenterX, layout.CenterY, layout.Width, layout.Height);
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
            obTitle.text = card != null ? card.Title : hasTitle ? inspectable.Title : inspectable.Id;
            obBody.text = card != null ? card.Description : inspectable.Observation ?? "";
            // 카드 그림이 없으면 대상의 그림 (예: 책상 서랍 → 닫힌 서랍)
            bool cardArt = card != null && card.Image != null;
            obImage.sprite = cardArt ? card.Image : inspectable.Image;
            obImage.enabled = obImage.sprite != null;
            obTemporary.SetActive(obImage.enabled && (cardArt ? card.ImageIsTemporary : inspectable.ImageIsTemporary));
            obStatus.text = first ? "새로운 현장 관찰을 수첩에 기록했다."
                : _session.IsUpgraded ? "감식을 마친 대상이다."
                : _session.IsBaseCardKept ? "판단을 마친 대상이다."
                : card == null ? (inspectable.Id == "inspect-letter" ? "자세히 조사하여 서랍 속 단서를 찾는다." : "") : "이미 관찰한 대상이다.";
            bool deep = _session.CanDeepInspect();
            obDeep.gameObject.SetActive(deep);
            observation.Show();
        }

        void OnDeepInspect()
        {
            var target = _observed;
            observation.Hide();
            if (target != null) inspection.Open(target);
        }

        void LeaveStudy()
        {
            exitConfirm.Hide();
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
            var flow = _binding.Flow;
            if (flow == null || flow.State == null) return;
            var state = flow.State;
            int found = 0, total = 0;
            foreach (var spot in _spots)
            {
                var i = spot.Inspectable;
                if (i.IsObservationOnly) continue;
                total++;
                if (state.Clues.Has(i.GrantClueId) || i.HeldUpgradeClueId(state.Clues) != null) found++;
            }
            int missing = total - found;
            if (_lastMissing != missing) { _lastMissing = missing; _hintElapsed = 0f; _hintRemaining = 0f; }
            count.text = $"발견 {found} / {total}";
        }

        static InputRouter _router;
        static InputRouter Router => _router != null ? _router : _router = FindObjectOfType<InputRouter>();
    }
}
