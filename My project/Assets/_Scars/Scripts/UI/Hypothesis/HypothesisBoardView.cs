using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Hypothesis;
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
        }

        public void Open()
        {
            if (_board == null) _board = new HypothesisBoard();
            if (root != null) root.SetActive(true);
            if (useUI04Layout) RefreshEvidence();
            _dirty = true;
        }

        public void Close()
        {
            if (root != null) root.SetActive(false);
        }

        // 클릭: 카드마다 들어갈 슬롯이 정해져 있다
        public void PlaceCard(HypothesisCardData card)
        {
            if (card != null) PlaceCard(card, card.Slot);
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
            foreach (var s in slots) s.SetHighlight(_board != null && _board.CanPlace(card, s.Slot));
        }

        public void EndDrag()
        {
            foreach (var s in slots) s.SetHighlight(false);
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
            _preview = _board.Preview(database != null ? database.All<HypothesisRuleData>() : null, Flow.IsForcedHypothesis);
            if (sentenceText != null) sentenceText.text = _board.BuildDraftSentence();
            if (warningText != null)
                warningText.text = _preview != null && _preview.Kind == HypothesisKind.Contradiction ? _preview.Warning ?? "" : "";
            RedrawSubmit();
        }

        // 조건을 만족한 카드 중 슬롯에 없는 것
        void RedrawHand()
        {
            foreach (var card in _cards) if (card != null) Destroy(card.gameObject);
            _cards.Clear();
            var database = Flow.Database;
            if (database == null || hand == null || cardPrefab == null) return;
            foreach (var card in HypothesisBoard.UnlockedCards(database.All<HypothesisCardData>(), Flow.State))
            {
                if (_board.Get(card.Slot) == card) continue;
                var view = Instantiate(cardPrefab, hand);
                view.Bind(card, this, skin, dragLayer != null ? dragLayer : transform);
                if (useUI04Layout) StyleCard(view);
                _cards.Add(view);
            }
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
