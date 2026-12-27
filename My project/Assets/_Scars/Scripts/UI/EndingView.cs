using Scars.Core;
using Scars.Data;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 엔딩 화면. 어느 씬에서 엔딩에 들어가도 보이도록 씬과 함께 사라지지 않는 오브젝트 하나로 둔다 (게임 시작 때 저절로 생긴다)
    // GameFlow.EndingReached → 어둡게 바뀌고 엔딩 제목 → 에필로그를 한 문단씩 (클릭·Space·Enter) → [처음부터 다시] [게임 종료]
    // 제목·에필로그는 EndingData. 데이터가 없으면 엔딩 id만 보인다
    public class EndingView : MonoBehaviour
    {
        const int SortingOrder = 60;
        const float FadeSeconds = 1.2f;

        static EndingView _instance;

        GameFlow _flow;
        FlowBinding _binding;
        Canvas _canvas;
        CanvasGroup _group;
        TMP_Text _heading;
        TMP_Text _title;
        TMP_Text _body;
        TMP_Text _hint;
        GameObject _buttons;
        EndingData _ending;
        int _paragraph;
        float _shownAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("EndingView");
            DontDestroyOnLoad(go);
            go.AddComponent<EndingView>();
        }

        void Awake()
        {
            // 씬에 예전 자리 표시로 놓인 것이 켜지면 하나만 남긴다
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }
            _instance = this;
            _binding = new FlowBinding(Attach, Detach);
            Build();
            Close();
        }

        void OnEnable() { _binding?.Enable(); }

        void OnDisable() { _binding?.Disable(); }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Attach(GameFlow flow)
        {
            _flow = flow;
            _flow.EndingReached += OnEndingReached;
            _flow.PhaseChanged += OnPhaseChanged;
        }

        void Detach(GameFlow flow)
        {
            flow.EndingReached -= OnEndingReached;
            flow.PhaseChanged -= OnPhaseChanged;
            _flow = null;
        }

        // 처음부터 다시 하면 (새 게임의 첫 단계) 엔딩 화면을 닫는다
        void OnPhaseChanged(PhaseData phase)
        {
            if (_flow != null && !_flow.IsEnded && _canvas.enabled) Close();
        }

        // 엔딩이 보이는 동안만: 어두워지는 연출 · Space·Enter로 다음 문단
        void Update()
        {
            if (!_canvas.enabled) return;

            _group.alpha = Mathf.Clamp01((Time.unscaledTime - _shownAt) / FadeSeconds);
            if (_group.alpha >= 1f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) Next();
        }

        void Build()
        {
            _canvas = UIKit.Canvas("EndingCanvas", transform, SortingOrder);
            _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            var root = (RectTransform)_canvas.transform;

            var back = UIKit.Image("Back", root, (Sprite)null, new Color(0.02f, 0.015f, 0.02f, 1f), true);
            UIKit.Stretch(back.rectTransform);
            // 아무 곳이나 클릭 = 다음 문단
            var advance = back.gameObject.AddComponent<Button>();
            advance.transition = Selectable.Transition.None;
            advance.onClick.AddListener(Next);

            _heading = UIKit.Text("Heading", root, "ENDING", 22, ScarsPalette.Gold, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(_heading, 0.2f, 0.8f, 0.8f, 0.86f);
            _title = UIKit.Text("Title", root, "", 52, ScarsPalette.Parchment, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(_title, 0.1f, 0.66f, 0.9f, 0.8f);
            var line = UIKit.Image("Line", root, (Sprite)null, ScarsPalette.Gold);
            UIKit.Anchor(line, 0.4f, 0.645f, 0.6f, 0.647f);
            _body = UIKit.Text("Body", root, "", 26, ScarsPalette.Parchment, TextAnchor.UpperCenter);
            UIKit.Anchor(_body, 0.18f, 0.25f, 0.82f, 0.61f);
            _hint = UIKit.Text("Hint", root, "클릭 · Space  계속", 18, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
            UIKit.Anchor(_hint, 0.3f, 0.1f, 0.7f, 0.15f);

            var buttons = UIKit.Rect("Buttons", root);
            UIKit.Anchor(buttons, 0.34f, 0.1f, 0.66f, 0.18f);
            _buttons = buttons.gameObject;
            var again = UIKit.Button("Again", buttons, "처음부터 다시", Restart, 22);
            UIKit.Anchor(again, 0f, 0f, 0.48f, 1f);
            var quit = UIKit.Button("Quit", buttons, "게임 종료", GameExit.Quit, 22);
            UIKit.Anchor(quit, 0.52f, 0f, 1f, 1f);
        }

        void OnEndingReached(string endingId)
        {
            _ending = _flow != null && _flow.Database != null ? _flow.Database.Find<EndingData>(endingId) : null;
            _title.text = _ending != null && !string.IsNullOrEmpty(_ending.Title) ? _ending.Title : endingId;
            _paragraph = 0;
            _shownAt = Time.unscaledTime;
            _group.alpha = 0f;
            _canvas.enabled = true;
            _canvas.gameObject.SetActive(true);
            ShowParagraph();
        }

        void Next()
        {
            if (_group.alpha < 1f || _buttons.activeSelf) return;
            _paragraph++;
            ShowParagraph();
        }

        // 문단을 하나씩 쌓아 보인다. 다 보이면 버튼
        void ShowParagraph()
        {
            var lines = _ending != null ? _ending.Epilogue : null;
            int count = lines != null ? lines.Count : 0;
            int shown = Mathf.Min(_paragraph + 1, count);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < shown; i++) sb.Append(lines[i]).Append("\n\n");
            _body.text = sb.ToString().TrimEnd();
            bool done = _paragraph + 1 >= count;
            _buttons.SetActive(done);
            _hint.gameObject.SetActive(!done);
        }

        void Close()
        {
            _canvas.enabled = false;
            _canvas.gameObject.SetActive(false);
        }

        void Restart()
        {
            Close();
            if (_flow != null) _flow.Screens.Clear();
            GameSession.NewGame();
        }
    }
}
