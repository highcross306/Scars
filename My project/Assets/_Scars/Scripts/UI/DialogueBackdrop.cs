using Scars.Core;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI
{
    // 대화 배경: 대사가 나오는 동안 그 대화(또는 대사)에 정한 배경 그림을 화면 맨 아래(정렬 -20)에 깐다
    // 그림은 DialogueData.background (대사마다 바꾸려면 DialogueNode.background). 대화가 끝나면 사라진다
    // 어느 씬에서 대화가 나와도 보이도록 게임 시작 때 저절로 생기고 씬과 함께 사라지지 않는다 (EndingView와 같은 방식)
    // 서재 탐색 화면(-10)보다 아래라서 서재에서는 서재 그림이 그대로 보인다
    public class DialogueBackdrop : MonoBehaviour
    {
        const int SortingOrder = -20;

        static DialogueBackdrop _instance;

        Canvas _canvas;
        Image _image;
        AspectRatioFitter _fitter;
        Sprite _shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("DialogueBackdrop");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DialogueBackdrop>();
        }

        void Awake()
        {
            _canvas = UIKit.Canvas("BackdropCanvas", transform, SortingOrder);
            var root = (RectTransform)_canvas.transform;
            var black = UIKit.Image("Black", root, (Sprite)null, Color.black);
            UIKit.Stretch(black.rectTransform);
            _image = UIKit.Image("Background", root, (Sprite)null, Color.white);
            UIKit.Stretch(_image.rectTransform);
            // 비율을 지키며 화면을 꽉 채운다 (넘치는 쪽은 잘림)
            _fitter = _image.gameObject.AddComponent<AspectRatioFitter>();
            _fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Show(null);
            ScreenFader.ReadyChecks.Add(IsShowingCurrent);
        }

        // 화면 전환: 지금 대사의 배경을 깔아 둔 뒤에야 밝아진다
        bool IsShowingCurrent() { return CurrentSprite() == _shown; }

        static Sprite CurrentSprite()
        {
            var flow = GameManager.Instance != null ? GameManager.Instance.Flow : null;
            var runner = flow != null ? flow.Dialogue : null;
            return runner != null ? runner.CurrentBackground : null;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
            ScreenFader.ReadyChecks.Remove(IsShowingCurrent);
        }

        void LateUpdate()
        {
            // 장소가 바뀌며 어두워지는 동안에는 그 장소의 배경을 그대로 둔다
            if (ScreenFader.Freezing) return;
            var sprite = CurrentSprite();
            if (sprite != _shown) Show(sprite);
        }

        void Show(Sprite sprite)
        {
            _shown = sprite;
            _canvas.gameObject.SetActive(sprite != null);
            if (sprite == null) return;
            _image.sprite = sprite;
            _fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }
    }
}
