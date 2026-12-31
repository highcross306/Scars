using Scars.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scars.Core
{
    // 게임 진행: 단계(PhaseData)를 차례로 넘긴다. 추리에 실패해도 게임오버 없이 다음 단계로 간다
    // 진행 로직은 GameFlow에 있고, 여기서는 씬 전환과 매 프레임 Tick만 한다. 씬이 바뀌어도 유지된다
    // 다른 코드는 이 클래스를 직접 찾지 않는다 (GameSession)
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameDatabase database;
        [SerializeField] string firstPhaseId;

        // 진행 상태와 규칙. 다른 코드는 GameSession.Flow로 받는다
        internal GameFlow Flow { get; private set; }

        void Awake()
        {
            // 씬 전환을 먼저 붙여 둔다 (등록하는 순간 화면들이 붙는다)
            var flow = new GameFlow(database);
            flow.PhaseChanged += LoadSceneOf;
            if (!GameSession.Register(this, flow))
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
            Flow = flow;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameSession.Unregister(this);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Flow.Screens.RemoveDestroyed(); }

        void Update()
        {
            Flow?.Tick(Time.deltaTime);
        }

        internal void NewGame() { Flow.NewGame(firstPhaseId); }

        // 단계의 씬이 지금 씬과 다를 때만 불러온다 (서재 조사 → 가설 조립처럼 같은 씬이면 그대로)
        static void LoadSceneOf(PhaseData phase)
        {
            if (string.IsNullOrEmpty(phase.SceneName)) return;
            if (SceneManager.GetActiveScene().name == phase.SceneName) return;
            ScreenFader.LoadScene(phase.SceneName);   // 검게 어두워졌다가 밝아지는 전환
        }
    }
}
