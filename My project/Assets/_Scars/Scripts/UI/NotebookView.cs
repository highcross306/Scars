using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using Scars.UI.Kit;
using Scars.UI.Study;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI
{
    // 사건 수첩 (Tab, UI03 디자인). 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 씬에 놓인 자리 표시 패널을 처음 열 때 차지해 화면을 코드로 만든다
    // 왼쪽 '증거 색인'(얻은 순서 + 이 장소의 미확인 단서 칸 + 도구), 오른쪽 선택한 증거의 상세
    public class NotebookView : MonoBehaviour, IScreen
    {
        const int SortingOrder = 30;

        public bool CanClose => true;

        public string PauseReason => "journal";

        bool _built;
        RectTransform _index;
        Text _evidenceNo;
        Text _title;
        Image _art;
        GameObject _artTemporary;
        Text _facts;
        Text _findings;
        Text _questions;
        Button _questionsButton;
        InspectableData _deepTarget;
        readonly InspectionSession _session = new InspectionSession();
        GameObject _detail;
        Text _empty;
        string _selected;

        static GameFlow Flow => GameManager.Instance != null ? GameManager.Instance.Flow : null;

        public void Open()
        {
            gameObject.SetActive(true);
            if (!_built) Build();
            Refresh();
        }

        public void Close() { gameObject.SetActive(false); }

        void Build()
        {
            _built = true;
            var root = UIKit.ClaimPlaceholder(gameObject, SortingOrder);
            UIKit.Dimmer(root, 0.72f);

            var frame = UIKit.Image("Frame", root, ScarsArt.PanelDark, Color.white, true);
            UIKit.Anchor(frame, 0.05f, 0.05f, 0.95f, 0.95f);

            var header = UIKit.Text("Header", frame.transform, "사건 수첩", 34, ScarsPalette.Gold, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(header, 0.03f, 0.89f, 0.7f, 0.97f);
            var close = UIKit.Button("Close", frame.transform, "닫기 [Tab]", () => CloseSelf(), 20);
            UIKit.Anchor(close, 0.86f, 0.9f, 0.97f, 0.96f);
            UIKit.AddIcon(close, ScarsArt.IconClose, 26f);

            // 왼쪽: 증거 색인
            var left = UIKit.Rect("IndexColumn", frame.transform);
            UIKit.Anchor(left, 0.03f, 0.12f, 0.29f, 0.87f);
            var leftTitle = UIKit.Text("IndexTitle", left, "증거 색인", 24, ScarsPalette.Gold, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(leftTitle, 0f, 0.93f, 1f, 1f);
            _index = UIKit.Rect("IndexList", left);
            UIKit.Anchor(_index, 0f, 0f, 1f, 0.92f);
            UIKit.VerticalList(_index, 6f).childAlignment = TextAnchor.UpperLeft;

            // 오른쪽: 증거 상세 (종이)
            var paper = UIKit.Image("Detail", frame.transform, ScarsArt.PanelPaper, Color.white, true);
            UIKit.Anchor(paper, 0.31f, 0.12f, 0.97f, 0.87f);
            _detail = new GameObject("Content", typeof(RectTransform));
            _detail.transform.SetParent(paper.transform, false);
            UIKit.Stretch((RectTransform)_detail.transform);
            var d = _detail.transform;

            _evidenceNo = UIKit.Text("EvidenceNo", d, "", 20, ScarsPalette.InkFaint, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(_evidenceNo, 0.05f, 0.88f, 0.4f, 0.95f);
            _title = UIKit.Text("Title", d, "", 34, ScarsPalette.Ink, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(_title, 0.05f, 0.78f, 0.95f, 0.89f);

            var artFrame = UIKit.Image("ArtFrame", d, (Sprite)null, new Color(0f, 0f, 0f, 0.18f));
            UIKit.Anchor(artFrame, 0.05f, 0.08f, 0.46f, 0.76f);
            _art = UIKit.Image("Art", artFrame.transform, (Sprite)null, Color.white);
            _art.preserveAspect = true;
            _artTemporary = UIKit.TemporaryLabel(_art);
            UIKit.Stretch(_art.rectTransform, 10f, 10f);

            _facts = Section(d, "발견된 사실", 0.52f, 0.76f);
            _findings = Section(d, "감식 결과", 0.52f, 0.47f);
            _questions = Section(d, "미해결 질문", 0.52f, 0.25f);
            // 정밀 감식을 아직 안 한 단서는 미해결 질문을 눌러 바로 정밀 감식 화면으로 간다
            _questions.raycastTarget = true;
            _questionsButton = _questions.gameObject.AddComponent<Button>();
            _questionsButton.targetGraphic = _questions;
            var nav = _questionsButton.navigation;
            nav.mode = Navigation.Mode.None;
            _questionsButton.navigation = nav;
            var colors = _questionsButton.colors;
            colors.highlightedColor = new Color(1.25f, 1.1f, 0.9f, 1f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.6f, 1f);
            colors.disabledColor = Color.white;   // 누를 수 없을 때도 글자는 그대로
            _questionsButton.colors = colors;
            _questionsButton.onClick.AddListener(StartDeepInspection);

            _empty = UIKit.Text("Empty", paper.transform, "아직 기록한 증거가 없다.", 26, ScarsPalette.InkFaint, TextAnchor.MiddleCenter);
            UIKit.Stretch(_empty.rectTransform, 40f, 40f);

            // 아래: 미검증 가설 안내 + 키 안내
            var note = UIKit.Text("Note", frame.transform, "미검증 가설 · 사건의 진실은 아직 밝혀지지 않았다.", 20,
                ScarsPalette.Parchment, TextAnchor.MiddleLeft);
            UIKit.Anchor(note, 0.03f, 0.03f, 0.7f, 0.1f);
            var keys = UIKit.Text("Keys", frame.transform, "[Tab] 닫기    [C] 인물 일지    [ESC] 메뉴", 18,
                ScarsPalette.Gold, TextAnchor.MiddleRight);
            UIKit.Anchor(keys, 0.6f, 0.03f, 0.97f, 0.1f);
        }

        // 제목 줄 + 본문. top은 위쪽 비율, 아래 경계는 다음 칸까지
        static Text Section(Transform parent, string heading, float x, float top)
        {
            float bottom = top - (top > 0.7f ? 0.29f : top > 0.4f ? 0.22f : 0.17f);
            var head = UIKit.Text(heading, parent, heading, 21, ScarsPalette.Burgundy, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(head, x, top - 0.06f, 0.95f, top);
            var body = UIKit.Text(heading + "Body", parent, "", 19, ScarsPalette.Ink, TextAnchor.UpperLeft);
            UIKit.Anchor(body, x, bottom, 0.95f, top - 0.065f);
            return body;
        }

        void CloseSelf()
        {
            var flow = Flow;
            if (flow != null && flow.Screens.Contains(this)) flow.Screens.Close(this);
            else Close();
        }

        void Refresh()
        {
            UIKit.DestroyChildren(_index);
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
                    (card.kind == ClueKind.Item ? items : clues).Add(card);
                }
            }

            for (int i = 0; i < clues.Count; i++)
            {
                var card = clues[i];
                IndexButton($"{i + 1:00}  {card.title}", () => Select(card.Id, clues));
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
                var head = UIKit.Text("ToolsTitle", _index, "도구", 22, ScarsPalette.Gold, TextAnchor.LowerLeft, true);
                UIKit.Height(head, 46f);
                foreach (var item in items) IndexButton(item.title, () => Select(item.Id, clues, item));
            }

            if (!string.IsNullOrEmpty(_selected) && flow != null && flow.State.Clues.Has(_selected))
                Select(_selected, clues);
            else if (clues.Count > 0) Select(clues[0].Id, clues);
            else if (items.Count > 0) Select(items[0].Id, clues, items[0]);
            else ShowEmpty();
        }

        // 버튼 그림 네 귀퉁이의 마름모 문양과 겹치지 않도록 글자는 왼쪽에서 띄운다
        const float IndexTextInset = 46f;

        Button IndexButton(string label, System.Action onClick)
        {
            var button = UIKit.Button("Entry", _index, label, onClick, 20);
            var text = UIKit.LabelOf(button);
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.offsetMin = new Vector2(IndexTextInset, 4f);
            text.rectTransform.offsetMax = new Vector2(-IndexTextInset * 0.6f, -4f);
            UIKit.Height(button, 52f);
            return button;
        }

        // 이 장소(서재)에서 아직 못 찾은 조사 대상 수. 다른 장소에서는 0
        static int MissingHere(GameFlow flow)
        {
            if (flow == null) return 0;
            var explore = FindObjectOfType<StudyExploreView>();
            if (explore == null) return 0;
            int missing = 0;
            foreach (var inspectable in explore.Inspectables)
            {
                if (string.IsNullOrEmpty(inspectable.grantClueId)) continue;
                if (!flow.State.Clues.Has(inspectable.grantClueId) && inspectable.HeldUpgradeClueId(flow.State.Clues) == null) missing++;
            }
            return missing;
        }

        void ShowEmpty()
        {
            _selected = null;
            _detail.SetActive(false);
            _empty.gameObject.SetActive(true);
        }

        void Select(string id, List<ClueCardData> clues, ClueCardData item = null)
        {
            var flow = Flow;
            var db = flow != null ? flow.Database : null;
            var card = item != null ? item : db != null ? db.Find<ClueCardData>(id) : null;
            if (card == null) { ShowEmpty(); return; }
            _selected = card.Id;
            _detail.SetActive(true);
            _empty.gameObject.SetActive(false);

            int no = clues.IndexOf(card);
            _evidenceNo.text = card.kind == ClueKind.Item ? "TOOL" : $"EVIDENCE {no + 1:00}";
            _title.text = card.title;
            _art.sprite = card.image;
            _art.enabled = card.image != null;
            _artTemporary.SetActive(_art.enabled && card.imageIsTemporary);
            _facts.text = string.IsNullOrEmpty(card.description) ? "—" : card.description;

            var source = SourceOf(db, card.Id, out bool isUpgrade);
            _deepTarget = null;
            if (card.kind == ClueKind.Item)
            {
                _findings.text = "조사 도구. 정밀 감식 화면에서 끌어다 쓴다.";
                _questions.text = "—";
            }
            else if (isUpgrade)
            {
                _findings.text = "정밀 감식 완료.";
                _questions.text = "—";
            }
            else if (source != null && source.HasUpgrade)
            {
                _session.Begin(source, flow.State);
                if (_session.IsBaseCardKept)
                {
                    _findings.text = "판단을 마쳤다.";
                    _questions.text = "—";
                }
                else
                {
                    _findings.text = "아직 정밀 감식 전.";
                    bool canGo = _session.CanDeepInspect() && Explore != null && StudyExploreView.CanInspectFromJournal;
                    if (canGo) _deepTarget = source;
                    _questions.text = "겉으로 보이는 것이 전부일까? 더 살펴볼 여지가 있다."
                        + (canGo ? "\n<b>▶ 눌러서 정밀 감식하기</b>" : "");
                }
            }
            else
            {
                _findings.text = "추가 감식 없음.";
                _questions.text = "—";
            }

            // 편지: 공식 증거로 등록했는지, 품속에 숨겼는지
            if (flow != null && card.Id == flow.State.LetterClueId)
            {
                if (flow.State.Letter == LetterState.Hidden) _findings.text += "\n<b>품속에 숨겨 두었다. 공식 증거로 등록하지 않았다.</b>";
                else if (flow.State.Letter == LetterState.Public) _findings.text += "\n공식 증거로 등록했다.";
            }
        }

        void LateUpdate()
        {
            if (_questionsButton != null) _questionsButton.interactable = _deepTarget != null;
        }

        static StudyExploreView Explore => FindObjectOfType<StudyExploreView>();

        // 미해결 질문 클릭: 수첩을 닫고 그 단서의 정밀 감식 화면을 연다
        void StartDeepInspection()
        {
            var target = _deepTarget;
            var explore = Explore;
            if (target == null || explore == null || !StudyExploreView.CanInspectFromJournal) return;
            CloseSelf();
            explore.OpenInspection(target);
        }

        // 이 카드를 주는 조사 대상 (기본 카드든 업그레이드 카드든)
        static InspectableData SourceOf(GameDatabase db, string clueId, out bool isUpgrade)
        {
            isUpgrade = false;
            if (db == null) return null;
            foreach (var inspectable in db.All<InspectableData>())
            {
                if (inspectable.IsUpgradeClue(clueId)) { isUpgrade = true; return inspectable; }
                if (inspectable.grantClueId == clueId) return inspectable;
            }
            return null;
        }
    }
}
