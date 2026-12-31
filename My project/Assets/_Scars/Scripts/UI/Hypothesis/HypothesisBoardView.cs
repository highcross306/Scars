using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Hypothesis;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 가설 조립창 (프리팹 Prefabs/UI/HypothesisBoard). 판정·문장은 HypothesisBoard가 하고, 여기서는 그리기와 입력만 한다
    // 이 오브젝트는 켜 둔 채로 두고 root(창 그림)만 켜고 끈다 — 창이 닫혀 있어도 가설 단계 진입을 알아채야 해서
    // 그림·색·버튼 글자는 skin 에셋, 배치·크기는 프리팹에서 바꾼다
    public partial class HypothesisBoardView : MonoBehaviour, IScreen
    {
        [SerializeField] GameObject root;
        [SerializeField] HypothesisBoardSkin skin;
        [Tooltip("[행위자] · [수단] · [동기] (순서 상관없음, 각 슬롯의 Slot 값으로 찾는다)")]
        [SerializeField] HypothesisSlotView[] slots = new HypothesisSlotView[0];
        [Tooltip("손패 카드가 놓일 곳 (Layout Group)")]
        [SerializeField] Transform hand;
        [SerializeField] HypothesisCardView cardPrefab;
        [Tooltip("끄는 동안 카드가 올라갈 곳 (손패 Layout 밖)")]
        [SerializeField] Transform dragLayer;
        [SerializeField] TMP_Text sentenceText;
        [SerializeField] TMP_Text warningText;
        [SerializeField] Button submitButton;
        [SerializeField] Image submitImage;
        [SerializeField] TMP_Text submitLabel;
        [Tooltip("UI04 디자인 배치(왼쪽 증거 카드 목록 · 증거 상세 · 오른쪽 조립판)를 코드로 입힌다. 끄면 프리팹 배치 그대로")]
        [SerializeField] bool useUI04Layout = true;

        readonly List<HypothesisCardView> _cards = new List<HypothesisCardView>();
        HypothesisBoard _board;
        HypothesisResult _preview;
        bool _dirty;
        Button _reopen;
        // 클릭으로 고른 카드 (들어갈 슬롯이 반짝인다)
        HypothesisCardData _selected;
        // [행위자]–[수단], [수단]–[동기] 사이 (UI04 배치에서 만든다)
        readonly HypothesisLinkView[] _links = new HypothesisLinkView[2];

        // 시간 초과 뒤 강제 가설 단계에서는 닫을 수 없다
        public bool CanClose => Flow == null || !Flow.IsForcedHypothesis;

        public string PauseReason => "hypothesis";

        static GameFlow Flow => GameSession.Flow;

        FlowBinding _binding;

        void Awake()
        {
            foreach (var s in slots) s.Bind(this, skin);
            if (submitButton != null) submitButton.onClick.AddListener(Submit);
            if (useUI04Layout) ApplyUI04Layout();
            BuildReopenButton();
            if (root != null) root.SetActive(false);
        }

        // 화면이 닫혀 있어도 단계 변경은 들어야 해서 처음과 끝에 붙고 뗀다 (게임이 늦게 생겨도 FlowBinding이 따라간다)
        void Start()
        {
            _binding = new FlowBinding(
                flow =>
                {
                    flow.PhaseChanged += OnPhaseChanged;
                    if (flow.CurrentPhase != null) OnPhaseChanged(flow.CurrentPhase);
                },
                flow => flow.PhaseChanged -= OnPhaseChanged);
            _binding.Enable();
        }

        void OnDestroy()
        {
            _binding?.Disable();
        }

        // 가설 단계에 들어오면 새 조립판으로 연다
        void OnPhaseChanged(PhaseData phase)
        {
            _board = null;
            if (phase.Kind == PhaseKind.Hypothesis) Flow.Screens.Push(this);
            RefreshReopenButton();
        }

        public void Open()
        {
            if (_board == null) _board = new HypothesisBoard();
            if (root != null) root.SetActive(true);
            if (useUI04Layout) RefreshEvidence();
            _dirty = true;
            RefreshReopenButton();
        }

        public void Close()
        {
            // 카드를 끄는 중에 닫히면 놓기 알림이 오지 않는다
            Deselect();
            if (root != null) root.SetActive(false);
            RefreshReopenButton();
        }

        // 가설 단계에서 창을 닫으면 화면에 아무것도 남지 않아, 다시 여는 버튼을 보여 준다
        void BuildReopenButton()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            _reopen = UIKit.Button("ReopenBoard", canvas.rootCanvas.transform, "가설 보드 열기  (Tab)", () => Flow?.Screens.Push(this), 22);
            UIKit.Anchor((RectTransform)_reopen.transform, 0.4f, 0.08f, 0.6f, 0.14f);
            _reopen.gameObject.SetActive(false);
        }

        void RefreshReopenButton()
        {
            if (_reopen == null) return;
            var flow = Flow;
            bool closed = root != null && !root.activeSelf;
            _reopen.gameObject.SetActive(closed && flow != null && flow.CurrentPhase != null && flow.CurrentPhase.Kind == PhaseKind.Hypothesis);
        }

        // 손패 카드 클릭: 고르고 들어갈 슬롯을 반짝인다. 고른 카드를 다시 클릭하면 취소
        public void SelectCard(HypothesisCardData card)
        {
            bool again = _selected == card;
            Deselect();
            if (again || _board == null || card == null) return;
            _selected = card;
            HighlightFor(card);
        }

        // 고른 카드를 이 슬롯에 넣는다. 고른 카드가 없으면 false
        public bool PlaceSelected(HypothesisSlot slot)
        {
            if (_selected == null) return false;
            var card = _selected;
            if (_board != null && _board.CanPlace(card, slot)) Deselect();   // 맞지 않는 슬롯이면 고른 채로 둔다
            PlaceCard(card, slot);
            return true;
        }

        void Deselect()
        {
            _selected = null;
            foreach (var s in slots) s.SetHighlight(false);
        }

        void HighlightFor(HypothesisCardData card)
        {
            foreach (var s in slots) s.SetHighlight(_board != null && _board.CanPlace(card, s.Slot));
        }

        // 같은 슬롯에 있던 카드는 손패로 돌아간다
        public void PlaceCard(HypothesisCardData card, HypothesisSlot slot)
        {
            if (_board == null || card == null) return;
            if (_board.Place(card, slot, out _))
            {
                _dirty = true;
                Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiLink);
            }
            else Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiError);
        }

        public void RemoveCard(HypothesisSlot slot)
        {
            if (_board != null && _board.Remove(slot) != null)
            {
                _dirty = true;
                // 연결 해제: 같은 소리를 낮게
                Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiLink, 0.8f);
            }
        }

        // 잡은 카드가 들어갈 수 있는 슬롯만 하이라이트
        public void BeginDrag(HypothesisCardData card)
        {
            Deselect();
            HighlightFor(card);
        }

        public void EndDrag()
        {
            Deselect();
            _dirty = true;
            // 슬롯에 놓지 못하고 손패로 돌아감 (놓았으면 같은 프레임의 연결음이 대신한다)
            Scars.Audio.AudioManager.PlayFallback(Scars.Audio.SoundIds.UiCancel);
        }

        // 놓기(OnDrop) 처리 중에 카드 오브젝트를 지우지 않도록, 다시 그리기는 프레임 끝에 한 번
        void LateUpdate()
        {
            if (!_dirty || _board == null || Flow == null) return;
            _dirty = false;
            Redraw();
        }

        void Redraw()
        {
            foreach (var s in slots) s.Show(_board.Get(s.Slot));
            RedrawHand();

            var database = Flow.Database;
            var rules = database != null ? database.All<HypothesisRuleData>() : null;
            _preview = _board.Preview(rules, Flow.IsForcedHypothesis);
            RedrawLinks(rules);
            // 세 칸이 다 차면 제출될 문장이 따옴표 안에 굵게 나온다
            bool done = _board.IsComplete && _preview != null;
            if (sentenceText != null)
            {
                sentenceText.text = done ? "“" + _preview.Sentence + "”" : _board.BuildDraftSentence();
                if (useUI04Layout) sentenceText.font = done ? ScarsArt.Bold : ScarsArt.Regular;
            }
            if (warningText != null)
                warningText.text = _preview != null && _preview.Kind == HypothesisKind.Contradiction ? _preview.Warning ?? "" : "";
            RedrawSubmit();
        }

        // 세 칸이 다 차면: 정합 = 모두 황금 실선, 모순 = 서로 맞지 않는 두 슬롯 사이만 붉은 점선 + [?]
        void RedrawLinks(IEnumerable<HypothesisRuleData> rules)
        {
            for (int i = 0; i < _links.Length; i++)
            {
                if (_links[i] == null) continue;
                var link = HypothesisLinkView.Link.None;
                if (_board.IsComplete && _preview != null)
                {
                    if (_preview.Kind == HypothesisKind.Consistent) link = HypothesisLinkView.Link.Consistent;
                    else if (!_board.Agree(rules, (HypothesisSlot)i, (HypothesisSlot)(i + 1))) link = HypothesisLinkView.Link.Broken;
                }
                _links[i].Show(link);
            }
        }

        // 조건을 만족한 카드 중 슬롯에 없는 것. 카드 오브젝트는 한 번 만들어 두고 켜고 끈다
        void RedrawHand()
        {
            var database = Flow.Database;
            if (database == null || hand == null || cardPrefab == null) return;
            foreach (var view in _cards) view.gameObject.SetActive(false);
            int index = 0;
            foreach (var card in HypothesisBoard.UnlockedCards(database.All<HypothesisCardData>(), Flow.State))
            {
                if (_board.Get(card.Slot) == card) continue;
                CardOf(card).ShowInHand(hand, index++);
            }
            // 끌다 놓은 카드도 제자리로
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)hand);
        }

        HypothesisCardView CardOf(HypothesisCardData card)
        {
            foreach (var made in _cards) if (made.Card == card) return made;
            var view = Instantiate(cardPrefab, hand);
            view.Bind(card, this, skin, dragLayer != null ? dragLayer : transform);
            if (useUI04Layout) StyleCard(view);
            _cards.Add(view);
            return view;
        }

        // 정합 = 황금 [가설 확정], 모순 = 붉은 [밀어붙이기], 시간 초과 뒤 빈 칸 = [이대로 제출]. 제출할 수 없으면 숨긴다
        void RedrawSubmit()
        {
            if (submitButton == null) return;
            submitButton.gameObject.SetActive(_preview != null);
            if (_preview == null || skin == null) return;
            bool consistent = _preview.Kind == HypothesisKind.Consistent;
            if (submitImage != null)
            {
                var sprite = consistent ? skin.ConfirmSprite : skin.PushSprite;
                if (sprite != null) submitImage.sprite = sprite;
                submitImage.color = consistent ? skin.ConfirmColor : skin.PushColor;
            }
            if (submitLabel != null)
                submitLabel.text = _preview.Incomplete ? skin.IncompleteText : consistent ? skin.ConfirmText : skin.PushText;
        }

        void Submit()
        {
            var flow = Flow;
            if (_preview == null || flow == null) return;
            // 단계가 넘어가면 그 단계의 진입음이 대신한다
            Scars.Audio.AudioManager.PlayFallback(Scars.Audio.SoundIds.UiConfirm);
            flow.ConfirmHypothesis(_preview);
        }
    }
}
