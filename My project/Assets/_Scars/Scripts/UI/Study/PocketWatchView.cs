using Scars.Core;
using Scars.Investigation;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI.Study
{
    // 우측 상단 회중시계: 남은 조사 시간 (InvestigationTimer). 정상 · 경고(≤1:59) · 위험(≤0:29) 그림이 바뀐다
    // 경고부터 화면 테두리가 붉게 맥동하고, 위험이면 비네팅이 점멸한다 (명세: Phase 3 서재 조사 제한 시간)
    public class PocketWatchView : MonoBehaviour
    {
        GameObject _body;
        Image _watch;
        Text _time;
        Text _stateLabel;
        Image _edge;
        Image _vignette;
        TimerStage _shownStage = (TimerStage)(-1);
        CanvasGroup _timeout;
        bool _wasTimedOut;
        float _timedOutAt;
        const float TimeoutBannerSeconds = 3.5f;

        public static PocketWatchView Create(Transform parent, Transform overlayParent)
        {
            var root = UIKit.Rect("PocketWatch", parent);
            root.anchorMin = root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(1f, 1f);
            root.sizeDelta = new Vector2(250f, 110f);
            root.anchoredPosition = new Vector2(-24f, -110f);
            var view = root.gameObject.AddComponent<PocketWatchView>();
            var body = UIKit.Rect("Body", root);
            UIKit.Stretch(body);
            view._body = body.gameObject;

            var plate = UIKit.Image("Plate", body, ScarsArt.PanelDark, new Color(1f, 1f, 1f, 0.92f));
            UIKit.Stretch(plate.rectTransform);
            view._watch = UIKit.Image("Watch", body, ScarsArt.TimerNormal, Color.white);
            view._watch.preserveAspect = true;
            UIKit.Anchor(view._watch, 0.04f, 0.1f, 0.36f, 0.9f);
            view._time = UIKit.Text("Time", body, "07:00", 40, ScarsPalette.Parchment, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(view._time, 0.4f, 0.34f, 0.97f, 0.92f);
            view._stateLabel = UIKit.Text("State", body, "조사 시간", 17, ScarsPalette.Gold, TextAnchor.MiddleLeft);
            UIKit.Anchor(view._stateLabel, 0.4f, 0.08f, 0.97f, 0.36f);

            // 화면 가장자리 효과 (클릭은 막지 않는다)
            view._edge = BuildEdge(overlayParent);
            view._vignette = BuildVignette(overlayParent);
            view._timeout = BuildTimeoutBanner(overlayParent);
            return view;
        }

        void Update()
        {
            var manager = GameManager.Instance;
            var timer = manager != null ? manager.Flow.Timer : null;
            bool timedOut = manager != null && manager.Flow.IsTimedOut;
            if (timedOut && !_wasTimedOut) _timedOutAt = Time.unscaledTime;
            _wasTimedOut = timedOut;
            UpdateTimeoutBanner(timedOut);
            bool show = timer != null && !timedOut;
            if (_body.activeSelf != show) _body.SetActive(show);
            if (!show)
            {
                SetEffects(0f, 0f);
                return;
            }

            int s = Mathf.Max(0, timer.DisplaySeconds);
            _time.text = $"{s / 60:00}:{s % 60:00}";
            if (timer.Stage != _shownStage)
            {
                _shownStage = timer.Stage;
                _watch.sprite = ScarsArt.Sprite(timer.Stage == TimerStage.Danger ? ScarsArt.TimerDanger
                    : timer.Stage == TimerStage.Warning ? ScarsArt.TimerWarning : ScarsArt.TimerNormal);
                _time.color = timer.Stage == TimerStage.Normal ? ScarsPalette.Parchment
                    : timer.Stage == TimerStage.Warning ? ScarsPalette.Gold : ScarsPalette.Danger;
            }
            _stateLabel.text = !timer.IsStarted ? "조사 시작 전" : timer.IsPaused ? "시간 멈춤" : timer.IsLastMinute ? "마지막 1분" : "조사 시간";

            // 멈춘 동안에는 효과도 멈춘다 (실제 시간 기준 맥동)
            bool running = timer.IsRunning;
            float t = Time.unscaledTime;
            float edge = 0f, vignette = 0f;
            if (running && timer.Stage == TimerStage.Warning) edge = 0.18f + 0.14f * Mathf.Sin(t * 3.2f);
            if (running && timer.Stage == TimerStage.Danger)
            {
                edge = 0.32f + 0.2f * Mathf.Sin(t * 5.5f);
                vignette = Mathf.Sin(t * 2.4f) > 0.2f ? 0.55f : 0.25f;
            }
            SetEffects(edge, vignette);
        }

        // 시간 초과 순간: 가운데 위에 잠깐 떴다가 사라진다
        void UpdateTimeoutBanner(bool timedOut)
        {
            if (_timeout == null) return;
            float age = Time.unscaledTime - _timedOutAt;
            float alpha = !timedOut || age > TimeoutBannerSeconds ? 0f
                : Mathf.Min(1f, age / 0.3f) * Mathf.Clamp01((TimeoutBannerSeconds - age) / 0.8f);
            _timeout.alpha = alpha;
            if (_timeout.gameObject.activeSelf != alpha > 0f) _timeout.gameObject.SetActive(alpha > 0f);
        }

        static CanvasGroup BuildTimeoutBanner(Transform parent)
        {
            var band = UIKit.Image("TimeoutBanner", parent, ScarsArt.HudBar, new Color(1f, 1f, 1f, 0.95f));
            UIKit.Anchor(band, 0.25f, 0.72f, 0.75f, 0.84f);
            var title = UIKit.Text("Title", band.transform, "시간이 다 됐다", 38, ScarsPalette.Danger, TextAnchor.MiddleCenter, true);
            UIKit.Anchor(title, 0f, 0.42f, 1f, 0.95f);
            var sub = UIKit.Text("Sub", band.transform, "지금까지 모은 단서로 가설을 세워야 한다", 20, ScarsPalette.Parchment, TextAnchor.MiddleCenter);
            UIKit.Anchor(sub, 0f, 0.08f, 1f, 0.45f);
            var group = band.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            band.gameObject.SetActive(false);
            return group;
        }

        void SetEffects(float edge, float vignette)
        {
            if (_edge != null) _edge.color = new Color(0.75f, 0.08f, 0.08f, Mathf.Clamp01(edge));
            if (_vignette != null) _vignette.color = new Color(0f, 0f, 0f, Mathf.Clamp01(vignette));
        }

        // 가장자리 붉은 맥동: 가운데가 비고 테두리만 진한 그림을 코드로 만든다
        static Image BuildEdge(Transform parent)
        {
            var image = UIKit.Image("WarningEdge", parent, EdgeSprite(28f, 3f), new Color(0.75f, 0.08f, 0.08f, 0f));
            UIKit.Stretch(image.rectTransform);
            return image;
        }

        static Image BuildVignette(Transform parent)
        {
            var image = UIKit.Image("DangerVignette", parent, EdgeSprite(10f, 1.6f), new Color(0f, 0f, 0f, 0f));
            UIKit.Stretch(image.rectTransform);
            return image;
        }

        static Sprite EdgeSprite(float hardness, float power)
        {
            const int w = 96, h = 54;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Min(x, w - 1 - x) / (w * 0.5f);
                float dy = Mathf.Min(y, h - 1 - y) / (h * 0.5f);
                float d = Mathf.Min(dx, dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d * hardness / 6f), power);
                pixels[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
