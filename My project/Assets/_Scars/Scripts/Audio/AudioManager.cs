using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Scars.Audio
{
    // GameManager 오브젝트의 자식으로 두어 씬이 바뀌어도 유지한다 (BGM은 씬을 옮겨도 재생 위치를 유지)
    // 소리 R2 가이드 기준: BGM 두 줄(교차 전환) · 환경음 두 줄 + 근접 덧입히기 · 비(테스트 버튼) · 시간 경고 반복 · 효과음
    // 게임 이벤트와의 연결은 GameSoundDirector, 화면 오른쪽 비 버튼은 RainToggleView
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] AudioSource bgmSource;
        [SerializeField] AudioSource sfxSource;
        [Tooltip("비우면 Resources/Audio/sound-library를 쓴다")]
        [SerializeField] SoundLibrary library;

        public static AudioManager Instance { get; private set; }

        const string MutedKey = "scars.audio.muted";
        const float BgmFade = 1.5f;
        const float AmbienceFade = 2f;
        const float LayerFade = 1f;
        const float RainVolume = 0.8f;

        // 소리 끄기 (ESC 메뉴). 모든 소리를 AudioListener로 한 번에 끈다
        // '처음부터 다시'에서는 그대로 두고, 게임을 껐다 켜면(웹은 '게임 종료' 뒤 시작 화면) 기본값(켜짐)으로 돌아간다
        public static bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        static bool _muted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ResetMute()
        {
            PlayerPrefs.DeleteKey(MutedKey);   // 예전 버전이 남긴 값
            Muted = false;
        }

        Channel _bgmA, _bgmB, _ambA, _ambB, _layer, _rain, _tick;
        AudioSource _sfxPitched;
        AudioSource _held;
        readonly HashSet<string> _warned = new HashSet<string>();
        readonly HashSet<string> _playedThisFrame = new HashSet<string>();
        int _playedFrame = -1;
        int _lastSpecificFrame = -1;
        int _fallbackPriority;
        string _fallbackId;
        int _fallbackFrame = -1;
        int _bgmRequest;
        bool _rainOn = true;   // 처음부터 켜짐. 끈 것은 '처음부터 다시'에서도 유지한다
        bool _rainAllowed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (library == null) library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            if (bgmSource == null) bgmSource = NewSource();
            if (sfxSource == null) sfxSource = NewSource();
            Prepare(bgmSource);
            Prepare(sfxSource);
            _bgmA = new Channel(bgmSource);
            _bgmB = new Channel(NewSource());
            _ambA = new Channel(NewSource());
            _ambB = new Channel(NewSource());
            _layer = new Channel(NewSource());
            _rain = new Channel(NewSource());
            _tick = new Channel(NewSource());
            _sfxPitched = NewSource();
            _held = NewSource();
            if (GetComponent<GameSoundDirector>() == null) gameObject.AddComponent<GameSoundDirector>();
            RainToggleView.Create(transform);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _bgmA.Tick(dt);
            _bgmB.Tick(dt);
            _ambA.Tick(dt);
            _ambB.Tick(dt);
            _layer.Tick(dt);
            _rain.Tick(dt);
            _tick.Tick(dt);
            // 일반 확인음은 한 프레임 늦게: 같은 입력에서 더 구체적인 소리가 났으면 생략한다 (가이드: 한 번의 조작에 한 번만)
            if (_fallbackId != null && _fallbackFrame < Time.frameCount)
            {
                var id = _fallbackId;
                _fallbackId = null;
                if (_lastSpecificFrame != _fallbackFrame) PlayNow(id, 1f);
            }
        }

        AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            Prepare(source);
            return source;
        }

        static void Prepare(AudioSource source)
        {
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
        }

        SoundEntry Entry(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var entry = library != null ? library.Find(id) : null;
            if ((entry == null || entry.Clip == null) && _warned.Add(id))
                Debug.LogWarning("[AudioManager] 소리를 찾지 못했다: " + id);
            return entry != null && entry.Clip != null ? entry : null;
        }

        // ── 효과음 ──

        // 효과음 한 번. 같은 프레임에 같은 소리는 한 번만
        public static void Play(string id) { Play(id, 1f); }

        public static void Play(string id, float pitch)
        {
            var m = Instance;
            if (m == null || string.IsNullOrEmpty(id)) return;
            m._lastSpecificFrame = Time.frameCount;
            m.PlayNow(id, pitch);
        }

        // 커서 진입음처럼 다른 소리를 막지 않는 가벼운 소리 (같은 프레임의 확인음을 생략시키지 않는다)
        public static void PlayLight(string id)
        {
            var m = Instance;
            if (m == null || string.IsNullOrEmpty(id)) return;
            m.PlayNow(id, 1f);
        }

        // 일반 확인음 (ui-confirm 등). 같은 프레임에 다른 효과음이 나면 생략한다
        // 같은 프레임에 대체음이 여럿이면 priority가 높은 하나만 (창 열림·닫힘 1 > 확인음 0)
        public static void PlayFallback(string id) { PlayFallback(id, 0); }

        public static void PlayFallback(string id, int priority)
        {
            var m = Instance;
            if (m == null || string.IsNullOrEmpty(id)) return;
            if (m._fallbackId != null && m._fallbackFrame == Time.frameCount && m._fallbackPriority > priority) return;
            m._fallbackId = id;
            m._fallbackFrame = Time.frameCount;
            m._fallbackPriority = priority;
        }

        // seconds 뒤에 한 번 (실제 시간 기준). 돌려준 예약은 CancelDelayed로 취소할 수 있다
        public static Coroutine PlayDelayed(string id, float seconds)
        {
            var m = Instance;
            if (m == null || string.IsNullOrEmpty(id)) return null;
            return m.StartCoroutine(m.PlayAfter(id, seconds));
        }

        public static void CancelDelayed(Coroutine delayed)
        {
            if (Instance != null && delayed != null) Instance.StopCoroutine(delayed);
        }

        // 중간에 끊을 수 있는 긴 효과음 한 줄 (감식 일괄 연출: 서랍 3초). 새로 틀면 앞의 것은 멈춘다
        public static void PlayHeld(string id)
        {
            var m = Instance;
            if (m == null || string.IsNullOrEmpty(id)) return;
            m._lastSpecificFrame = Time.frameCount;
            m._held.Stop();
            var entry = m.Entry(id);
            if (entry == null) return;
            m._held.clip = entry.Clip;
            m._held.volume = entry.Volume;
            m._held.Play();
        }

        public static void PauseHeld(bool pause)
        {
            if (Instance == null || Instance._held == null) return;
            if (pause) Instance._held.Pause(); else Instance._held.UnPause();
        }

        public static void StopHeld()
        {
            if (Instance != null) Instance._held.Stop();
        }

        IEnumerator PlayAfter(string id, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Play(id);
        }

        void PlayNow(string id, float pitch)
        {
            if (_playedFrame != Time.frameCount)
            {
                _playedFrame = Time.frameCount;
                _playedThisFrame.Clear();
            }
            if (!_playedThisFrame.Add(id)) return;
            var entry = Entry(id);
            if (entry == null) return;
            if (Mathf.Approximately(pitch, 1f))
            {
                sfxSource.PlayOneShot(entry.Clip, entry.Volume);
                return;
            }
            _sfxPitched.pitch = pitch;
            _sfxPitched.PlayOneShot(entry.Clip, entry.Volume);
        }

        // ── BGM: 같은 곡이면 그대로 이어서, 다른 곡이면 교차 전환. null이면 끈다 ──

        public static string CurrentBgm
        {
            get
            {
                var m = Instance;
                if (m == null) return null;
                var c = m.ActiveBgm;
                return c != null ? c.Id : null;
            }
        }

        Channel ActiveBgm => _bgmA.IsOn ? _bgmA : _bgmB.IsOn ? _bgmB : null;

        public static void PlayBgm(string id) { PlayBgm(id, 0f); }

        // delay: 앞선 소리의 잔향이 끝난 뒤 시작할 때 (예: 시간초과 종료음 뒤 추론곡)
        public static void PlayBgm(string id, float delay)
        {
            var m = Instance;
            if (m == null) return;
            int request = ++m._bgmRequest;
            if (delay > 0f)
            {
                m.FadeOutBgm();
                m.StartCoroutine(m.BgmAfter(id, delay, request));
                return;
            }
            m.SwitchBgm(id);
        }

        IEnumerator BgmAfter(string id, float delay, int request)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (request == _bgmRequest) SwitchBgm(id);
        }

        void SwitchBgm(string id)
        {
            var active = ActiveBgm;
            if (string.IsNullOrEmpty(id))
            {
                FadeOutBgm();
                return;
            }
            if (active != null && active.Id == id) return;
            var entry = Entry(id);
            FadeOutBgm();
            if (entry == null) return;
            var next = active == _bgmA ? _bgmB : _bgmA;
            next.Start(entry, 1f, BgmFade);
        }

        void FadeOutBgm()
        {
            _bgmA.FadeOut(BgmFade);
            _bgmB.FadeOut(BgmFade);
        }

        // ── 환경음: 장소의 바탕 소리 (교차 전환) + 근접 덧입히기 (벽난로) ──

        public static void SetAmbience(string id, float volume)
        {
            var m = Instance;
            if (m == null) return;
            var active = m._ambA.IsOn ? m._ambA : m._ambB.IsOn ? m._ambB : null;
            if (string.IsNullOrEmpty(id))
            {
                m._ambA.FadeOut(AmbienceFade);
                m._ambB.FadeOut(AmbienceFade);
                return;
            }
            if (active != null && active.Id == id)
            {
                active.FadeTo(volume, AmbienceFade);
                return;
            }
            var entry = m.Entry(id);
            m._ambA.FadeOut(AmbienceFade);
            m._ambB.FadeOut(AmbienceFade);
            if (entry == null) return;
            var next = active == m._ambA ? m._ambB : m._ambA;
            next.Start(entry, volume, AmbienceFade);
        }

        // 근접할 때만 더하는 환경음 (예: 벽난로를 확대했을 때). null이면 줄여서 끈다
        public static void SetAmbienceLayer(string id)
        {
            var m = Instance;
            if (m == null) return;
            if (string.IsNullOrEmpty(id))
            {
                m._layer.FadeOut(LayerFade);
                return;
            }
            if (m._layer.IsOn && m._layer.Id == id) return;
            var entry = m.Entry(id);
            if (entry != null) m._layer.Start(entry, 1f, LayerFade);
        }

        // ── 비 (버튼으로 켜고 끈다. 장소를 옮겨도 버튼 상태는 유지) ──
        // 소리는 버튼이 켜져 있고(RainOn) 지금 단계가 비를 허락할 때(RainAllowed, PhaseData.RainAudible)만 난다

        public static bool RainOn
        {
            get => Instance != null && Instance._rainOn;
            set
            {
                var m = Instance;
                if (m == null || m._rainOn == value) return;
                m._rainOn = value;
                m.ApplyRain();
            }
        }

        public static bool RainAllowed
        {
            get => Instance != null && Instance._rainAllowed;
            set
            {
                var m = Instance;
                if (m == null || m._rainAllowed == value) return;
                m._rainAllowed = value;
                m.ApplyRain();
            }
        }

        // 실제로 비 소리가 나는 중인가
        public static bool RainAudible => Instance != null && Instance._rain.IsOn;

        void ApplyRain()
        {
            if (!(_rainOn && _rainAllowed))
            {
                if (_rain.IsOn) _rain.FadeOut(AmbienceFade);
                return;
            }
            if (_rain.IsOn) return;
            var entry = Entry(SoundIds.AmbWindowRain);
            if (entry != null) _rain.Start(entry, RainVolume, LayerFade);
        }

        // ── 시간 경고 (남은 10초). 멈춤 동안은 일시정지, 끝나면 바로 끈다 ──

        public static void SetTick(bool running, bool paused)
        {
            var m = Instance;
            if (m == null) return;
            if (!running)
            {
                if (m._tick.IsOn) m._tick.StopNow();
                return;
            }
            if (!m._tick.IsOn)
            {
                if (paused) return;
                var entry = m.Entry(SoundIds.TimeoutTick);
                if (entry != null) m._tick.Start(entry, 1f, 0f);
                return;
            }
            if (paused) m._tick.Pause();
            else m._tick.Resume();
        }

        // 엔딩: 탐색·추론곡, 환경음, 경고음을 모두 끈다 (비는 단계가 허락하지 않으면 GameSoundDirector가 끈다)
        public static void StopScene()
        {
            var m = Instance;
            if (m == null) return;
            m._bgmRequest++;
            m.FadeOutBgm();
            m._ambA.FadeOut(AmbienceFade);
            m._ambB.FadeOut(AmbienceFade);
            m._layer.FadeOut(LayerFade);
            if (m._tick.IsOn) m._tick.StopNow();
        }

        // 한 줄의 반복·단발 소리 (BGM·환경음·비·경고음). 볼륨은 Level(0~1, 페이드) × Gain(목록 음량 × 요청 음량)
        class Channel
        {
            public readonly AudioSource Source;
            public string Id { get; private set; }
            float _level;
            float _target;
            float _rate;
            float _gain = 1f;
            float _volume = 1f;

            public Channel(AudioSource source) { Source = source; }

            // 켜져 있거나 켜지는 중 (꺼지는 중이면 false)
            public bool IsOn => Id != null && _target > 0f;

            public void Start(SoundEntry entry, float volume, float fade)
            {
                Id = entry.Id;
                _gain = entry.Volume;
                _volume = Mathf.Clamp01(volume);
                _paused = false;
                Source.Stop();
                Source.clip = entry.Clip;
                Source.loop = entry.Loop;
                Source.pitch = 1f;
                _level = fade > 0f ? 0f : _volume;
                _target = _volume;
                _rate = fade > 0f ? Mathf.Max(_volume, 0.01f) / fade : float.MaxValue;
                Source.volume = _level * _gain;
                Source.Play();
            }

            public void FadeTo(float volume, float fade)
            {
                _volume = Mathf.Clamp01(volume);
                _target = _volume;
                _rate = fade > 0f ? Mathf.Max(Mathf.Abs(_target - _level), 0.01f) / fade : float.MaxValue;
            }

            public void FadeOut(float fade)
            {
                if (Id == null) return;
                _target = 0f;
                _rate = fade > 0f ? Mathf.Max(_level, 0.01f) / fade : float.MaxValue;
            }

            public void StopNow()
            {
                _paused = false;
                Source.Stop();
                Id = null;
                _level = _target = 0f;
            }

            public void Tick(float dt)
            {
                if (Id == null) return;
                if (!Mathf.Approximately(_level, _target)) _level = Mathf.MoveTowards(_level, _target, _rate * dt);
                Source.volume = _level * _gain;
                // 다 줄었거나, 반복하지 않는 곡(엔딩곡)이 끝까지 재생됐으면 정리 (Pause로 멈춘 경고음은 제외)
                bool finished = !Source.loop && !_paused && _target > 0f && !Source.isPlaying;
                if ((_target <= 0f && _level <= 0f) || finished) StopNow();
            }

            bool _paused;

            public bool IsPaused => _paused;

            public void Pause()
            {
                if (Id == null || _paused) return;
                _paused = true;
                Source.Pause();
            }

            public void Resume()
            {
                if (Id == null || !_paused) return;
                _paused = false;
                Source.UnPause();
            }
        }
    }
}
