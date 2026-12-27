using System.Collections.Generic;
using Scars.Core;
using Scars.Data;
using Scars.Dialogue;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
        [SerializeField] Text nameText;
        [SerializeField] Text lineText;
        [SerializeField] Text nextMarker;
        [Tooltip("화자 초상화 (CharacterProfileData.portrait). 없으면 꺼진다")]
        [SerializeField] Image portrait;
        [Tooltip("화면 아무 곳 클릭 = 다음 대사 (선택지가 없을 때)")]
        [SerializeField] Button advanceArea;

        [Header("선택지")]
        [SerializeField] Transform choiceList;
        [SerializeField] LabelButton choicePrefab;

        [Header("증거 제시")]
        [SerializeField] GameObject evidencePanel;
        [SerializeField] Text evidenceTitle;
        [SerializeField] Transform evidenceList;
        [SerializeField] LabelButton evidencePrefab;
        [SerializeField] LabelButton presentButton;
        [SerializeField] LabelButton cancelButton;
        [SerializeField] Text evidenceMessage;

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

        static GameFlow Flow => GameManager.Instance != null ? GameManager.Instance.Flow : null;

        void Awake()
        {
            if (skin == null) skin = ScriptableObject.CreateInstance<DialogueSkin>();
            if (advanceArea != null) advanceArea.onClick.AddListener(Advance);
            if (presentButton != null) presentButton.Bind(skin.presentText, null, skin.evidenceSelectedColor, Present);
            if (cancelButton != null) cancelButton.Bind(skin.cancelText, null, skin.choiceColor, CancelEvidence);
            if (box != null)
            {
                if (skin.boxSprite != null) box.sprite = skin.boxSprite;
                box.color = skin.boxColor;
            }
            if (nameBackground != null)
            {
                if (skin.nameSprite != null) nameBackground.sprite = skin.nameSprite;
                nameBackground.color = skin.nameColor;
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
        void Start()
        {
            if (Flow == null) return;
            Flow.DialogueStarted += OnDialogueStarted;
            if (Flow.Dialogue != null) OnDialogueStarted(Flow.Dialogue);
        }

        void OnDestroy()
        {
            ScreenFader.ReadyChecks.Remove(_readyCheck);
            if (Flow != null) Flow.DialogueStarted -= OnDialogueStarted;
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
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Advance();
        }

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
                    _dirty = true;
                    return;
                }
                _runner = null;
                _shownNode = null;
                if (root != null) root.SetActive(false);
                return;
            }
            if (root != null) root.SetActive(true);
            if (node != _shownNode) PlayNodeSound(node);
            _shownNode = node;

            var speaker = string.IsNullOrEmpty(node.speakerId) || Flow.Database == null ? null : Flow.Database.Find<CharacterProfileData>(node.speakerId);
            bool narration = string.IsNullOrEmpty(node.speakerId);
            if (namePlate != null) namePlate.SetActive(!narration);
            if (nameText != null) nameText.text = speaker != null ? speaker.displayName : node.speakerId;
            if (portrait != null)
            {
                portrait.sprite = speaker != null ? speaker.portrait : null;
                portrait.enabled = portrait.sprite != null;
                PlacePortrait(speaker);
            }
            if (lineText != null) lineText.text = node.text;
            FitLine();
            if (nextMarker != null) nextMarker.text = _runner.HasChoices ? "" : skin.nextMarker;
            RedrawChoices();
        }

        // 새 대사가 보일 때: 대사의 효과음(sting_reveal 등)이 있으면 그것, 없으면 넘겨서 바뀐 경우에만 넘김음
        // 수첩에 카드가 들어가는 대사면 기록 도장 소리와 "수첩에 기록됨" 알림
        void PlayNodeSound(DialogueNode node)
        {
            bool advanced = _advanced;
            _advanced = false;
            if (!string.IsNullOrEmpty(node.soundId)) Scars.Audio.AudioManager.Play(node.soundId);
            else if (advanced) Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.DialogueBlip);
            var gives = node.onEnter != null ? node.onEnter.giveClueIds : null;
            if (gives != null && gives.Length > 0)
            {
                Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.UiRecordStamp, 0.15f);
                RecordToast.Show("수첩에 기록됨");
            }
        }

        void RedrawChoices()
        {
            foreach (var c in _choices) if (c != null) Destroy(c.gameObject);
            _choices.Clear();
            if (choiceList == null || choicePrefab == null) return;
            var choices = _runner.AvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                int index = i;
                bool evidence = DialogueRunner.IsEvidenceChoice(choices[i]);
                var button = Instantiate(choicePrefab, choiceList);
                button.Bind(choices[i].text, skin.choiceSprite, evidence ? skin.evidenceChoiceColor : skin.choiceColor,
                    evidence ? (System.Action)OpenEvidence : () => Choose(index));
                if (useKitStyle) StyleButton(button, ScarsPalette.Parchment);
                FitChoice(button);
                _choices.Add(button);
            }
        }

        void Choose(int index)
        {
            Deselect();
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
            evidencePanel.SetActive(true);
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiWindowOpen);
            _selected.Clear();
            foreach (var b in _evidence.Values) if (b != null) Destroy(b.gameObject);
            _evidence.Clear();
            if (evidenceTitle != null) evidenceTitle.text = skin.evidenceTitle;

            var clues = Flow.State.Clues.All;
            if (evidenceMessage != null) evidenceMessage.text = clues.Count == 0 ? skin.noEvidenceText : "";
            if (evidenceList == null || evidencePrefab == null) return;
            foreach (var id in clues)
            {
                var clueId = id;
                var card = Flow.Database != null ? Flow.Database.Find<ClueCardData>(clueId) : null;
                var button = Instantiate(evidencePrefab, evidenceList);
                button.Bind(card != null && !string.IsNullOrEmpty(card.title) ? card.title : clueId, skin.evidenceSprite, skin.evidenceColor,
                    () => ToggleEvidence(clueId));
                if (useKitStyle) StyleButton(button, ScarsPalette.Ink);
                _evidence[clueId] = button;
            }
        }

        void ToggleEvidence(string clueId)
        {
            if (!_selected.Remove(clueId)) _selected.Add(clueId);
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiConfirm);
            _evidence[clueId].SetColor(_selected.Contains(clueId) ? skin.evidenceSelectedColor : skin.evidenceColor);
            if (evidenceMessage != null) evidenceMessage.text = "";
        }

        void Present()
        {
            if (_runner == null) return;
            // 증거를 내미는 소리, 0.5초 뒤 맞음·틀림
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.EvidencePresent);
            if (_runner.Present(_selected))
            {
                Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.QuizCorrect, 0.5f);
                CloseEvidence();
                _dirty = true;
            }
            else
            {
                Scars.Audio.AudioManager.PlayDelayed(Scars.Audio.SoundIds.QuizWrong, 0.5f);
                if (evidenceMessage != null) evidenceMessage.text = skin.noReactionText;
            }
        }

        // [취소]: 제시하지 않고 닫기
        void CancelEvidence()
        {
            Scars.Audio.AudioManager.Play(Scars.Audio.SoundIds.UiCancel);
            CloseEvidence();
        }

        void CloseEvidence()
        {
            if (evidencePanel != null) evidencePanel.SetActive(false);
            _selected.Clear();
        }
    }
}
