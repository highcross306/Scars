using Scars.Core;
using Scars.Investigation;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI.Study
{
    // 우측 상단 회중시계: 남은 조사 시간 (InvestigationTimer). 정상 · 경고(≤1:59) · 위험(≤0:29) 그림이 바뀐다
    // 경고부터 시계 테두리가 붉게 맥동하고, 위험이면 화면 가장자리에 붉은 비네팅이 점멸한다 (명세: Phase 3 서재 조사 제한 시간)
    public class PocketWatchView : MonoBehaviour
    {
        // 화면은 프리팹(Prefabs/UI/StudyExplore 안 HUD/PocketWatch · Overlay)에서 꾸민다
        [SerializeField] GameObject body;
        [SerializeField] Image watch;
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text stateLabel;
        [Tooltip("경고부터 붉게 맥동하는 시계 테두리 (시계판보다 사방 14 크게. 그림은 실행 때 만든다)")]
        [SerializeField] Image edgeEffect;
        [Tooltip("위험 단계에서 점멸하는 붉은 비네팅 (그림은 실행 때 만든다)")]
        [SerializeField] Image vignetteEffect;
        [Tooltip("시간 초과 순간 잠깐 뜨는 띠")]
        [SerializeField] CanvasGroup timeout;
        TimerStage _shownStage = (TimerStage)(-1);
        int _shownSeconds = -1;
        bool _wasTimedOut;
        float _timedOutAt;
        const float TimeoutBannerSeconds = 3.5f;

        void Awake()
        {
            edgeEffect.sprite = UIKit.GlowBorder;
            edgeEffect.type = Image.Type.Sliced;
            // 가운데가 비고 화면 가장자리만 진한 그림
            vignetteEffect.sprite = EdgeSprite(10f, 1.6f);
        }

        void Update()
        {
            var flow = GameSession.Flow;
            var timer = flow != null ? flow.Timer : null;
            bool timedOut = flow != null && flow.IsTimedOut;
            if (timedOut && !_wasTimedOut) _timedOutAt = Time.unscaledTime;
            _wasTimedOut = timedOut;
            UpdateTimeoutBanner(timedOut);
            bool show = timer != null && !timedOut;
            if (body.activeSelf != show) body.SetActive(show);
            if (!show)
            {
                SetEffects(0f, 0f);
                return;
            }

            int s = Mathf.Max(0, timer.DisplaySeconds);
            // 글자는 초가 바뀔 때만 만든다
            if (s != _shownSeconds)
            {
                _shownSeconds = s;
                timeText.text = $"{s / 60:00}:{s % 60:00}";
            }
            if (timer.Stage != _shownStage)
            {
                _shownStage = timer.Stage;
                watch.sprite = timer.Stage == TimerStage.Danger ? ScarsArt.TimerDanger
                    : timer.Stage == TimerStage.Warning ? ScarsArt.TimerWarning : ScarsArt.TimerNormal;
                timeText.color = timer.Stage == TimerStage.Normal ? ScarsPalette.Parchment
                    : timer.Stage == TimerStage.Warning ? ScarsPalette.Gold : ScarsPalette.Danger;
            }
            stateLabel.text = !timer.IsStarted ? "조사 시작 전" : timer.IsPaused ? "시간 멈춤" : timer.IsLastMinute ? "마지막 1분" : "조사 시간";

            // 멈춘 동안에는 효과도 멈춘다 (실제 시간 기준 맥동)
            bool running = timer.IsRunning;
            float t = Time.unscaledTime;
            float edge = 0f, vignette = 0f;
            if (running && timer.Stage == TimerStage.Warning) edge = 0.45f + 0.3f * Mathf.Sin(t * 3.2f);
            if (running && timer.Stage == TimerStage.Danger)
            {
                edge = 0.7f + 0.3f * Mathf.Sin(t * 5.5f);
                vignette = Mathf.Sin(t * 2.4f) > 0.2f ? 0.32f : 0.12f;   // 상단 글자와 남은 시간이 읽히는 농도
            }
            SetEffects(edge, vignette);
        }

        // 시간 초과 순간: 가운데 위에 잠깐 떴다가 사라진다
        void UpdateTimeoutBanner(bool timedOut)
        {
            if (timeout == null) return;
            float age = Time.unscaledTime - _timedOutAt;
            float alpha = !timedOut || age > TimeoutBannerSeconds ? 0f
                : Mathf.Min(1f, age / 0.3f) * Mathf.Clamp01((TimeoutBannerSeconds - age) / 0.8f);
            timeout.alpha = alpha;
            if (timeout.gameObject.activeSelf != alpha > 0f) timeout.gameObject.SetActive(alpha > 0f);
        }

        void SetEffects(float edge, float vignette)
        {
            if (edgeEffect != null) edgeEffect.color = new Color(0.95f, 0.16f, 0.12f, Mathf.Clamp01(edge));
            if (vignetteEffect != null) vignetteEffect.color = new Color(0.7f, 0.03f, 0.03f, Mathf.Clamp01(vignette));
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
