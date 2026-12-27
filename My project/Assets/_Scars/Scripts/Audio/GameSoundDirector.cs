using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.UI;
using UnityEngine;

namespace Scars.Audio
{
    // 게임 진행(GameFlow) 이벤트 → 소리 (AudioManager가 자기 오브젝트에 붙인다)
    // 단계: PhaseData의 소리 칸 (BGM·환경음·들어올 때 소리·시작 대화 소리) / 시간 경고·시간초과 / 엔딩 / 수첩·인물 일지 창
    public class GameSoundDirector : MonoBehaviour
    {
        // 시간초과 종료음(3초)의 잔향이 끝난 뒤 추론곡을 시작한다
        const float AfterTimeoutBgmDelay = 3f;

        GameFlow _flow;
        FlowBinding _binding;
        string _pendingDialogueSound;
        bool _timedOutBeforePhase;

        void Awake() { _binding = new FlowBinding(Attach, Detach); }

        void OnEnable() { _binding.Enable(); }

        void OnDisable() { _binding.Disable(); }

        void Attach(GameFlow flow)
        {
            _flow = flow;
            _flow.PhaseChanged += OnPhaseChanged;
            _flow.TimedOut += OnTimedOut;
            _flow.EndingReached += OnEndingReached;
            _flow.Screens.Opened += OnScreenOpened;
            _flow.Screens.Closed += OnScreenClosed;
            // 타이틀이 Start에서 바로 새 게임을 시작하면 첫 단계 알림이 이미 지나갔다
            if (_flow.CurrentPhase != null) OnPhaseChanged(_flow.CurrentPhase);
        }

        void Detach(GameFlow flow)
        {
            flow.PhaseChanged -= OnPhaseChanged;
            flow.TimedOut -= OnTimedOut;
            flow.EndingReached -= OnEndingReached;
            flow.Screens.Opened -= OnScreenOpened;
            flow.Screens.Closed -= OnScreenClosed;
            _flow = null;
            AudioManager.RainAllowed = false;
        }

        // 시계 경고는 남은 시간이 매 프레임 바뀌어서, 시작 대화 소리는 장소 전환(페이드)이 끝나는 순간을 기다려서 매 프레임 본다
        void Update()
        {
            if (_flow == null) return;
            UpdateTick();
            // 시작 대화의 첫 줄이 화면에 나오는 순간 (장소 전환이 끝난 뒤): 심문 시작
            if (_pendingDialogueSound != null && !ScreenFader.IsFading && _flow.Dialogue != null)
            {
                AudioManager.Play(_pendingDialogueSound);
                _pendingDialogueSound = null;
            }
        }

        // 남은 10초부터 시계 경고. 대화·수첩 등으로 시간이 멈추면 같이 멈추고, 나가거나 시간이 다 되면 바로 끈다
        void UpdateTick()
        {
            var timer = _flow.Timer;
            bool running = timer != null && !_flow.IsEnded && !_flow.IsTimedOut
                && timer.IsStarted && !timer.IsStopped && !timer.IsExpired && timer.IsFinalSeconds;
            AudioManager.SetTick(running, running && timer.IsPaused);
        }

        void OnPhaseChanged(PhaseData phase)
        {
            if (phase == null) return;
            bool afterTimeout = _timedOutBeforePhase;
            _timedOutBeforePhase = false;
            AudioManager.SetTick(false, false);
            AudioManager.SetAmbienceLayer(null);
            // 시간초과로 들어온 가설 단계: 종료음이 이미 났으므로 단계 소리는 생략, 추론곡은 잔향 뒤에
            if (!afterTimeout) AudioManager.Play(phase.EnterSoundId);
            AudioManager.PlayBgm(phase.BgmId, afterTimeout ? AfterTimeoutBgmDelay : 0f);
            AudioManager.SetAmbience(phase.AmbienceId, phase.AmbienceVolume);
            AudioManager.RainAllowed = phase.RainAudible;
            _pendingDialogueSound = string.IsNullOrEmpty(phase.StartDialogueSoundId) ? null : phase.StartDialogueSoundId;
        }

        void OnTimedOut()
        {
            AudioManager.SetTick(false, false);
            AudioManager.Play(SoundIds.StingTimeout);
            _timedOutBeforePhase = true;
        }

        void OnEndingReached(string endingId)
        {
            _pendingDialogueSound = null;
            AudioManager.RainAllowed = false;
            AudioManager.StopScene();
            AudioManager.PlayBgm(SoundIds.BgmEnding);
        }

        // 수첩·인물 일지: 펼칠 때 열림음, 완전히 닫을 때 닫힘음, 둘 사이를 오가면 탭 전환음
        // 닫힘음은 일반 확인음처럼 다룬다: 단계가 바뀌며 모두 닫힐 때는 같은 프레임의 단계 소리가 대신 난다
        void OnScreenOpened(IScreen screen)
        {
            if (!IsRecordWindow(screen)) return;
            // 같은 입력에서 더 구체적인 소리(단서 발견 등)가 나면 생략
            AudioManager.PlayFallback(OtherRecordWindowOpen(screen) ? SoundIds.UiTabSwitch : SoundIds.UiWindowOpen, 1);
        }

        void OnScreenClosed(IScreen screen)
        {
            if (!IsRecordWindow(screen)) return;
            AudioManager.PlayFallback(OtherRecordWindowOpen(screen) ? SoundIds.UiTabSwitch : SoundIds.UiWindowClose, 1);
        }

        static bool IsRecordWindow(IScreen screen) { return screen is NotebookView || screen is CharacterJournalView; }

        bool OtherRecordWindowOpen(IScreen screen)
        {
            var top = _flow.Screens;
            foreach (var other in FindObjectsOfType<MonoBehaviour>())
                if (other is IScreen s && s != screen && IsRecordWindow(s) && top.Contains(s)) return true;
            return false;
        }
    }
}
