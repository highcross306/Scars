namespace Scars.Audio
{
    // 코드에서 부르는 소리 id (사운드 R2 가이드 기준). 파일명은 가이드 그대로 두고 id만 kebab으로 쓴다
    // 대응: 파일명의 밑줄을 하이픈으로, BGM은 bgm-, 환경음은 amb-, 나머지는 sfx- (docs/05_사운드_배치.md)
    public static class SoundIds
    {
        // BGM
        public const string BgmExplore = "bgm-explore";
        public const string BgmDeduction = "bgm-deduction";
        public const string BgmEnding = "bgm-ending";

        // 환경음
        public const string AmbCorridor = "amb-corridor";
        public const string AmbStudyRoom = "amb-study-room";
        public const string AmbFireplace = "amb-fireplace";
        public const string AmbWindowRain = "amb-window-rain";

        // UI
        public const string UiHover = "sfx-ui-hover";
        public const string UiConfirm = "sfx-ui-confirm";
        public const string UiCancel = "sfx-ui-cancel";
        public const string UiError = "sfx-ui-error";
        public const string UiWindowOpen = "sfx-ui-window-open";
        public const string UiWindowClose = "sfx-ui-window-close";
        public const string UiTabSwitch = "sfx-ui-tab-switch";
        public const string UiRecordStamp = "sfx-ui-record-stamp";
        public const string UiLink = "sfx-ui-link";
        public const string DialogueBlip = "sfx-dialogue-blip";
        public const string StingClueFound = "sfx-sting-clue-found";
        public const string StingInspectDone = "sfx-sting-inspect-done";

        // 단서 감식
        public const string VialGlass = "sfx-vial-glass";
        public const string VialSpray = "sfx-vial-spray";
        public const string VialPrint = "sfx-vial-print";
        public const string WirePluck = "sfx-wire-pluck";
        public const string WireDrag = "sfx-wire-drag";
        public const string WireScrape = "sfx-wire-scrape";
        public const string WireRelease = "sfx-wire-release";
        public const string HandBrush = "sfx-hand-brush";
        public const string HandSting = "sfx-hand-sting";
        public const string SafeDial = "sfx-safe-dial";
        public const string SafeOil = "sfx-safe-oil";
        public const string WillPaper = "sfx-will-paper";
        public const string WillWax = "sfx-will-wax";
        public const string LetterDrawer = "sfx-letter-drawer";
        public const string LetterDrawer1 = "sfx-letter-drawer-1";
        public const string LetterDrawer2 = "sfx-letter-drawer-2";
        public const string LetterDrawer3 = "sfx-letter-drawer-3";
        public const string LetterSwitch = "sfx-letter-switch";
        public const string LetterPull = "sfx-letter-pull";

        // 이동·단계·심문·시간
        public const string DoorOpen = "sfx-door-open";
        public const string TransitionPaper = "sfx-transition-paper";
        public const string StingPhase = "sfx-sting-phase";
        public const string StingReveal = "sfx-sting-reveal";
        public const string StingInterrogation = "sfx-sting-interrogation";
        public const string EvidencePresent = "sfx-evidence-present";
        public const string QuizCorrect = "sfx-quiz-correct";
        public const string QuizWrong = "sfx-quiz-wrong";
        public const string TimeoutTick = "sfx-timeout-tick";
        public const string StingTimeout = "sfx-sting-timeout";

        // 서랍 분리형 세 번의 입력 (첫째·둘째·셋째)
        public static readonly string[] LetterDrawerSplit = { LetterDrawer1, LetterDrawer2, LetterDrawer3 };
    }
}
