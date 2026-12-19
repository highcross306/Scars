using System;
using System.Collections.Generic;
using Scars.Data;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI.Study
{
    // 판별 질문 팝업 (InspectableData.judgment = 칸 1개짜리 QuizData). 판별은 한 번
    // 팝업이 뜨는 순간 조사 시간이 멈추고(PauseReason judgment), 선택지를 누르면 닫히며 다시 흐른다
    // 우클릭으로 닫을 수 없다 (답을 골라야 카드가 확정된다)
    public class JudgmentView : MonoBehaviour
    {
        CodeScreen _screen;
        Text _question;
        RectTransform _options;
        Action<string> _answered;
        bool _canClose;

        public static JudgmentView Create(Transform parent)
        {
            var canvas = UIKit.Canvas("JudgmentCanvas", parent, 20);
            var view = canvas.gameObject.AddComponent<JudgmentView>();
            view.Build((RectTransform)canvas.transform);
            return view;
        }

        void Build(RectTransform root)
        {
            var layer = UIKit.Rect("Judgment", root);
            UIKit.Stretch(layer);
            UIKit.Dimmer(layer, 0.6f);
            var card = UIKit.Image("Card", layer, ScarsArt.PanelPaper, Color.white, true);
            UIKit.Anchor(card, 0.28f, 0.22f, 0.72f, 0.78f);
            var head = UIKit.Text("Head", card.transform, "판별", 24, ScarsPalette.Burgundy, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(head, 0.08f, 0.86f, 0.92f, 0.95f);
            _question = UIKit.Text("Question", card.transform, "", 24, ScarsPalette.Ink, TextAnchor.MiddleCenter);
            UIKit.Anchor(_question, 0.08f, 0.6f, 0.92f, 0.85f);
            var note = UIKit.Text("Note", card.transform, "한 번 고르면 바꿀 수 없다.", 17, ScarsPalette.InkFaint, TextAnchor.MiddleCenter);
            UIKit.Anchor(note, 0.08f, 0.53f, 0.92f, 0.6f);
            _options = UIKit.Rect("Options", card.transform);
            UIKit.Anchor(_options, 0.1f, 0.06f, 0.9f, 0.52f);
            UIKit.VerticalList(_options, 10f);
            _screen = CodeScreen.Create(layer.gameObject, "judgment");
            _screen.CanCloseCheck = () => _canClose;
        }

        public void Ask(QuizData quiz, Action<string> answered)
        {
            if (quiz == null) return;
            _answered = answered;
            _canClose = false;
            _question.text = quiz.question;
            UIKit.DestroyChildren(_options);
            IReadOnlyList<string> options = quiz.Options;
            foreach (var option in options)
            {
                string value = option;
                var button = UIKit.Button("Option", _options, value, () => Choose(value), 21);
                UIKit.Height(button, 64f);
            }
            _screen.Show();
        }

        void Choose(string value)
        {
            _canClose = true;
            _screen.Hide();
            var callback = _answered;
            _answered = null;
            callback?.Invoke(value);
        }
    }
}
