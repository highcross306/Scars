using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using Scars.UI.Study;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 사건 수첩 (Tab, UI03 디자인). 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 배치·그림·글꼴은 프리팹 Prefabs/UI/NotebookView에서 고친다 (씬 3곳이 같은 프리팹을 쓴다)
    // 왼쪽 '증거 색인'(얻은 순서 + 이 장소의 미확인 단서 칸 + 도구), 오른쪽 선택한 증거의 상세
    public class NotebookView : MonoBehaviour, IScreen
    {
        public bool CanClose => true;

        public string PauseReason => "journal";

        // 화면은 프리팹(Prefabs/UI/NotebookView)에서 꾸민다. 코드는 칸을 채우고 버튼을 잇기만 한다
        [SerializeField] Button closeButton;
        [SerializeField] RectTransform index;
        [Tooltip("증거 색인 한 줄 (Templates 아래 꺼진 칸). 얻은 단서마다 복제한다")]
        [SerializeField] Button indexEntryTemplate;
        [Tooltip("증거 색인의 '도구' 제목 줄")]
        [SerializeField] TMP_Text indexHeadingTemplate;
        [SerializeField] GameObject detail;
        [SerializeField] TMP_Text empty;
        [SerializeField] TMP_Text evidenceNo;
        [SerializeField] TMP_Text title;
        [SerializeField] Image art;
        [SerializeField] GameObject artTemporary;
        [SerializeField] TMP_Text facts;
        [SerializeField] TMP_Text findings;
        [Tooltip("정밀 감식 전 단서는 눌러서 바로 정밀 감식 화면으로 간다")]
        [SerializeField] Button questionsButton;
        [SerializeField] TMP_Text questions;
        InspectableData _deepTarget;
        readonly InspectionSession _session = new InspectionSession();
        string _selected;
        // 색인 줄은 만들어 둔 것을 다시 쓴다 (누르면 할 일은 _rowActions의 같은 번호)
        readonly List<Button> _rows = new List<Button>();
        readonly List<System.Action> _rowActions = new List<System.Action>();
        int _rowCount;
        TMP_Text _toolsTitle;
        StudyExploreView _explore;

        static GameFlow Flow => GameSession.Flow;

        void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
            questionsButton.onClick.AddListener(StartDeepInspection);
            questionsButton.interactable = false;
            facts.color = findings.color = questions.color = ScarsPalette.Ink;
            facts.fontSize = Mathf.Max(facts.fontSize, 21f);
            findings.fontSize = Mathf.Max(findings.fontSize, 20f);
            questions.fontSize = Mathf.Max(questions.fontSize, 20f);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close() { gameObject.SetActive(false); }

        void CloseSelf()
        {
            var flow = Flow;
            if (flow != null && flow.Screens.Contains(this)) flow.Screens.Close(this);
            else Close();
        }

        void Refresh()
        {
            // 같은 씬에 있으므로 한 번 찾으면 된다 (서재가 아니면 없다)
            if (_explore == null) _explore = FindObjectOfType<StudyExploreView>();
            _rowCount = 0;
            var flow = Flow;
            var db = flow != null ? flow.Database : null;
            var clues = new List<ClueCardData>();
            var items = new List<ClueCardData>();
            if (db != null)
            {
                var held = flow.State.Clues.All;
                for (int i = 0; i < held.Count; i++)
                {
                    var card = db.Find<ClueCardData>(held[i]);
                    if (card == null) continue;
                    (card.Kind == ClueKind.Item ? items : clues).Add(card);
                }
            }

            for (int i = 0; i < clues.Count; i++)
            {
                var card = clues[i];
                IndexButton($"{i + 1:00}  {card.Title}", () => Select(card.Id, clues));
            }

            int missing = MissingHere(flow);
            for (int i = 0; i < missing; i++)
            {
                var slot = IndexButton($"{clues.Count + i + 1:00}  미확인 단서", null);
                slot.interactable = false;
                UIKit.LabelOf(slot).color = new Color(1f, 1f, 1f, 0.35f);
            }

            if (items.Count > 0)
            {
                if (_toolsTitle == null)
                {
                    _toolsTitle = Instantiate(indexHeadingTemplate, index);
                    _toolsTitle.name = "ToolsTitle";
                }
                _toolsTitle.transform.SetAsLastSibling();
                foreach (var item in items) IndexButton(item.Title, () => Select(item.Id, clues, item));
            }

            if (_toolsTitle != null) _toolsTitle.gameObject.SetActive(items.Count > 0);
            for (int i = _rowCount; i < _rows.Count; i++) _rows[i].gameObject.SetActive(false);

            if (!string.IsNullOrEmpty(_selected) && flow != null && flow.State.Clues.Has(_selected))
                Select(_selected, clues);
            else if (clues.Count > 0) Select(clues[0].Id, clues);
            else if (items.Count > 0) Select(items[0].Id, clues, items[0]);
            else ShowEmpty();
        }

        Button IndexButton(string label, System.Action onClick)
        {
            int row = _rowCount++;
            if (row == _rows.Count)
            {
                var made = Instantiate(indexEntryTemplate, index);
                made.name = "Entry";
                made.onClick.AddListener(() => _rowActions[row]?.Invoke());
                _rows.Add(made);
                _rowActions.Add(null);
            }
            _rowActions[row] = onClick;
            var button = _rows[row];
            button.interactable = true;
            var text = UIKit.LabelOf(button);
            text.text = label;
            text.color = UIKit.LabelOf(indexEntryTemplate).color;
            button.transform.SetAsLastSibling();
            button.gameObject.SetActive(true);
            return button;
        }

        // 이 장소(서재)에서 아직 못 찾은 조사 대상 수. 다른 장소에서는 0
        int MissingHere(GameFlow flow)
        {
            if (flow == null || _explore == null) return 0;
            int missing = 0;
            foreach (var inspectable in _explore.Inspectables)
            {
                if (inspectable.IsObservationOnly) continue;
                if (!flow.State.Clues.Has(inspectable.GrantClueId) && inspectable.HeldUpgradeClueId(flow.State.Clues) == null) missing++;
            }
            return missing;
        }

        void ShowEmpty()
        {
            _selected = null;
            detail.SetActive(false);
            empty.gameObject.SetActive(true);
        }

        void Select(string id, List<ClueCardData> clues, ClueCardData item = null)
        {
            var flow = Flow;
            var db = flow != null ? flow.Database : null;
            var card = item != null ? item : db != null ? db.Find<ClueCardData>(id) : null;
            if (card == null) { ShowEmpty(); return; }
            _selected = card.Id;
            detail.SetActive(true);
            empty.gameObject.SetActive(false);

            int no = clues.IndexOf(card);
            evidenceNo.text = card.Kind == ClueKind.Item ? "TOOL" : $"EVIDENCE {no + 1:00}";
            title.text = card.Title;
            art.sprite = card.Image;
            art.enabled = card.Image != null;
            artTemporary.SetActive(art.enabled && card.ImageIsTemporary);
            facts.text = string.IsNullOrEmpty(card.Description) ? "—" : card.Description;

            var source = SourceOf(db, card.Id, out bool isUpgrade);
            _deepTarget = null;
            if (card.Kind == ClueKind.Item)
            {
                findings.text = "조사 도구. 정밀 감식 화면에서 끌어다 쓴다.";
                questions.text = "—";
            }
            else if (isUpgrade)
            {
                findings.text = "정밀 감식 완료.";
                questions.text = "—";
            }
            else if (source != null && source.HasUpgrade)
            {
                _session.Begin(source, flow.State);
                if (_session.IsBaseCardKept)
                {
                    findings.text = "판단을 마쳤다.";
                    questions.text = "—";
                }
                else
                {
                    findings.text = "아직 정밀 감식 전.";
                    bool canGo = _session.CanDeepInspect() && _explore != null && StudyExploreView.CanInspectFromJournal;
                    if (canGo) _deepTarget = source;
                    questions.text = "겉으로 보이는 것이 전부일까? 더 살펴볼 여지가 있다."
                        + (canGo ? "\n<b>▶ 눌러서 정밀 감식하기</b>" : "");
                }
            }
            else
            {
                findings.text = "추가 감식 없음.";
                questions.text = "—";
            }
            // 미해결 질문은 정밀 감식으로 바로 갈 수 있을 때만 누를 수 있다
            questionsButton.interactable = _deepTarget != null;

            // 편지: 공식 증거로 등록했는지, 품속에 숨겼는지
            if (flow != null && card.Id == flow.State.LetterClueId)
            {
                if (flow.State.Letter == LetterState.Hidden) findings.text += "\n<b>품속에 숨겨 두었다. 공식 증거로 등록하지 않았다.</b>";
                else if (flow.State.Letter == LetterState.Public) findings.text += "\n공식 증거로 등록했다.";
            }
        }

        // 미해결 질문 클릭: 수첩을 닫고 그 단서의 정밀 감식 화면을 연다
        void StartDeepInspection()
        {
            var target = _deepTarget;
            if (target == null || _explore == null || !StudyExploreView.CanInspectFromJournal) return;
            CloseSelf();
            _explore.OpenInspection(target);
        }

        // 이 카드를 주는 조사 대상 (기본 카드든 업그레이드 카드든)
        static InspectableData SourceOf(GameDatabase db, string clueId, out bool isUpgrade)
        {
            isUpgrade = false;
            if (db == null) return null;
            foreach (var inspectable in db.All<InspectableData>())
            {
                if (inspectable.IsUpgradeClue(clueId)) { isUpgrade = true; return inspectable; }
                if (inspectable.GrantClueId == clueId) return inspectable;
            }
            return null;
        }
    }
}
