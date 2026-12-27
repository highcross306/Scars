using TMPro;
using UnityEngine;

namespace Scars.UI.Kit
{
    // 코드로 만드는 화면(UIKit)이 쓰는 그림·글꼴 묶음. 인스펙터에서 그림을 바꿔 끼운다
    // 게임은 Resources/ScarsTheme 하나만 찾는다 (ScarsArt). 그림 파일 자체는 Assets/_Scars/Art/ 아래에 있다
    [CreateAssetMenu(menuName = "Scars/UI Theme")]
    public class ScarsTheme : ScriptableObject
    {
        public const string ResourcePath = "ScarsTheme";

        [Header("서재 배경 (대화 배경은 DialogueData.background에 그림을 직접 넣는다)")]
        [SerializeField] Sprite studyBackground;

        [Header("패널·버튼 (9-slice 테두리는 그림의 .meta에 들어 있다)")]
        [SerializeField] Sprite panelDark;
        [SerializeField] Sprite panelPaper;
        [SerializeField] Sprite hudBar;
        [SerializeField] Sprite buttonNormal;
        [SerializeField] Sprite buttonHover;
        [SerializeField] Sprite buttonPressed;
        [SerializeField] Sprite buttonDisabled;
        [SerializeField] Sprite buttonDanger;

        [Header("회중시계 3단계")]
        [SerializeField] Sprite timerNormal;
        [SerializeField] Sprite timerWarning;
        [SerializeField] Sprite timerDanger;

        [Header("버튼 아이콘 (UIKit.AddIcon). 비 아이콘은 공식 아이콘과 같은 선 굵기·금색으로 그린 임시 그림")]
        [SerializeField] Sprite iconJournal;
        [SerializeField] Sprite iconClose;
        [SerializeField] Sprite iconBack;
        [SerializeField] Sprite iconPause;
        [SerializeField] Sprite iconAudio;
        [SerializeField] Sprite iconRain;

        [Header("UI01 · UI02 패키지 보조 그림")]
        [SerializeField] Sprite focusRing;
        [SerializeField] Sprite hintRing;
        [SerializeField] Sprite dialHandle;

        [Header("글꼴 (나눔명조, OFL). 비우면 Unity 기본 글꼴")]
        [SerializeField] TMP_FontAsset regularFont;
        [SerializeField] TMP_FontAsset boldFont;

        public Sprite StudyBackground => studyBackground;
        public Sprite PanelDark => panelDark;
        public Sprite PanelPaper => panelPaper;
        public Sprite HudBar => hudBar;
        public Sprite ButtonNormal => buttonNormal;
        public Sprite ButtonHover => buttonHover;
        public Sprite ButtonPressed => buttonPressed;
        public Sprite ButtonDisabled => buttonDisabled;
        public Sprite ButtonDanger => buttonDanger;
        public Sprite TimerNormal => timerNormal;
        public Sprite TimerWarning => timerWarning;
        public Sprite TimerDanger => timerDanger;
        public Sprite IconJournal => iconJournal;
        public Sprite IconClose => iconClose;
        public Sprite IconBack => iconBack;
        public Sprite IconPause => iconPause;
        public Sprite IconAudio => iconAudio;
        public Sprite IconRain => iconRain;
        public Sprite FocusRing => focusRing;
        public Sprite HintRing => hintRing;
        public Sprite DialHandle => dialHandle;
        public TMP_FontAsset RegularFont => regularFont;
        public TMP_FontAsset BoldFont => boldFont;
    }
}
