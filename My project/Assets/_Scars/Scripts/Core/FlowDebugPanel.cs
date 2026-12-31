using Scars.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scars.Core
{
    // 테스트용 화면: 진짜 UI가 생기기 전까지 GameFlow를 화면에서 직접 돌려 본다 (IMGUI)
    // GameManager와 같은 오브젝트에 두면 씬이 바뀌어도 따라온다
    // 진짜 화면(서재 탐색·수첩·가설·대화·엔딩)이 생겨 평소에는 숨긴다. F1로 켜고 끈다 (단계 건너뛰기 점검용)
    public class FlowDebugPanel : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;
        const float Width = 560f;
        const float Height = 400f;

        Vector2 _scroll;
        bool _visible;

        // 점검용이라 에디터와 개발 빌드(Development Build)에서만 쓴다
        void Awake()
        {
            if (!Debug.isDebugBuild) Destroy(this);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _visible = !_visible;
        }

        void OnGUI()
        {
            if (!_visible) return;
            var flow = GameSession.Flow;
            if (flow == null) return;

            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.box.fontSize = 24;
            GUI.skin.label.wordWrap = true;

            GUILayout.BeginArea(new Rect(20f, 20f, Width, Height), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            var phase = flow.CurrentPhase;
            GUILayout.Label($"씬: {SceneManager.GetActiveScene().name}");
            GUILayout.Label(phase == null ? "단계: 없음" : $"단계: {phase.Id} ({phase.Kind})");
            var clues = flow.State.Clues;
            GUILayout.Label($"보유 단서 {clues.Count}개" + (clues.Count > 0 ? ": " + string.Join(", ", clues.All) : ""));
            GUILayout.Space(10f);

            if (flow.IsEnded)
            {
                GUILayout.Label($"엔딩: {flow.EndingId}");
                if (GUILayout.Button("새 게임")) GameSession.NewGame();
            }
            else if (phase == null)
            {
                GUILayout.Label("시작 화면의 플레이 버튼으로 시작");
            }
            else if (flow.Dialogue != null)
            {
                GUILayout.Label("대화 중 (대화창에서 진행)");
            }
            else
            {
                DrawPhase(flow, phase);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void DrawPhase(GameFlow flow, PhaseData phase)
        {
            switch (phase.Kind)
            {
                case PhaseKind.Investigation:
                    // 타이머 시작·서재 문은 서재 탐색 화면(StudyExploreView)이 맡는다
                    GUILayout.Label(flow.IsTimedOut ? "시간 초과" : "서재 조사 중 (회중시계 · 서재 문은 화면에서)");
                    break;
                case PhaseKind.Hypothesis:
                    GUILayout.Label(flow.IsForcedHypothesis ? "시간 초과: 가설 조립 창에서 제출 (닫기 불가)" : "가설 조립 창에서 제출 (Tab으로 다시 열기)");
                    break;

                default:
                    if (GUILayout.Button("단계 마치기")) flow.CompletePhase();
                    break;
            }
        }
    }
}
