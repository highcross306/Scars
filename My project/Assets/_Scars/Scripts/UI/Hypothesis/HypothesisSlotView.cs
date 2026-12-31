using Scars.Controls;
using Scars.Data;
using Scars.Hypothesis;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 가설 슬롯 하나 ([행위자] · [수단] · [동기]). 카드를 놓으면 들어가고, 채워진 슬롯을 클릭(좌·우)하면 손패로 돌아간다
    public class HypothesisSlotView : MonoBehaviour, IDropHandler, IPointerClickHandler, IRightClickTarget
    {
        [SerializeField] HypothesisSlot slot;
        [SerializeField] Image background;
        [SerializeField] Image picture;
        [SerializeField] TMP_Text cardLabel;
        [Tooltip("비어 있을 때 보일 글자")]
        [SerializeField] string emptyText = "";

        HypothesisBoardView _board;
        HypothesisBoardSkin _skin;
        Image _glow;

        public HypothesisSlot Slot => slot;

        public void Bind(HypothesisBoardView board, HypothesisBoardSkin skin)
        {
            _board = board;
            _skin = skin;
            if (background != null && skin != null && skin.SlotSprite != null) background.sprite = skin.SlotSprite;
            if (background != null) background.color = skin != null ? skin.SlotColor : background.color;
            BuildGlow();
            SetHighlight(false);
        }

        public void Show(HypothesisCardData card)
        {
            CardVisual.Apply(card, picture, cardLabel);
            // 슬롯에서는 카드 이름이 아니라 문장에 들어갈 표현으로 바뀐다
            if (cardLabel != null) cardLabel.text = card == null ? emptyText : string.IsNullOrEmpty(card.Phrase) ? card.Label : card.Phrase;
        }

        public void SetHighlight(bool on)
        {
            if (_glow != null) _glow.gameObject.SetActive(on);
        }

        // 잡은 카드가 들어갈 수 있을 때 반짝이는 테두리 (슬롯보다 사방 14 크게)
        void BuildGlow()
        {
            _glow = UIKit.Image("Highlight", transform, UIKit.GlowBorder, _skin != null ? _skin.SlotHighlightColor : Color.white);
            _glow.type = Image.Type.Sliced;
            UIKit.Stretch(_glow.rectTransform, -14f, -14f);
            _glow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        void Update()
        {
            if (_glow != null && _glow.gameObject.activeSelf) _glow.canvasRenderer.SetAlpha(0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        public void OnDrop(PointerEventData eventData)
        {
            var card = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<HypothesisCardView>() : null;
            if (card != null) _board.PlaceCard(card.Card, slot);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // 고른 카드가 있으면 좌클릭으로 넣는다. 없으면 좌클릭·우클릭 모두 해제 (UI04: 슬롯 클릭으로 카드 빼기)
            if (eventData.button == PointerEventData.InputButton.Left && _board.PlaceSelected(slot)) return;
            if (eventData.button == PointerEventData.InputButton.Left || eventData.button == PointerEventData.InputButton.Right)
                _board.RemoveCard(slot);
        }
    }
}
