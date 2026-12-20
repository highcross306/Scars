using Scars.Audio;
using Scars.Controls;
using Scars.Core;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scars.UI
{
    // ESC 메뉴. 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 씬에 놓인 자리 표시 패널을 처음 열 때 차지해 화면을 코드로 만든다. 다른 화면(수첩 30, 가설 20)보다 위(40)
    public class PauseMenuView : MonoBehaviour, IScreen
    {
        const int SortingOrder = 40;
        const string TitleScene = "Title";

        public bool CanClose => true;

        public string PauseReason => "pauseMenu";

        bool _built;
        GameObject _menu;
        GameObject _confirm;
        Text _confirmText;
        System.Action _confirmAction;
        Text _soundLabel;

        static GameFlow Flow => GameManager.Instance != null ? GameManager.Instance.Flow : null;

        public void Open()
        {
            gameObject.SetActive(true);
            if (!_built) Build();
            ShowMenu();
        }

        public void Close() { gameObject.SetActive(false); }

        void Build()
        {
            _built = true;
            var root = UIKit.ClaimPlaceholder(gameObject, SortingOrder);
            UIKit.Dimmer(root, 0.7f);

            var card = UIKit.Image("Menu", root, ScarsArt.PanelDark, Color.white, true);
            UIKit.Anchor(card, 0.36f, 0.12f, 0.64f, 0.88f);
            _menu = card.gameObject;
            var title = UIKit.Text("Title", card.transform, "殘痕  ·  일시 정지", 34, ScarsPalette.Gold, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(title, 0.05f, 0.83f, 0.95f, 0.95f);
            var sub = UIKit.Text("Sub", card.transform, "조사 시간은 멈춰 있다", 18, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Anchor(sub, 0.05f, 0.76f, 0.95f, 0.83f);

            var list = UIKit.Rect("Buttons", card.transform);
            UIKit.Anchor(list, 0.14f, 0.06f, 0.86f, 0.73f);
            UIKit.VerticalList(list, 14f).childAlignment = TextAnchor.UpperCenter;
            Entry(list, "계속하기  [ESC]", CloseSelf);
            Entry(list, "사건 수첩  [Tab]", () => { CloseSelf(); Router?.ToggleCaseJournal(); });
            Entry(list, "인물 일지  [C]", () => { CloseSelf(); Router?.ToggleCharacterJournal(); });
            var sound = Entry(list, "", ToggleSound);
            UIKit.AddIcon(sound, ScarsArt.IconAudio);
            _soundLabel = UIKit.LabelOf(sound);
            Entry(list, "처음부터 다시", () => Ask("처음부터 다시 시작할까?\n지금까지의 조사는 사라진다.", Restart));
            Entry(list, "타이틀로", () => Ask("타이틀 화면으로 돌아갈까?\n지금까지의 조사는 사라진다.", ToTitle));
            Entry(list, "게임 종료", () => Ask("게임을 끝낼까?", GameExit.Quit), true);

            var confirm = UIKit.Image("Confirm", root, ScarsArt.PanelDark, Color.white, true);
            UIKit.Anchor(confirm, 0.34f, 0.36f, 0.66f, 0.64f);
            _confirm = confirm.gameObject;
            _confirmText = UIKit.Text("Question", confirm.transform, "", 24, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Anchor(_confirmText, 0.06f, 0.4f, 0.94f, 0.9f);
            var yes = UIKit.Button("Yes", confirm.transform, "예", () => { var a = _confirmAction; _confirmAction = null; a?.Invoke(); }, 22, true);
            UIKit.Anchor(yes, 0.1f, 0.1f, 0.46f, 0.32f);
            var no = UIKit.Button("No", confirm.transform, "아니오", ShowMenu, 22);
            UIKit.Anchor(no, 0.54f, 0.1f, 0.9f, 0.32f);
        }

        static Button Entry(RectTransform list, string label, System.Action onClick, bool danger = false)
        {
            var button = UIKit.Button("Entry", list, label, onClick, 22, danger);
            UIKit.Height(button, 58f);
            return button;
        }

        void ToggleSound()
        {
            AudioManager.Muted = !AudioManager.Muted;
            RefreshSound();
        }

        void RefreshSound()
        {
            if (_soundLabel != null) _soundLabel.text = AudioManager.Muted ? "소리 켜기" : "소리 끄기";
        }

        void ShowMenu()
        {
            _confirmAction = null;
            RefreshSound();
            _menu.SetActive(true);
            _confirm.SetActive(false);
        }

        void Ask(string question, System.Action action)
        {
            _confirmAction = action;
            _confirmText.text = question;
            _menu.SetActive(false);
            _confirm.SetActive(true);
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
            if (GameManager.Instance != null) GameManager.Instance.NewGame();
        }

        void ToTitle()
        {
            var flow = Flow;
            if (flow != null) flow.Screens.Clear();
            SceneManager.LoadScene(TitleScene);
        }

        static InputRouter _router;
        static InputRouter Router => _router != null ? _router : _router = FindObjectOfType<InputRouter>();
    }
}
