using Scars.Controls;
using Scars.Core;
using UnityEngine;

namespace Scars.UI.Kit
{
    // 코드로 만든 팝업 화면 하나 (ScreenStack에 쌓는다: 우클릭 = 닫기, PauseReason으로 조사 시간 멈춤)
    // 자기 GameObject를 켜고 끈다 (프리팹에서는 꺼 둔 화면 뿌리에 붙여 두고 멈춤 이유를 인스펙터에서 정한다)
    public class CodeScreen : MonoBehaviour, IScreen
    {
        [Tooltip("열려 있는 동안 조사 시간을 멈추는 이유 (비우면 시간이 계속 흐른다)")]
        [SerializeField] string pauseReason;

        public event System.Action Opened;
        public event System.Action Closed;
        System.Func<bool> _canClose;

        public static CodeScreen Create(GameObject root, string pauseReason)
        {
            var screen = root.AddComponent<CodeScreen>();
            screen.pauseReason = pauseReason;
            root.SetActive(false);
            return screen;
        }

        public bool IsOpen => gameObject.activeSelf;
        public bool CanClose => _canClose == null || _canClose();

        // 닫아도 되는지 정하는 조건 (예: 판별은 답을 골라야 닫힌다). null이면 언제든 닫힌다
        public void SetCloseCondition(System.Func<bool> canClose) { _canClose = canClose; }
        public string PauseReason => string.IsNullOrEmpty(pauseReason) ? null : pauseReason;

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Opened?.Invoke();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        // ScreenStack을 거쳐 연다 (멈춤 이유가 함께 처리된다). 게임이 없으면(GameSession) 그냥 켠다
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

        static ScreenStack Screens => GameSession.Screens;
    }
}
