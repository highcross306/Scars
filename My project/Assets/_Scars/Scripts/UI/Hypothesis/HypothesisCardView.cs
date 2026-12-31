using Scars.Data;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 손패의 카드 한 장 (프리팹). 클릭하면 고른 카드가 되어 들어갈 슬롯이 반짝이고(그 슬롯을 클릭하면 들어간다), 끌어서 슬롯에 놓을 수도 있다
    [RequireComponent(typeof(CanvasGroup))]
    public class HypothesisCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] Image background;
        [Tooltip("카드 그림 (HypothesisCardData.image). 그림이 없으면 꺼진다")]
        [SerializeField] Image picture;
        [SerializeField] TMP_Text label;

        HypothesisBoardView _board;
        Transform _dragLayer;

        public HypothesisCardData Card { get; private set; }

        public void Bind(HypothesisCardData card, HypothesisBoardView board, HypothesisBoardSkin skin, Transform dragLayer)
        {
            Card = card;
            _board = board;
            _dragLayer = dragLayer;
            CardVisual.Apply(card, picture, label);
            if (background != null && skin != null)
            {
                if (skin.CardSprite != null) background.sprite = skin.CardSprite;
                background.color = skin.CardColor;
            }
        }

        // 손패의 index번째 자리로 (끌던 중이었으면 제자리로 돌리고 다시 클릭을 받는다)
        public void ShowInHand(Transform hand, int index)
        {
            GetComponent<CanvasGroup>().blocksRaycasts = true;
            if (transform.parent != hand) transform.SetParent(hand, false);
            transform.SetSiblingIndex(index);
            gameObject.SetActive(true);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _board.SelectCard(Card);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            // 슬롯이 놓기(OnDrop)를 받도록 카드는 레이캐스트에서 빠진다
            GetComponent<CanvasGroup>().blocksRaycasts = false;
            transform.SetParent(_dragLayer, true);
            transform.SetAsLastSibling();
            _board.BeginDrag(Card);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) transform.position = eventData.position;
        }

        // 손패는 창이 다시 그린다 (슬롯에 놓지 못했으면 제자리로)
        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _board.EndDrag();
        }
    }

    // 카드 그림·글자 채우기 (손패 카드와 슬롯이 같이 쓴다)
    static class CardVisual
    {
        public static void Apply(HypothesisCardData card, Image picture, TMP_Text label)
        {
            if (picture != null)
            {
                picture.sprite = card != null ? card.Image : null;
                picture.enabled = picture.sprite != null;
            }
            if (label != null) label.text = card != null ? card.Label : "";
        }
    }
}
