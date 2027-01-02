using System.Collections.Generic;
using Scars.Data;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 가설 조립창에 UI04 디자인을 입힌다 (모양만. 판정·문장·제출은 저장소 규칙 그대로)
    // 왼쪽 '증거 카드' 목록(사건 수첩에 기록된 단서) + 오른쪽 위 증거 상세 + 그 아래 슬롯·문장·경고·제출·손패
    // 프리팹의 오브젝트는 그대로 두고 위치·크기·그림·글꼴만 바꾼다. 좌표는 1920×1080 기준(왼쪽 아래 0,0)
    public partial class HypothesisBoardView
    {
        static readonly Color ShellTint = Color.white;
        static readonly Color EvidenceBack = new Color32(34, 28, 31, 250);
        static readonly Color EvidenceItem = new Color32(55, 40, 42, 255);
        static readonly Color NameBand = new Color32(56, 39, 40, 255);
        static readonly Color PhotoBack = new Color32(34, 29, 29, 255);

        RectTransform _evidenceList;
        TMP_Text _evidenceTitle;
        TMP_Text _evidenceStatus;
        TMP_Text _evidenceBody;
        Image _evidenceImage;
        GameObject _evidenceTemporary;
        Button _closeButton;
        string _evidenceSelected;

        void ApplyUI04Layout()
        {
            if (root == null) return;
            var r = (RectTransform)root.transform;

            // 뒤 배경: 장면을 어둡게 덮는다 (Root의 Image)
            var dim = root.GetComponent<Image>();
            if (dim != null)
            {
                dim.sprite = null;
                dim.color = new Color(0.035f, 0.027f, 0.032f, 0.82f);
            }

            var shell = UIKit.Image("UI04_Shell", r, ScarsArt.PanelDark, ShellTint, true);
            Place(shell.rectTransform, 85, 78, 1750, 910);
            shell.transform.SetAsFirstSibling();

            // 제목 (프리팹의 Label을 옮겨 쓴다)
            var title = r.Find("Label") != null ? r.Find("Label").GetComponent<TMP_Text>() : null;
            if (title == null) title = UIKit.Text("Label", r, "", 35, ScarsPalette.Parchment);
            title.text = "殘痕    가설 보드  ·  HYPOTHESIS BOARD";
            title.fontSize = 35;
            title.color = ScarsPalette.Parchment;
            title.alignment = UIKit.Align(TextAnchor.MiddleLeft);
            title.font = ScarsArt.Bold;
            Place(title.rectTransform, 123, 862, 1100, 64);

            _closeButton = UIKit.Button("UI04_Close", r, "닫기", CloseFromButton, 20);
            Place((RectTransform)_closeButton.transform, 1624, 868, 175, 48);
            UIKit.AddIcon(_closeButton, ScarsArt.IconClose, 26f);

            var line = UIKit.Image("UI04_TopLine", r, (Sprite)null, ScarsPalette.Gold);
            Place(line.rectTransform, 119, 850, 1680, 2);

            BuildEvidenceColumn(r);
            BuildEvidenceDetail(r);

            // 조립판 (프리팹 오브젝트 재배치)
            var slotsRoot = r.Find("Slots") as RectTransform;
            if (slotsRoot != null)
            {
                Place(slotsRoot, 598, 400, 1199, 190);
                var group = slotsRoot.GetComponent<HorizontalLayoutGroup>();
                if (group != null) group.spacing = SlotSpacing;
            }
            foreach (var s in slots) StyleSlot(s);
            BuildSlotQuestions(r);
            BuildLinks(r);

            if (sentenceText != null)
            {
                Place(sentenceText.rectTransform, 598, 340, 1199, 58);
                sentenceText.color = ScarsPalette.Parchment;
                FitText(sentenceText, 20f);
                sentenceText.alignment = UIKit.Align(TextAnchor.MiddleCenter);
            }
            if (warningText != null)
            {
                Place(warningText.rectTransform, 598, 302, 1199, 36);
                warningText.color = ScarsPalette.Danger;
                FitText(warningText, 18f);
                warningText.alignment = UIKit.Align(TextAnchor.MiddleCenter);
            }
            if (submitButton != null)
            {
                Place((RectTransform)submitButton.transform, 957, 240, 480, 60);
                if (submitImage != null) Slice(submitImage);
                if (submitLabel != null)
                {
                    submitLabel.color = ScarsPalette.Parchment;
                    submitLabel.margin = new Vector4(28f, 4f, 28f, 4f);
                    FitText(submitLabel, 18f);
                }
            }
            var handRect = hand as RectTransform;
            if (handRect != null)
            {
                Place(handRect, 598, 100, 1199, 130);
                var group = handRect.GetComponent<HorizontalLayoutGroup>();
                if (group != null) group.spacing = 10f;
            }

            var hint = UIKit.Text("UI04_HandHint", r, "카드와 슬롯을 차례로 클릭\n[Tab] 수첩  ·  [C] 인물 일지", 16,
                ScarsPalette.Gold, TextAnchor.MiddleRight);
            Place(hint.rectTransform, 598, 86, 1199, 44);
            if (handRect != null) Place(handRect, 598, 125, 1199, 110);

            ApplyFont(r);
            if (dragLayer != null) dragLayer.SetAsLastSibling();
        }

        const float SlotWidth = 340f;
        const float SlotSpacing = 88f;   // 사이에 연결선과 [?]가 들어간다

        // 슬롯마다 위에 붙는 질문 (UI04: 행위자 · 수단 · 동기)
        static readonly string[] SlotQuestions =
        {
            "이 독약은 누구의 의지로 투여되었는가?",
            "밀실을 닫고 열쇠를 잠근 수법은 무엇인가?",
            "범행을 통해 얻으려 한 진짜 결과는 무엇인가?",
        };

        void BuildSlotQuestions(RectTransform r)
        {
            // 슬롯 세 개가 조립판(598~1797) 가운데에 모여 있다
            float total = SlotWidth * 3f + SlotSpacing * 2f;
            float x = 598f + (1199f - total) / 2f;
            for (int i = 0; i < SlotQuestions.Length; i++)
            {
                var question = UIKit.Text("UI04_SlotQuestion" + i, r, SlotQuestions[i], 17, ScarsPalette.Gold, TextAnchor.LowerCenter);
                Place(question.rectTransform, x + i * (SlotWidth + SlotSpacing), 594, SlotWidth, 40);
            }
        }

        void BuildLinks(RectTransform r)
        {
            float x = 598f + (1199f - SlotWidth * 3f - SlotSpacing * 2f) / 2f + SlotWidth;
            for (int i = 0; i < _links.Length; i++)
            {
                _links[i] = HypothesisLinkView.Create("UI04_Link" + i, r, i);
                Place((RectTransform)_links[i].transform, x + i * (SlotWidth + SlotSpacing), 445, SlotSpacing, 100);
            }
        }

        void BuildEvidenceColumn(RectTransform r)
        {
            var panel = UIKit.Image("UI04_Evidence", r, (Sprite)null, EvidenceBack, true);
            Place(panel.rectTransform, 123, 100, 456, 740);
            var head = UIKit.Text("Title", panel.transform, "증거 카드  ·  EVIDENCE", 25, ScarsPalette.Parchment, TextAnchor.MiddleLeft, true);
            Place(head.rectTransform, panel.rectTransform, 20, 690, 416, 41);
            var sub = UIKit.Text("Sub", panel.transform, "사건 수첩에 기록된 단서", 17, ScarsPalette.Gold);
            Place(sub.rectTransform, panel.rectTransform, 20, 655, 416, 32);
            _evidenceList = UIKit.Rect("List", panel.transform);
            Place(_evidenceList, panel.rectTransform, 18, 16, 420, 630);
            UIKit.VerticalList(_evidenceList, 6f).childAlignment = TextAnchor.UpperLeft;
        }

        void BuildEvidenceDetail(RectTransform r)
        {
            var paper = UIKit.Image("UI04_EvidenceDetail", r, ScarsArt.PanelPaper, new Color32(229, 209, 178, 255), true);
            Place(paper.rectTransform, 598, 640, 1199, 200);
            var p = paper.rectTransform;
            var band = UIKit.Image("Heading", p, (Sprite)null, NameBand);
            Place(band.rectTransform, p, 12, 140, 1175, 50);
            _evidenceTitle = UIKit.Text("Title", band.transform, "", 24, ScarsPalette.Parchment, TextAnchor.MiddleLeft, true);
            UIKit.Stretch(_evidenceTitle.rectTransform, 18f, 2f);
            _evidenceStatus = UIKit.Text("Status", band.transform, "", 18, ScarsPalette.Gold, TextAnchor.MiddleRight);
            UIKit.Stretch(_evidenceStatus.rectTransform, 18f, 2f);
            var photo = UIKit.Image("Photo", p, (Sprite)null, PhotoBack);
            Place(photo.rectTransform, p, 20, 12, 170, 120);
            _evidenceImage = UIKit.Image("Image", photo.transform, (Sprite)null, Color.white);
            _evidenceImage.preserveAspect = true;
            UIKit.Stretch(_evidenceImage.rectTransform, 4f, 4f);
            _evidenceTemporary = UIKit.TemporaryLabel(_evidenceImage);
            _evidenceBody = UIKit.Text("Body", p, "", 21, ScarsPalette.Ink, TextAnchor.UpperLeft);
            FitText(_evidenceBody, 17f);
            Place(_evidenceBody.rectTransform, p, 210, 12, 970, 122);
        }

        // 열 때마다: 수첩에 있는 단서(도구 제외)를 얻은 순서로
        void RefreshEvidence()
        {
            if (_closeButton != null) _closeButton.gameObject.SetActive(CanClose);
            if (_evidenceList == null) return;
            UIKit.DestroyChildren(_evidenceList);
            var flow = Flow;
            var db = flow != null ? flow.Database : null;
            var cards = new List<ClueCardData>();
            if (db != null)
            {
                var held = flow.State.Clues.All;
                for (int i = 0; i < held.Count; i++)
                {
                    var card = db.Find<ClueCardData>(held[i]);
                    if (card != null && card.Kind == ClueKind.Clue) cards.Add(card);
                }
            }
            foreach (var card in cards)
            {
                var c = card;
                var button = UIKit.Button("Evidence", _evidenceList, c.Title, () => ShowEvidence(c), 18);
                button.image.color = EvidenceItem;
                var label = UIKit.LabelOf(button);
                label.alignment = UIKit.Align(TextAnchor.MiddleLeft);
                label.rectTransform.offsetMin = new Vector2(16f, 4f);
                UIKit.Height(button, 60f);
            }
            if (cards.Count == 0)
            {
                var none = UIKit.Text("None", _evidenceList, "아직 기록된 단서가 없다.", 18, new Color(1f, 1f, 1f, 0.4f));
                UIKit.Height(none, 60f);
            }

            var current = cards.Find(c => c.Id == _evidenceSelected);
            ShowEvidence(current != null ? current : cards.Count > 0 ? cards[0] : null);
        }

        void ShowEvidence(ClueCardData card)
        {
            _evidenceSelected = card != null ? card.Id : null;
            _evidenceTitle.text = card != null ? card.Title : "선택한 증거 없음";
            _evidenceStatus.text = card == null ? "" : IsUpgradeCard(card.Id) ? "감식 완료" : "관찰";
            _evidenceBody.text = card != null ? card.Description : "";
            _evidenceImage.sprite = card != null ? card.Image : null;
            _evidenceImage.enabled = _evidenceImage.sprite != null;
            _evidenceTemporary.SetActive(_evidenceImage.enabled && card.ImageIsTemporary);
        }

        bool IsUpgradeCard(string clueId)
        {
            var db = Flow != null ? Flow.Database : null;
            if (db == null) return false;
            foreach (var inspectable in db.All<InspectableData>())
                if (inspectable.IsUpgradeClue(clueId)) return true;
            return false;
        }

        void CloseFromButton()
        {
            var flow = Flow;
            if (flow != null && CanClose && flow.Screens.Contains(this)) flow.Screens.Close(this);
        }

        void StyleSlot(HypothesisSlotView slot)
        {
            if (slot == null) return;
            var rt = (RectTransform)slot.transform;
            rt.sizeDelta = new Vector2(SlotWidth, 190f);
            var image = slot.GetComponent<Image>();
            if (image != null && skin != null && skin.SlotSprite != null) { image.sprite = skin.SlotSprite; Slice(image); }
            foreach (var text in slot.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = text.name == "Title" ? ScarsPalette.Burgundy : ScarsPalette.Ink;
                text.font = text.name == "Title" ? ScarsArt.Bold : ScarsArt.Regular;
                if (text.name == "Title") continue;
                // 제목 아래에 긴 표현이 들어가도록
                text.margin = new Vector4(24f, 58f, 24f, 20f);
                FitText(text, 20f);
            }
        }

        // 손패 카드 한 장 (UI04 카드 크기·종이 그림·잉크 글자)
        void StyleCard(HypothesisCardView view)
        {
            ((RectTransform)view.transform).sizeDelta = new Vector2(185f, 120f);
            foreach (var image in view.GetComponentsInChildren<Image>(true)) Slice(image);
            foreach (var text in view.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = ScarsArt.Regular;
                text.color = ScarsPalette.Ink;
                text.margin = new Vector4(22f, 6f, 22f, 6f);
                FitText(text, 16f);
            }
        }

        // 칸을 넘으면 지금 크기에서 min까지 줄인다
        static void FitText(TMP_Text text, float min)
        {
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = min;
            text.enableAutoSizing = true;
        }

        static void Slice(Image image)
        {
            if (image.sprite != null && image.sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        }

        // 한글 글꼴 (이미 바꾼 슬롯 제목의 굵은 글꼴은 그대로)
        static void ApplyFont(Transform parent)
        {
            foreach (var text in parent.GetComponentsInChildren<TMP_Text>(true))
                if (text.font != ScarsArt.Bold) text.font = ScarsArt.Regular;
        }

        // 1920×1080 화면 좌표(왼쪽 아래 기준)를 Root 가운데 기준 배치로
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w * rt.pivot.x - UIKit.ReferenceWidth / 2f,
                y + h * rt.pivot.y - UIKit.ReferenceHeight / 2f);
        }

        // 부모 안의 좌표(부모 왼쪽 아래 기준)
        static void Place(RectTransform rt, RectTransform parent, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + w * rt.pivot.x, y + h * rt.pivot.y);
        }
    }
}
