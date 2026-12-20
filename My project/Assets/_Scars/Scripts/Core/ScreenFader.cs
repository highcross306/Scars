using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scars.Core
{
    // 화면 전환 (장소가 바뀔 때)
    // 1) 그 장소의 마지막 대사·배경을 그대로 둔 채(Freezing) FadeOutSeconds 동안 검게 어두워진다
    // 2) 검은 동안 다음 씬을 부른다
    // 3) 다음 대사와 다음 배경이 실제로 화면에 나온 것을 확인한 뒤에만(ReadyChecks) FadeInSeconds 동안 밝아진다
    // 씬을 부르는 곳(GameManager 단계 전환, 타이틀로 돌아가기)은 SceneManager.LoadScene 대신 ScreenFader.LoadScene을 쓴다
    // 게임 시작 때 저절로 생기고 씬과 함께 사라지지 않는다. 맨 위(정렬 1000)에 깔리고, 전환 중에는 클릭을 막는다
    public class ScreenFader : MonoBehaviour
    {
        const float FadeOutSeconds = 1f;
        const float FadeInSeconds = 1f;
        // 준비 확인이 끝내 안 되면(그리는 화면이 없는 등) 검은 화면에 갇히지 않도록 이만큼 기다린 뒤 경고를 남기고 밝힌다
        const float ReadyTimeoutSeconds = 10f;
        const int SortingOrder = 1000;

        static ScreenFader _instance;

        // 밝아져도 되는지 묻는 확인들 (대화창: 지금 대사를 그렸는가, 대화 배경: 지금 배경을 깔았는가). 모두 true여야 밝아진다
        public static readonly List<Func<bool>> ReadyChecks = new List<Func<bool>>();

        Image _black;
        string _pending;
        bool _running;
        bool _freezing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() { Ensure(); }

        static ScreenFader Ensure()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("ScreenFader");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ScreenFader>();
            return _instance;
        }

        // 어두워진 뒤 씬을 부르고, 다음 화면이 준비되면 밝아진다. 전환 중에 또 부르면 마지막 씬으로 간다
        public static void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (!Application.isPlaying)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }
            Ensure().Begin(sceneName);
        }

        // 곧바로 검은 화면으로 (게임 처음 시작: 시작 화면 없이 검은 화면에서 첫 장소가 밝아진다)
        // 뒤이어 LoadScene을 부르면 어두워지는 단계를 건너뛰고 바로 씬을 부른다
        public static void CutToBlack()
        {
            if (!Application.isPlaying) return;
            var fader = Ensure();
            fader.SetAlpha(1f);
            fader._black.enabled = true;
            fader._black.raycastTarget = true;
        }

        // 전환 중인지 (어두워지는 중 · 검은 화면 · 밝아지는 중). 전환 중에는 대사를 넘기지 않는다
        public static bool IsFading => _instance != null && _instance._running;

        // 어두워지는 중 · 씬을 부르는 중: 화면은 이전 장소의 마지막 모습 그대로 둔다 (대화창·배경이 새로 그리지 않음)
        public static bool Freezing => _instance != null && _instance._freezing;

        void Awake()
        {
            var canvasGo = new GameObject("FadeCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            canvasGo.AddComponent<GraphicRaycaster>();

            var blackGo = new GameObject("Black", typeof(RectTransform));
            blackGo.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)blackGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _black = blackGo.AddComponent<Image>();
            SetAlpha(0f);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Begin(string sceneName)
        {
            _pending = sceneName;
            if (_running) return;
            // 부른 그 순간부터 화면을 멈춘다 (같은 프레임에 다음 대사가 그려지지 않도록)
            _running = true;
            _freezing = true;
            _black.raycastTarget = true;
            _black.enabled = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // 1) 어두워지기
            for (float a = _black.color.a; a < 1f; a += Time.unscaledDeltaTime / FadeOutSeconds)
            {
                SetAlpha(a);
                yield return null;
            }
            SetAlpha(1f);

            // 2) 검은 동안 씬 바꾸기. 바뀌는 사이 또 불렸으면 마지막 씬까지 이어서 부른다
            while (_pending != null)
            {
                var scene = _pending;
                _pending = null;
                var load = SceneManager.LoadSceneAsync(scene);
                while (load != null && !load.isDone) yield return null;
            }
            _freezing = false;

            // 3) 다음 대사·배경이 화면에 나올 때까지 검은 채로 기다린다
            float waited = 0f;
            yield return null;   // 새 씬의 Start·첫 그리기가 한 번 돈 뒤부터 확인
            while (!Ready())
            {
                waited += Time.unscaledDeltaTime;
                if (waited >= ReadyTimeoutSeconds)
                {
                    Debug.LogWarning("[ScreenFader] 다음 대사·배경이 준비되지 않아 " + ReadyTimeoutSeconds + "초 뒤 화면을 밝힌다");
                    break;
                }
                yield return null;
            }

            // 4) 밝아지기
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / FadeInSeconds)
            {
                SetAlpha(a);
                yield return null;
            }
            SetAlpha(0f);
            _running = false;
            _black.raycastTarget = false;
            _black.enabled = false;
            if (_pending != null) Begin(_pending);
        }

        static bool Ready()
        {
            for (int i = ReadyChecks.Count - 1; i >= 0; i--)
            {
                var check = ReadyChecks[i];
                if (check == null) { ReadyChecks.RemoveAt(i); continue; }
                if (!check()) return false;
            }
            return true;
        }

        void SetAlpha(float a)
        {
            _black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(a));
        }
    }
}
