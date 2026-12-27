using UnityEngine;

namespace Scars.UI.Kit
{
    // 화면 코드가 그림·글꼴을 받는 곳. 실제 그림은 테마 에셋(Resources/ScarsTheme, 인스펙터에서 바꿔 끼움)에 있다
    // 공식 에셋(드라이브 08_공식_에셋_CURRENT_20261104) 원본은 Assets/_Scars/Art/Official, 보조 그림은 Art/UIPackage
    // 칸이 비어 있으면 null (그림 없이 색만 쓴다)
    public static class ScarsArt
    {
        static ScarsTheme _theme;
        static bool _warned;
        static Font _builtin;

        public static ScarsTheme Theme
        {
            get
            {
                if (_theme != null) return _theme;
                _theme = Resources.Load<ScarsTheme>(ScarsTheme.ResourcePath);
                if (_theme == null && !_warned)
                {
                    _warned = true;
                    Debug.LogWarning($"[Scars] UI 테마를 찾지 못했다: Resources/{ScarsTheme.ResourcePath} (그림 없이 색만, 기본 글꼴)");
                }
                return _theme;
            }
        }

        public static Sprite StudyBackground => Theme != null ? Theme.StudyBackground : null;
        public static Sprite PanelDark => Theme != null ? Theme.PanelDark : null;
        public static Sprite PanelPaper => Theme != null ? Theme.PanelPaper : null;
        public static Sprite HudBar => Theme != null ? Theme.HudBar : null;
        public static Sprite ButtonNormal => Theme != null ? Theme.ButtonNormal : null;
        public static Sprite ButtonHover => Theme != null ? Theme.ButtonHover : null;
        public static Sprite ButtonPressed => Theme != null ? Theme.ButtonPressed : null;
        public static Sprite ButtonDisabled => Theme != null ? Theme.ButtonDisabled : null;
        public static Sprite ButtonDanger => Theme != null ? Theme.ButtonDanger : null;
        public static Sprite TimerNormal => Theme != null ? Theme.TimerNormal : null;
        public static Sprite TimerWarning => Theme != null ? Theme.TimerWarning : null;
        public static Sprite TimerDanger => Theme != null ? Theme.TimerDanger : null;
        public static Sprite IconJournal => Theme != null ? Theme.IconJournal : null;
        public static Sprite IconClose => Theme != null ? Theme.IconClose : null;
        public static Sprite IconBack => Theme != null ? Theme.IconBack : null;
        public static Sprite IconPause => Theme != null ? Theme.IconPause : null;
        public static Sprite IconAudio => Theme != null ? Theme.IconAudio : null;
        public static Sprite IconRain => Theme != null ? Theme.IconRain : null;
        public static Sprite FocusRing => Theme != null ? Theme.FocusRing : null;
        public static Sprite HintRing => Theme != null ? Theme.HintRing : null;
        public static Sprite DialHandle => Theme != null ? Theme.DialHandle : null;

        public static Font Regular => Theme != null && Theme.RegularFont != null ? Theme.RegularFont : Builtin;
        public static Font Bold => Theme != null && Theme.BoldFont != null ? Theme.BoldFont : Builtin;

        static Font Builtin => _builtin != null ? _builtin : _builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    // 승인된 서재 배경의 색: 차콜 · 버건디 · 청동/금색 · 양피지 (UI 기준 문서 SCARS_UI_BASELINE_20261104)
    public static class ScarsPalette
    {
        public static readonly Color Parchment = new Color32(228, 210, 177, 255);
        public static readonly Color Gold = new Color32(217, 182, 118, 255);
        public static readonly Color Shadow = new Color32(18, 14, 18, 240);
        public static readonly Color Charcoal = new Color32(32, 26, 28, 255);
        public static readonly Color Burgundy = new Color32(110, 34, 38, 255);
        public static readonly Color Ink = new Color32(52, 36, 28, 255);
        public static readonly Color InkFaint = new Color32(110, 88, 66, 255);
        public static readonly Color Danger = new Color32(214, 96, 88, 255);
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.62f);
    }
}
