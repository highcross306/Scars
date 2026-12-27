using Scars.Core;
using UnityEngine;

namespace Scars.Data
{
    public enum PhaseKind { Dialogue, Investigation, Hypothesis, Interrogation }

    // 게임 흐름의 한 단계 (의뢰 → 인물 대면 → 현장 조사 → 가설 조립 → 심문)
    [CreateAssetMenu(menuName = "Scars/Phase")]
    public class PhaseData : DataAsset
    {
        [SerializeField] string title;
        public string Title { get => title; internal set => title = value; }
        [SerializeField] PhaseKind kind;
        public PhaseKind Kind { get => kind; internal set => kind = value; }
        [SerializeField] string sceneName;
        public string SceneName { get => sceneName; internal set => sceneName = value; }
        [SerializeField] string startDialogueId;
        public string StartDialogueId { get => startDialogueId; internal set => startDialogueId = value; }
        [Tooltip("단계에 들어올 때 (기본 지급 카드 등)")]
        [SerializeField] GameEffect onEnter = new GameEffect();
        public GameEffect OnEnter { get => onEnter; internal set => onEnter = value; }
        [Tooltip("다음 단계. 조사 단계에서는 서재 문을 눌러 스스로 나갔을 때")]
        [SerializeField] string nextPhaseId;
        public string NextPhaseId { get => nextPhaseId; internal set => nextPhaseId = value; }

        [Header("조사 제한 시간")]
        [Tooltip("초 단위 (7분 = 420). 0이면 제한 없음. 방향 조작이 가능해지는 순간부터 흐른다")]
        [SerializeField] float timeLimitSeconds;
        public float TimeLimitSeconds { get => timeLimitSeconds; internal set => timeLimitSeconds = value; }
        [Tooltip("시간 초과 때 나오는 대화 (타임아웃 연출)")]
        [SerializeField] string timeoutDialogueId;
        public string TimeoutDialogueId { get => timeoutDialogueId; internal set => timeoutDialogueId = value; }
        [Tooltip("시간 초과 대화가 끝나면 바로 들어갈 단계 (가설 조립). 이후 단서는 더 모을 수 없다")]
        [SerializeField] string timeoutPhaseId;
        public string TimeoutPhaseId { get => timeoutPhaseId; internal set => timeoutPhaseId = value; }

        [Header("소리 (사운드 R2 가이드, id는 Audio/SoundIds)")]
        [Tooltip("이 단계의 BGM. 앞 단계와 같으면 재생 위치를 유지하고, 비우면 끈다")]
        [SerializeField] string bgmId;
        public string BgmId { get => bgmId; internal set => bgmId = value; }
        [Tooltip("장소의 환경음. 비우면 끈다 (사무실은 전용 환경음 없음)")]
        [SerializeField] string ambienceId;
        public string AmbienceId { get => ambienceId; internal set => ambienceId = value; }
        [SerializeField] [Range(0f, 1f)] float ambienceVolume = 1f;
        public float AmbienceVolume { get => ambienceVolume; internal set => ambienceVolume = value; }
        [Tooltip("이 단계에서만 비 소리가 들린다 (비 버튼이 켜져 있을 때). 다른 단계에서는 버튼을 켜도 조용하다")]
        [SerializeField] bool rainAudible;
        public bool RainAudible { get => rainAudible; internal set => rainAudible = value; }
        [Tooltip("단계에 들어올 때 한 번 (단계 변경 sfx-sting-phase, 문 이동 sfx-door-open, 게임 시작 sfx-transition-paper)")]
        [SerializeField] string enterSoundId;
        public string EnterSoundId { get => enterSoundId; internal set => enterSoundId = value; }
        [Tooltip("시작 대화의 첫 줄이 화면에 나올 때 한 번 (심문 시작 sfx-sting-interrogation)")]
        [SerializeField] string startDialogueSoundId;
        public string StartDialogueSoundId { get => startDialogueSoundId; internal set => startDialogueSoundId = value; }

        public bool HasTimeLimit => timeLimitSeconds > 0f;
    }
}
