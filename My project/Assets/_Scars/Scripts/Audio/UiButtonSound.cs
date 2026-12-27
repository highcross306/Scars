using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scars.Audio
{
    // 버튼 소리 (UIKit.Button이 붙인다): 커서가 새 항목에 들어올 때 ui_hover, 누르면 ui_confirm
    // 확인음은 AudioManager.PlayFallback이라 같은 클릭에서 전용음(문·감식·심문 등)이 나면 생략된다
    // clickSoundId를 비우면 누를 때 소리를 내지 않는다 (누르는 쪽이 직접 소리를 낼 때)
    public class UiButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        [Tooltip("누를 때 소리 id (비우면 소리 없음)")]
        [SerializeField] string clickSoundId = SoundIds.UiConfirm;

        public string ClickSoundId => clickSoundId;
        Selectable _selectable;

        void Awake()
        {
            _selectable = GetComponent<Selectable>();
            if (_selectable is Button button) button.onClick.AddListener(OnClick);
        }

        void OnClick()
        {
            if (!string.IsNullOrEmpty(clickSoundId)) AudioManager.PlayFallback(clickSoundId);
        }

        // 터치 탭에는 생략 (가이드)
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Input.touchCount > 0) return;
            if (_selectable != null && !_selectable.IsInteractable()) return;
            AudioManager.PlayLight(SoundIds.UiHover);
        }

        // 버튼 하나의 누름 소리를 바꾼다 (null·빈 값 = 소리 없음)
        public static void SetClickSound(Component button, string id)
        {
            if (button == null) return;
            var sound = button.GetComponent<UiButtonSound>();
            if (sound != null) sound.clickSoundId = id;
        }
    }
}
