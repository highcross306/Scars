using UnityEngine;

namespace Scars.Audio
{
    // GameManager 오브젝트의 자식으로 두어 씬이 바뀌어도 유지한다
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] AudioSource bgmSource;
        [SerializeField] AudioSource sfxSource;

        public static AudioManager Instance { get; private set; }

        const string MutedKey = "scars.audio.muted";

        // 소리 끄기 (ESC 메뉴). 모든 소리를 AudioListener로 한 번에 끄고, 다음 실행에도 기억한다
        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplySavedMute() { AudioListener.volume = Muted ? 0f : 1f; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(string sound) { }
    }
}
