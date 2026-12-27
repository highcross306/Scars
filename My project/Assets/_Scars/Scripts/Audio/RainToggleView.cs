using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.Audio
{
    // 비 소리 테스트 버튼: 모든 장소 화면의 오른쪽 가장자리에 있는 비 모양 아이콘. 누를 때마다 빗소리를 켜고 끈다
    // AudioManager가 자기 밑에 만들어 씬이 바뀌어도 남는다 (처음은 꺼짐, 켜진 동안 아이콘이 밝다)
    public class RainToggleView : MonoBehaviour
    {
        // 수첩·인물 일지(30) 위, ESC 메뉴(40)·엔딩(60) 아래
        const int SortingOrder = 35;

        Image _icon;
        Image _frame;

        public static RainToggleView Create(Transform parent)
        {
            var canvas = UIKit.Canvas("RainToggleCanvas", parent, SortingOrder);
            var view = canvas.gameObject.AddComponent<RainToggleView>();
            view.Build((RectTransform)canvas.transform);
            return view;
        }

        void Build(RectTransform root)
        {
            var button = UIKit.Button("RainToggle", root, "", Toggle, 18);
            var rt = (RectTransform)button.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(72f, 72f);
            rt.anchoredPosition = new Vector2(-10f, 0f);
            _frame = (Image)button.targetGraphic;
            _icon = UIKit.Image("Icon", button.transform, ScarsArt.IconRain, Color.white);
            _icon.preserveAspect = true;
            // 귀퉁이 문양에 가리지 않도록 테두리 안쪽에
            UIKit.Stretch(_icon.rectTransform, 20f, 20f);
            Refresh();
        }

        void Toggle()
        {
            AudioManager.RainOn = !AudioManager.RainOn;
            Refresh();
        }

        void Refresh()
        {
            bool on = AudioManager.RainOn;
            if (_icon != null) _icon.color = on ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            if (_frame != null) _frame.color = on ? Color.white : new Color(1f, 1f, 1f, 0.7f);
        }
    }
}
