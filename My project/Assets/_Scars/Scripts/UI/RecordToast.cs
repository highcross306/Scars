using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // "수첩에 기록됨" 같은 짧은 알림 (대화 중 카드가 수첩에 들어갈 때, ui_record_stamp와 함께)
    // 화면 위쪽 가운데에 잠깐 떴다가 사라진다. 입력은 막지 않는다
    public class RecordToast : MonoBehaviour
    {
        const float Hold = 1.4f;
        const float Fade = 0.4f;

        static RecordToast _instance;
        CanvasGroup _group;
        TMP_Text _text;
        float _left;

        public static void Show(string message)
        {
            if (_instance == null) _instance = Create();
            _instance._text.text = message;
            _instance._left = Hold + Fade;
            _instance._group.alpha = 1f;
            _instance.enabled = true;   // 떠 있는 동안만 Update가 돈다
        }

        static RecordToast Create()
        {
            var canvas = UIKit.Canvas("RecordToastCanvas", null, 45);
            DontDestroyOnLoad(canvas.gameObject);
            var toast = canvas.gameObject.AddComponent<RecordToast>();
            var root = (RectTransform)canvas.transform;
            var plate = UIKit.Image("Plate", root, ScarsArt.ButtonNormal, Color.white);
            plate.raycastTarget = false;
            var rt = plate.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(300f, 56f);
            rt.anchoredPosition = new Vector2(0f, -28f);
            toast._group = plate.gameObject.AddComponent<CanvasGroup>();
            toast._group.blocksRaycasts = false;
            toast._group.alpha = 0f;
            toast.enabled = false;
            toast._text = UIKit.Text("Label", plate.transform, "", 22, ScarsPalette.Gold, TextAnchor.MiddleCenter, true);
            toast._text.raycastTarget = false;
            UIKit.Stretch(toast._text.rectTransform, 10f, 2f);
            return toast;
        }

        void Update()
        {
            _left -= Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(_left / Fade);
            if (_left <= 0f) enabled = false;
        }
    }
}
