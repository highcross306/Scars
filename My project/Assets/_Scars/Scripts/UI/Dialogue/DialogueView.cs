using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Dialogue;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 대화창 (프리팹 Prefabs/UI/DialogueView). 진행 규칙은 DialogueRunner가 하고, 여기서는 그리기와 입력만 한다
    // 이 오브젝트는 켜 둔 채로 두고 root만 켜고 끈다. 대화 중 조사 시간 멈춤은 GameFlow가 한다 (IScreen 아님)
    // 그림·색·고정 글자는 skin 에셋, 배치·크기는 프리팹, 인물 이름·초상화는 CharacterProfileData에서 바꾼다
    public partial class DialogueView : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] DialogueSkin skin;

        [Header("대사")]
        [SerializeField] Image box;
        [SerializeField] GameObject namePlate;
        [SerializeField] Image nameBackground;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text lineText;
        [SerializeField] TMP_Text nextMarker;
        [Tooltip("화자 초상화 (CharacterProfileData.portrait). 없으면 꺼진다")]
        [SerializeField] Image portrait;
        [Tooltip("화면 아무 곳 클릭 = 다음 대사 (선택지가 없을 때)")]
        [SerializeField] Button advanceArea;

        [Header("선택지")]
        [SerializeField] Transform choiceList;
        [SerializeField] LabelButton choicePrefab;

        [Header("증거 제시")]
        [SerializeField] GameObject evidencePanel;
        [SerializeField] TMP_Text evidenceTitle;
        [SerializeField] Transform evidenceList;
        [SerializeField] LabelButton evidencePrefab;
        [SerializeField] LabelButton presentButton;
        [SerializeField] LabelButton cancelButton;
        [SerializeField] TMP_Text evidenceMessage;

        [Tooltip("공식 UI 그림·한글 글꼴로 꾸미고 초상화를 대사 상자 뒤로 내린다. 끄면 프리팹 그대로")]
        [SerializeField] bool useKitStyle = true;

        readonly List<LabelButton> _choices = new List<LabelButton>();
        readonly Dictionary<string, LabelButton> _evidence = new Dictionary<string, LabelButton>();
        readonly HashSet<string> _selected = new HashSet<string>();
        DialogueRunner _runner;
        bool _dirty;
        // 지금 화면에 그려 둔 대사 (화면 전환이 밝아져도 되는지 확인할 때 쓴다)
        DialogueNode _shownNode;
        // 플레이어가 대사를 넘겨서 바뀐 대사인지 (넘김음)
        bool _advanced;
        System.Func<bool> _readyCheck;

        static GameFlow Flow => GameSession.Flow;

        FlowBinding _binding;
        EvidenceScreen _evidenceScreen;
        bool _presented;
        Coroutine _verdictSound;

        void Awake()
        {
            if (skin == null) skin = ScriptableObject.CreateInstance<DialogueSkin>();
            if (advanceArea != null) advanceArea.onClick.AddListener(Advance);
            if (presentButton != null) presentButton.Bind(skin.PresentText, null, skin.EvidenceSelectedColor, Present);
            if (cancelButton != null) cancelButton.Bind(skin.CancelText, null, skin.ChoiceColor, CancelEvidence);
            if (box != null)
            {
                if (skin.BoxSprite != null) box.sprite = skin.BoxSprite;
                box.color = skin.BoxColor;
            }
            if (nameBackground != null)
            {
                if (skin.NameSprite != null) nameBackground.sprite = skin.NameSprite;
                nameBackground.color = skin.NameColor;
            }
            if (useKitStyle) ApplyKitStyle();
            if (root != null) root.SetActive(false);
            _readyCheck = IsShowingCurrent;
            ScreenFader.ReadyChecks.Add(_readyCheck);
        }

        // 화면 전환: 진행 중인 대화가 있으면 그 대사를 그려 둔 뒤에야 밝아진다
        bool IsShowingCurrent()
        {
            var flow = Flow;
            if (flow == null || flow.Dialogue == null || flow.Dialogue.Current == null) return true;
            return !_dirty && _runner == flow.Dialogue && _shownNode == flow.Dialogue.Current;
        }

        // 씬이 바뀌는 단계의 시작 대화는 이 씬이 로드되기 전에 시작된다 → 처음에 지금 대화를 읽는다
        // 화면이 닫혀 있어도 대화 시작은 들어야 해서 켜고 끌 때가 아니라 처음과 끝에 붙고 뗀다 (게임이 늦게 생겨도 FlowBinding이 따라간다)
        void Start()
        {
            _binding = new FlowBinding(
                flow =>
                {
                    flow.DialogueStarted += OnDialogueStarted;
                    if (flow.Dialogue != null) OnDialogueStarted(flow.Dialogue);
                },
                flow => flow.DialogueStarted -= OnDialogueStarted);
            _binding.Enable();
        }

        void OnDestroy()
        {
            ScreenFader.ReadyChecks.Remove(_readyCheck);
            CloseEvidence();
            _binding?.Disable();
        }

        // 증거 제시 창도 다른 팝업처럼 ScreenStack에 쌓는다: 우클릭으로 닫히고, 위에 연 메뉴가 먼저 닫힌다
        sealed class EvidenceScreen : IScreen
        {
            readonly DialogueView _view;
            public EvidenceScreen(DialogueView view) { _view = view; }
            public bool CanClose => true;
            public string PauseReason => null;   // 대화 중이라 조사 시간은 이미 멈춰 있다
            public void Open() { _view.evidencePanel.SetActive(true); }
            public void Close() { _view.OnEvidenceClosed(); }
        }

        // 이 알림은 첫 대사에 들어가기 전에 온다 → 그리기는 프레임 끝에
        void OnDialogueStarted(DialogueRunner runner)
        {
            _runner = runner;
            CloseEvidence();
            _dirty = true;
        }

        void Update()
        {
            if (_runner == null || root == null || !root.activeSelf) return;
            // 화면 전환 중에는 대사를 넘기지 않는다 (마지막 대사를 그대로 둔 채 어두워진다)
            if (ScreenFader.IsFading) return;
            // 단계가 바뀌어 대화가 정리됐으면 닫는다
            if (Flow == null || Flow.Dialogue != _runner)
            {
                _runner = null;
                _dirty = true;
                return;
            }
            if (evidencePanel != null && evidencePanel.activeSelf) return;
            if (!AcceptsKeys(Flow)) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Advance();
        }

        // 메뉴·수첩 등이 위에 열려 있으면 Space·Enter로 뒤의 대사를 넘기지 않는다
        internal static bool AcceptsKeys(GameFlow flow) { return flow != null && flow.Screens.IsEmpty; }

        void LateUpdate()
        {
            if (!_dirty) return;
            // 장소가 바뀌며 어두워지는 동안에는 그 장소의 마지막 대사를 그대로 둔다 (다음 대사는 새 장소에서)
            if (ScreenFader.Freezing) return;
            _dirty = false;
            Redraw();
        }

        // 선택지가 보이면 넘어가지 않는다
        public void Advance()
        {
            Deselect();
            if (ScreenFader.IsFading || !AcceptsKeys(Flow) || _dirty || _runner == null || _runner.Current != _shownNode || _runner.HasChoices) return;
            if (_runner != null && _runner.Advance())
            {
                _dirty = true;
                _advanced = true;
            }
        }

        // 마지막에 누른 버튼이 선택된 채로 남으면 Space가 그 버튼을 한 번 더 누른다
        static void Deselect()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Redraw()
        {
            var node = _runner != null ? _runner.Current : null;
            if (node == null)
            {
                // 대화는 끝났지만 진행(GameFlow.Tick)이 아직 정리하지 않았다: 다음 프레임에 장소가 바뀔 수 있으니
                // 마지막 대사를 한 프레임 더 둔다 (바로 닫으면 어두워지기 전에 대사 상자가 사라진다)
                if (_runner != null && Flow != null && Flow.Dialogue == _runner)
                {
                    // 엔딩이면 더 정리되지 않는다: 마지막 모습 그대로 두고 매 프레임 다시 확인하지 않는다 (새 게임의 대화가 시작되면 다시 그린다)
                    _dirty = !Flow.IsEnded;
                    return;
                }
                _runner = null;
                _shownNode = null;
                // 마지막 줄을 넘긴 표시가 남으면 다음 대화 첫 줄에서 넘김음이 나 감식 완료음을 막는다
                _advanced = false;
                if (root != null) root.SetActive(false);
                return;
            }
            if (root != null) root.SetActive(true);
            if (node != _shownNode) PlayNodeSound(node);
            _shownNode = node;

            var speaker = string.IsNullOrEmpty(node.SpeakerId) || Flow.Database == null ? null : Flow.Database.Find<CharacterProfileData>(node.SpeakerId);
            bool narration = string.IsNullOrEmpty(node.SpeakerId);
            if (namePlate != null) namePlate.SetActive(!narration);
            if (nameText != null) nameText.text = speaker != null ? speaker.DisplayName : node.SpeakerId;
            if (portrait != null)
            {
                portrait.sprite = speaker != null ? speaker.Portrait : null;
                portrait.enabled = portrait.sprite != null;
                PlacePortrait(speaker);
            }
            if (lineText != null) lineText.text = node.Text;
            FitLine();
            if (nextMarker != null) nextMarker.text = _runner.HasChoices ? "" : skin.NextMarker;
            if (advanceArea != null) advanceArea.interactable = !_runner.HasChoices;
            RedrawChoices();
        }

        // 새 대사가 보일 때: 대사의 효과음(sting_reveal 등)이 있으면 그것, 없으면 넘겨서 바뀐 경우에만 넘김음
        // 수첩에 카드가 들어가는 대사면 기록 도장 소리와 "수첩에 기록됨" 알림
        void PlayNodeSound(DialogueNode node)
        {
            bool advanced = _advanced;
            _advanced = false;
            if (!string.IsNullOrEmpty(node.SoundId)) Scars.Audio.AudioManager.Play(node.SoundId);
            else if (advanced) Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.DialogueBlip);
            var gives = node.OnEnter != null ? node.OnEnter.GiveClueIds : null;
            if (gives != null && gives.Count > 0)
            {
                Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.UiRecordStamp, 0.15f);
                RecordToast.Show("수첩에 기록됨");
            }
        }

        void RedrawChoices()
        {
            foreach (var c in _choices) if (c != null) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            _choices.Clear();
            if (choiceList == null || choicePrefab == null) return;
            var choices = _runner.AvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                bool evidence = DialogueRunner.IsEvidenceChoice(choices[i]);
                var button = Instantiate(choicePrefab, choiceList);
                button.Bind(choices[i].Text, skin.ChoiceSprite, evidence ? skin.EvidenceChoiceColor : skin.ChoiceColor,
                    evidence ? (System.Action)OpenEvidence : () => Choose(index));
                if (useKitStyle) StyleButton(button, ScarsPalette.Parchment);
                FitChoice(button);
                _choices.Add(button);
            }
        }

        void Choose(int index)
        {
            Deselect();
            if (ScreenFader.IsFading || !AcceptsKeys(Flow) || _dirty || _runner == null || _runner.Current != _shownNode) return;
            if (_runner != null && _runner.Choose(index))
            {
                _dirty = true;
                Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiConfirm);
            }
        }

        // ── 증거 제시: 가진 카드 중에서 골라 Present. 맞지 않으면 아무것도 바뀌지 않는다 ──

        void OpenEvidence()
        {
            if (evidencePanel == null) return;
            if (_evidenceScreen == null) _evidenceScreen = new EvidenceScreen(this);
            if (!Flow.Screens.Push(_evidenceScreen)) return;
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiWindowOpen);
            _selected.Clear();
            foreach (var b in _evidence.Values) if (b != null) Destroy(b.gameObject);
            _evidence.Clear();
            if (evidenceTitle != null)
            {
                evidenceTitle.text = skin.EvidenceTitle + (lineText != null && !string.IsNullOrEmpty(lineText.text) ? "\n" + lineText.text : "");
                evidenceTitle.enableAutoSizing = true;
                evidenceTitle.fontSizeMin = 18f;
                evidenceTitle.fontSizeMax = 28f;
            }

            var clues = Flow.State.Clues.All;
            if (evidenceMessage != null) evidenceMessage.text = clues.Count == 0 ? skin.NoEvidenceText : "";
            if (evidenceList == null || evidencePrefab == null) return;
            foreach (var id in clues)
            {
                var clueId = id;
                var card = Flow.Database != null ? Flow.Database.Find<ClueCardData>(clueId) : null;
                var button = Instantiate(evidencePrefab, evidenceList);
                button.Bind(card != null && !string.IsNullOrEmpty(card.Title) ? card.Title : clueId, skin.EvidenceSprite, skin.EvidenceColor,
                    () => ToggleEvidence(clueId));
                if (useKitStyle) StyleButton(button, ScarsPalette.Ink);
                if (button.Label != null)
                {
                    button.Label.color = ScarsPalette.Ink;
                    button.Label.enableAutoSizing = true;
                    button.Label.fontSizeMin = 16f;
                    button.Label.fontSizeMax = Mathf.Max(16f, button.Label.fontSize);
                    button.Label.enableWordWrapping = true;
                    button.Label.margin = new Vector4(28f, 8f, 28f, 8f);
                }
                _evidence[clueId] = button;
            }
        }

        void ToggleEvidence(string clueId)
        {
            if (!_selected.Remove(clueId)) _selected.Add(clueId);
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiConfirm);
            _evidence[clueId].SetColor(_selected.Contains(clueId) ? skin.EvidenceSelectedColor : skin.EvidenceColor);
            if (evidenceMessage != null) evidenceMessage.text = "";
        }

        void Present()
        {
            if (_runner == null) return;
            // 증거를 내미는 소리, 0.5초 뒤 맞음·틀림. 그 사이 다시 내면 앞의 판정음은 취소하고 마지막 것만 낸다
            Scars.Audio.AudioManager.CancelDelayed(_verdictSound);
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.EvidencePresent);
            if (_runner.Present(_selected))
            {
                _verdictSound = Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.QuizCorrect, 0.5f);
                _presented = true;
                CloseEvidence();
                _presented = false;
                _dirty = true;
            }
            else
            {
                _verdictSound = Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.QuizWrong, 0.5f);
                if (evidenceMessage != null) evidenceMessage.text = skin.NoReactionText;
            }
        }

        // [취소]: 제시하지 않고 닫기 (우클릭도 같다)
        void CancelEvidence() { CloseEvidence(); }

        void CloseEvidence()
        {
            var screens = GameSession.Screens;
            if (screens != null && screens.Contains(_evidenceScreen)) screens.Close(_evidenceScreen);
            else if (evidencePanel != null) evidencePanel.SetActive(false);
        }

        void OnEvidenceClosed()
        {
            if (evidencePanel != null) evidencePanel.SetActive(false);
            _selected.Clear();
            if (!_presented) Scars.Audio.AudioManager.PlayFallback(Scars.Audio.SoundIds.UiCancel);
        }
    }
}
