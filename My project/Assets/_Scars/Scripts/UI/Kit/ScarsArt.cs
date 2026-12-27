using System.Collections.Generic;
using UnityEngine;

namespace Scars.UI.Kit
{
    // 공식 에셋(드라이브 08_공식_에셋_CURRENT_20261104)과 한글 글꼴을 Resources에서 찾는다
    // 그림은 Assets/_Scars/Resources/Official/…, UI 패키지에서 가져온 보조 그림은 Resources/UIPackage/…
    public static class ScarsArt
    {
        // 서재 배경 (대화 배경은 DialogueData.background에 그림을 직접 넣는다)
        public const string StudyBackground = "Official/Backgrounds/BG_Study_Approved_Current";

        // 패널·버튼 (9-slice 테두리는 .meta에 들어 있다)
        public const string PanelDark = "Official/UI/UI_Panel_Dark";
        public const string PanelPaper = "Official/UI/UI_Panel_Paper";
        public const string HudBar = "Official/UI/UI_HUD_Bar";
        public const string ButtonNormal = "Official/UI/UI_Button_Normal";
        public const string ButtonHover = "Official/UI/UI_Button_Hover";
        public const string ButtonPressed = "Official/UI/UI_Button_Pressed";
        public const string ButtonDisabled = "Official/UI/UI_Button_Disabled";
        public const string ButtonDanger = "Official/UI/UI_Button_Danger";

        // 회중시계 3단계
        public const string TimerNormal = "Official/UI/UI_Timer_Normal";
        public const string TimerWarning = "Official/UI/UI_Timer_Warning";
        public const string TimerDanger = "Official/UI/UI_Timer_Danger";

        // 버튼 아이콘 (UIKit.AddIcon)
        public const string IconJournal = "Official/UI/ICO_Journal";
        public const string IconClose = "Official/UI/ICO_Close";
        public const string IconBack = "Official/UI/ICO_Back";
        public const string IconPause = "Official/UI/ICO_Pause";
        public const string IconAudio = "Official/UI/ICO_Audio";
        // 비 소리 테스트 버튼 (공식 아이콘과 같은 선 굵기·금색으로 그린 임시 아이콘)
        public const string IconRain = "Generated/ICO_Rain";

        public const string FxFingerprint = "Official/Effects/FX_Fingerprint";
        public const string FxComparisonWire = "Official/UI/FX_ComparisonWire";
        public const string FxAngleMatch = "Official/UI/FX_AngleMatch";

        // UI01 · UI02 패키지 보조 그림
        public const string FocusRing = "UIPackage/UI_FocusRing";
        public const string HintRing = "UIPackage/UI_HintRing";
        public const string DialHandle = "UIPackage/UI_Dial_Handle";

        const string RegularFontPath = "Fonts/NanumMyeongjo-Regular";
        const string BoldFontPath = "Fonts/NanumMyeongjo-Bold";

        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static Font _regular;
        static Font _bold;

        // 없으면 null (그림 없이 색만 쓴다)
        public static Sprite Sprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (Sprites.TryGetValue(path, out var cached) && cached != null) return cached;
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[Scars] 그림을 찾지 못했다: Resources/{path}");
            Sprites[path] = sprite;
            return sprite;
        }

        public static Font Regular => _regular != null ? _regular : _regular = LoadFont(RegularFontPath);
        public static Font Bold => _bold != null ? _bold : _bold = LoadFont(BoldFontPath);

        static Font LoadFont(string path)
        {
            var font = Resources.Load<Font>(path);
            if (font != null) return font;
            Debug.LogWarning($"[Scars] 글꼴을 찾지 못했다: Resources/{path} (기본 글꼴 사용)");
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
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
