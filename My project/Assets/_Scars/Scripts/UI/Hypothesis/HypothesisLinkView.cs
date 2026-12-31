using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 두 슬롯 사이의 연결선. 정합 = 왼쪽부터 그어지는 황금 실선, 모순 = 끊어진 붉은 점선 + 깜빡이는 [?]
    public class HypothesisLinkView : MonoBehaviour
    {
        public enum Link { None, Consistent, Broken }

        const float Thickness = 5f;
        const float DrawSeconds = 0.35f;
        const int DashCount = 5;

        RectTransform _solid;
        GameObject _dashes;
        TMP_Text _question;
        float _shownAt;

        public Link State { get; private set; }

        // order: 왼쪽에서 몇 번째 선인지 (황금 실선은 앞 선이 다 그어진 뒤 이어진다)
        int _order;

        public static HypothesisLinkView Create(string name, Transform parent, int order)
        {
            var view = UIKit.Rect(name, parent).gameObject.AddComponent<HypothesisLinkView>();
            view._order = order;
            view.Build();
            return view;
        }

        void Build()
        {
            _solid = UIKit.Image("Solid", transform, (Sprite)null, ScarsPalette.Gold).rectTransform;
            Middle(_solid, 0f, 1f);

            _dashes = UIKit.Rect("Dashes", transform).gameObject;
            UIKit.Stretch((RectTransform)_dashes.transform);
            for (int i = 0; i < DashCount; i++)
            {
                var dash = UIKit.Image("Dash", _dashes.transform, (Sprite)null, ScarsPalette.Danger);
                Middle(dash.rectTransform, (i + 0.2f) / DashCount, (i + 0.8f) / DashCount);
            }
            _question = UIKit.Text("Question", _dashes.transform, "[?]", 30, ScarsPalette.Danger, TextAnchor.MiddleCenter, true);
            var rt = _question.rectTransform;
            Middle(rt, 0f, 1f);
            rt.sizeDelta = new Vector2(0f, 44f);
            rt.anchoredPosition = new Vector2(0f, 30f);

            Apply(Link.None);
        }

        // 부모 가운데 높이에 xMin~xMax(0~1)로 놓는 가로줄
        static void Middle(RectTransform rt, float xMin, float xMax)
        {
            rt.anchorMin = new Vector2(xMin, 0.5f);
            rt.anchorMax = new Vector2(xMax, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(0f, Thickness);
            rt.anchoredPosition = Vector2.zero;
        }

        public void Show(Link state)
        {
            if (state != State) Apply(state);
        }

        void Apply(Link state)
        {
            State = state;
            _shownAt = Time.unscaledTime;
            _solid.gameObject.SetActive(state == Link.Consistent);
            _solid.localScale = new Vector3(0f, 1f, 1f);
            _dashes.SetActive(state == Link.Broken);
            enabled = state != Link.None;
        }

        void Update()
        {
            float t = Time.unscaledTime - _shownAt;
            if (State == Link.Consistent)
                _solid.localScale = new Vector3(Mathf.Clamp01(t / DrawSeconds - _order), 1f, 1f);
            else
                _question.alpha = 0.6f + 0.4f * Mathf.Cos(t * 5f);
        }
    }
}
