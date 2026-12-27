using Scars.Audio;
using Scars.Controls;
using Scars.Core;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // ESC 메뉴. 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 배치는 프리팹 Prefabs/UI/PauseMenuView에서 고친다 (Canvas 정렬 40: 수첩 30, 가설 20보다 위, 씬 3곳이 같은 프리팹)
    public class PauseMenuView : MonoBehaviour, IScreen
    {
        public bool CanClose => true;

        public string PauseReason => "pauseMenu";

        [SerializeField] GameObject menu;
        [SerializeField] Button continueButton;
        [SerializeField] Button caseJournalButton;
        [SerializeField] Button characterJournalButton;
        [SerializeField] Button soundButton;
        [SerializeField] TMP_Text soundLabel;
        [SerializeField] Button restartButton;
        [SerializeField] Button quitButton;
        [Header("확인 창")]
        [SerializeField] GameObject confirm;
        [SerializeField] TMP_Text confirmText;
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;
        System.Action _confirmAction;

        static GameFlow Flow => GameSession.Flow;

        void Awake()
        {
            continueButton.onClick.AddListener(CloseSelf);
            caseJournalButton.onClick.AddListener(() => { CloseSelf(); Router?.ToggleCaseJournal(); });
            characterJournalButton.onClick.AddListener(() => { CloseSelf(); Router?.ToggleCharacterJournal(); });
            soundButton.onClick.AddListener(ToggleSound);
            restartButton.onClick.AddListener(() => Ask("처음부터 다시 시작하겠습니까?\n지금까지의 조사는 사라진다.", Restart));
            quitButton.onClick.AddListener(() => Ask("게임을 종료하겠습니까?", GameExit.Quit));
            yesButton.onClick.AddListener(() => { var a = _confirmAction; _confirmAction = null; a?.Invoke(); });
            noButton.onClick.AddListener(ShowMenu);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            ShowMenu();
        }

        public void Close() { gameObject.SetActive(false); }

        void ToggleSound()
        {
            AudioManager.Muted = !AudioManager.Muted;
            RefreshSound();
        }

        void RefreshSound()
        {
            soundLabel.text = AudioManager.Muted ? "소리 켜기" : "소리 끄기";
        }

        void ShowMenu()
        {
            _confirmAction = null;
            RefreshSound();
            menu.SetActive(true);
            confirm.SetActive(false);
        }

        void Ask(string question, System.Action action)
        {
            _confirmAction = action;
            confirmText.text = question;
            menu.SetActive(false);
            confirm.SetActive(true);
        }

        void CloseSelf()
        {
            var flow = Flow;
            if (flow != null && flow.Screens.Contains(this)) flow.Screens.Close(this);
            else Close();
        }

        void Restart()
        {
            var flow = Flow;
            if (flow != null) flow.Screens.Clear();
            GameSession.NewGame();
        }

        static InputRouter _router;
        static InputRouter Router => _router != null ? _router : _router = FindObjectOfType<InputRouter>();
    }
}
