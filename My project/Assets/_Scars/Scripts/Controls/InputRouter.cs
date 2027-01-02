using Scars.Core;
using Scars.Data;
using UnityEngine;

namespace Scars.Controls
{
    // 좌클릭: 조사·선택 / 우클릭: 뒤로(ScreenStack.Back) / Tab: 사건 일지·가설 / C: 인물 일지 / ESC: 메뉴
    // 화면 버튼도 같은 명령을 부른다. 규칙은 InputCommands에 있고, 여기서는 키만 읽는다
    public class InputRouter : MonoBehaviour
    {
        // IScreen을 구현한 View를 넣는다 (Unity는 인터페이스 칸을 직렬화하지 못해 MonoBehaviour로 받는다)
        [SerializeField] MonoBehaviour caseJournal;
        [SerializeField] MonoBehaviour characterJournal;
        [SerializeField] MonoBehaviour pauseMenu;
        [Tooltip("가설 단계에서는 Tab이 이 화면을 연다 (서재 씬만)")]
        [SerializeField] MonoBehaviour hypothesisBoard;

        InputCommands _commands;
        FlowBinding _binding;

        void Awake() { _binding = new FlowBinding(Attach, Detach); }

        void OnEnable() { _binding.Enable(); }

        void OnDisable() { _binding.Disable(); }

        void Attach(GameFlow flow)
        {
            _commands = new InputCommands(flow.Screens)
            {
                CaseJournal = caseJournal as IScreen,
                CharacterJournal = characterJournal as IScreen,
                PauseMenu = pauseMenu as IScreen,
            };
            flow.PhaseChanged += OnPhaseChanged;
            OnPhaseChanged(flow.CurrentPhase);
        }

        void Detach(GameFlow flow)
        {
            flow.PhaseChanged -= OnPhaseChanged;
            _commands = null;
        }

        // 가설 단계에서는 Tab이 사건 수첩 대신 가설 조립 창을 연다
        void OnPhaseChanged(PhaseData phase)
        {
            if (_commands == null) return;
            bool hypothesis = phase != null && phase.Kind == PhaseKind.Hypothesis;
            _commands.CaseJournal = caseJournal as IScreen;
            _commands.Board = hypothesis ? hypothesisBoard as IScreen : null;
        }

        // 키·마우스 입력만 매 프레임 읽는다
        void Update()
        {
            if (_commands == null) return;
            if (Input.GetMouseButtonDown(1) && !RightClick.IsOverTarget()) Back();
            if (Input.GetKeyDown(KeyCode.Tab)) ToggleCaseJournal();
            if (Input.GetKeyDown(KeyCode.C)) ToggleCharacterJournal();
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePauseMenu();
        }

        // 장소가 바뀌는 동안(어두워졌다 밝아질 때까지)에는 받지 않는다: 이때 연 화면은 씬과 함께 사라진다
        // 엔딩 화면이 나온 뒤에도 받지 않는다 (가려진 뒤쪽에 화면이 열리고 소리가 난다)
        InputCommands Commands => ScreenFader.IsFading || _binding.Flow == null || _binding.Flow.IsEnded ? null : _commands;

        public void ToggleCaseJournal() { Commands?.ToggleCaseJournal(); }

        public void ToggleCharacterJournal() { Commands?.ToggleCharacterJournal(); }

        public void TogglePauseMenu() { Commands?.TogglePauseMenu(); }

        public void Back() { Commands?.Back(); }
    }
}
