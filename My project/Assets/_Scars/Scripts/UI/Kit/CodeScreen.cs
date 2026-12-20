using Scars.Controls;
using Scars.Core;
using UnityEngine;

namespace Scars.UI.Kit
{
    // 코드로 만든 팝업 화면 하나 (ScreenStack에 쌓는다: 우클릭 = 닫기, PauseReason으로 조사 시간 멈춤)
    // root만 켜고 끄므로 컴포넌트 자체는 계속 살아 있다
    public class CodeScreen : MonoBehaviour, IScreen
    {
        string _pauseReason;
        GameObject _root;

        public System.Action Opened;
        public System.Action Closed;
        public System.Func<bool> CanCloseCheck;

        public static CodeScreen Create(GameObject root, string pauseReason)
        {
            var screen = root.AddComponent<CodeScreen>();
            screen._root = root;
            screen._pauseReason = pauseReason;
            root.SetActive(false);
            return screen;
        }

        public bool IsOpen => _root != null && _root.activeSelf;
        public bool CanClose => CanCloseCheck == null || CanCloseCheck();
        public string PauseReason => _pauseReason;

        public void Open()
        {
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            Opened?.Invoke();
        }

        public void Close()
        {
            _root.SetActive(false);
            Closed?.Invoke();
        }

        // ScreenStack을 거쳐 연다 (멈춤 이유가 함께 처리된다). GameManager가 없으면 그냥 켠다
        public void Show()
        {
            var screens = Screens;
            if (screens != null) screens.Push(this);
            else Open();
        }

        public void Hide()
        {
            var screens = Screens;
            if (screens != null) screens.Close(this);
            else Close();
        }

        static ScreenStack Screens => GameManager.Instance != null ? GameManager.Instance.Flow.Screens : null;
    }
}
