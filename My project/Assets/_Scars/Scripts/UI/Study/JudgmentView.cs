using System.Collections.Generic;
using System;
using Scars.Data;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Study
{
    // 판별 질문 팝업 (InspectableData.judgment = 칸 1개짜리 QuizData). 판별은 한 번
    // 팝업이 뜨는 순간 조사 시간이 멈추고(PauseReason judgment), 선택지를 누르면 닫히며 다시 흐른다
    // 우클릭으로 닫을 수 없다 (답을 골라야 카드가 확정된다)
    public class JudgmentView : MonoBehaviour
    {
        // 화면은 프리팹(Prefabs/UI/PrecisionInspection 안 JudgmentCanvas)에서 꾸민다
        [SerializeField] CodeScreen screen;
        [SerializeField] TMP_Text question;
        [SerializeField] RectTransform options;
        [Tooltip("선택지 버튼 견본 (Templates 아래 꺼진 칸)")]
        [SerializeField] Button optionTemplate;
        Action<string> _answered;
        bool _canClose;
        public bool IsTop => screen != null && screen.IsOpen && (Scars.Core.GameSession.Screens == null || ReferenceEquals(Scars.Core.GameSession.Screens.Top, screen));

        void Awake()
        {
            screen.SetCloseCondition(() => _canClose);
        }

        public void Ask(QuizData quiz, Action<string> answered)
        {
            if (quiz == null) return;
            _answered = answered;
            _canClose = false;
            question.text = quiz.Question;
            question.color = ScarsPalette.Ink;
            UIKit.DestroyChildren(options);
            foreach (var option in quiz.Options)
            {
                string value = option;
                // 견본 버튼은 확인음이 없다 (고르면 감식 완료음이 난다)
                var button = Instantiate(optionTemplate, options);
                button.name = "Option";
                var label = UIKit.LabelOf(button);
                label.text = value;
                label.color = ScarsPalette.Parchment;
                label.enableWordWrapping = true;
                label.enableAutoSizing = true;
                label.fontSizeMin = 18f;
                label.fontSizeMax = Mathf.Max(18f, label.fontSize);
                label.margin = new Vector4(34f, 8f, 34f, 8f);
                UIKit.Height(button, 86f);
                button.onClick.AddListener(() => Choose(value));
            }
            screen.Show();
        }

        void Choose(string value)
        {
            if (!IsTop || _answered == null) return;
            _canClose = true;
            screen.Hide();
            var callback = _answered;
            _answered = null;
            callback?.Invoke(value);
        }
    }
}
