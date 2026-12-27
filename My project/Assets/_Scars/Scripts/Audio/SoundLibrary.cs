using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scars.Audio
{
    // 소리 id → AudioClip 목록 (Resources/Audio/sound-library). AudioManager가 처음 쓸 때 불러온다
    // 파일은 Assets/_Scars/Audio/SCARS-R2/ 아래에 가이드의 폴더·파일명 그대로 있다
    [CreateAssetMenu(menuName = "Scars/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/sound-library";

        [SerializeField] List<SoundEntry> entries = new List<SoundEntry>();

        Dictionary<string, SoundEntry> _byId;

        public IReadOnlyList<SoundEntry> Entries => entries;

        public SoundEntry Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, SoundEntry>();
                foreach (var e in entries)
                    if (e != null && !string.IsNullOrEmpty(e.id) && !_byId.ContainsKey(e.id)) _byId.Add(e.id, e);
            }
            return _byId.TryGetValue(id, out var entry) ? entry : null;
        }

        void OnValidate() { _byId = null; }
    }

    [Serializable]
    public class SoundEntry
    {
        public string id;
        public AudioClip clip;
        [Tooltip("manifest.csv의 loop. 켜진 소리만 반복한다 (BGM 탐색·추론, 환경음 4개, 시간 경고)")]
        public bool loop;
        [Range(0f, 1f)] public float volume = 1f;
    }
}
