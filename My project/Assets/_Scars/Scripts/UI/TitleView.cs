using Scars.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Scars.UI
{
    // 시작 화면. [플레이] 버튼(씬에 있음) + 그 아래 [게임 종료] 버튼(플레이 버튼을 복사해 같은 모양으로 만든다)
    public class TitleView : MonoBehaviour
    {
        [SerializeField] string quitLabel = "게임 종료";
        [Tooltip("플레이 버튼에서 아래로 얼마나 떨어뜨릴지")]
        [SerializeField] float quitOffset = 150f;

        void Awake()
        {
            var play = GetComponentInChildren<Button>(true);
            if (play == null) return;
            var quit = Instantiate(play, play.transform.parent);
            quit.name = "QuitButton";
            // 복사본은 플레이 버튼의 OnPlay 연결까지 따라오므로 끈다
            for (int i = 0; i < quit.onClick.GetPersistentEventCount(); i++)
                quit.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            quit.onClick.AddListener(OnQuit);
            var rt = (RectTransform)quit.transform;
            rt.anchoredPosition = ((RectTransform)play.transform).anchoredPosition + new Vector2(0f, -quitOffset);
            var label = quit.GetComponentInChildren<Text>(true);
            if (label != null) label.text = quitLabel;
        }

        // 플레이 버튼에 연결
        public void OnPlay()
        {
            if (GameManager.Instance != null) GameManager.Instance.NewGame();
        }

        public void OnQuit() { GameExit.Quit(); }
    }
}
