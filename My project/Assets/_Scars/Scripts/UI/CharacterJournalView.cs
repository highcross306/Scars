using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.UI
{
    // 인물 일지 (C). 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 씬에 놓인 자리 표시 패널을 처음 열 때 차지해 화면을 코드로 만든다 (사건 수첩과 같은 틀)
    // 왼쪽 인물 목록, 오른쪽 초상화 + 이름·역할·신원·인상 + 조건을 만족한 메모
    // 지금은 데이터베이스의 모든 인물을 보인다 (프로필 카드를 언제 주는지는 미결). id가 test-로 시작하는 시험용 인물은 뺀다
    public class CharacterJournalView : MonoBehaviour, IScreen
    {
        const int SortingOrder = 30;

        public bool CanClose => true;

        public string PauseReason => "journal";

        bool _built;
        RectTransform _list;
        GameObject _detail;
        Text _empty;
        Image _portrait;
        Text _name;
        Text _role;
        Text _body;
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

            var header = UIKit.Text("Header", frame.transform, "殘痕  |  인물 일지", 34, ScarsPalette.Gold, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(header, 0.03f, 0.89f, 0.7f, 0.97f);
            var close = UIKit.Button("Close", frame.transform, "닫기 [C]", () => CloseSelf(), 20);
            UIKit.Anchor(close, 0.86f, 0.9f, 0.97f, 0.96f);
            UIKit.AddIcon(close, ScarsArt.IconClose, 26f);

            var left = UIKit.Rect("ListColumn", frame.transform);
            UIKit.Anchor(left, 0.03f, 0.12f, 0.25f, 0.87f);
            var leftTitle = UIKit.Text("ListTitle", left, "인물", 24, ScarsPalette.Gold, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(leftTitle, 0f, 0.93f, 1f, 1f);
            _list = UIKit.Rect("List", left);
            UIKit.Anchor(_list, 0f, 0f, 1f, 0.92f);
            UIKit.VerticalList(_list, 6f).childAlignment = TextAnchor.UpperLeft;

            var paper = UIKit.Image("Detail", frame.transform, ScarsArt.PanelPaper, Color.white, true);
            UIKit.Anchor(paper, 0.27f, 0.12f, 0.97f, 0.87f);
            _detail = new GameObject("Content", typeof(RectTransform));
            _detail.transform.SetParent(paper.transform, false);
            UIKit.Stretch((RectTransform)_detail.transform);
            var d = _detail.transform;

            var portraitFrame = UIKit.Image("PortraitFrame", d, (Sprite)null, new Color(0f, 0f, 0f, 0.18f));
            UIKit.Anchor(portraitFrame, 0.04f, 0.06f, 0.4f, 0.94f);
            _portrait = UIKit.Image("Portrait", portraitFrame.transform, (Sprite)null, Color.white);
            _portrait.preserveAspect = true;
            UIKit.Stretch(_portrait.rectTransform, 10f, 10f);

            _name = UIKit.Text("Name", d, "", 36, ScarsPalette.Ink, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(_name, 0.44f, 0.84f, 0.96f, 0.94f);
            _role = UIKit.Text("Role", d, "", 21, ScarsPalette.Burgundy, TextAnchor.MiddleLeft, true);
            UIKit.Anchor(_role, 0.44f, 0.77f, 0.96f, 0.84f);
            _body = UIKit.Text("Body", d, "", 20, ScarsPalette.Ink, TextAnchor.UpperLeft);
            UIKit.Anchor(_body, 0.44f, 0.06f, 0.96f, 0.75f);

            _empty = UIKit.Text("Empty", paper.transform, "아직 기록한 인물이 없다.", 26, ScarsPalette.InkFaint, TextAnchor.MiddleCenter);
            UIKit.Stretch(_empty.rectTransform, 40f, 40f);

            var keys = UIKit.Text("Keys", frame.transform, "[C] 닫기    [Tab] 사건 수첩    [ESC] 메뉴", 18,
                ScarsPalette.Gold, TextAnchor.MiddleRight);
            UIKit.Anchor(keys, 0.5f, 0.03f, 0.97f, 0.1f);
        }

        void CloseSelf()
        {
            var flow = Flow;
            if (flow != null && flow.Screens.Contains(this)) flow.Screens.Close(this);
            else Close();
        }

        static List<CharacterProfileData> Profiles(GameFlow flow)
        {
            var list = new List<CharacterProfileData>();
            if (flow == null || flow.Database == null) return list;
            foreach (var profile in flow.Database.All<CharacterProfileData>())
                if (profile != null && !profile.Id.StartsWith("test-")) list.Add(profile);
            return list;
        }

        void Refresh()
        {
            UIKit.DestroyChildren(_list);
            var profiles = Profiles(Flow);
            foreach (var profile in profiles)
            {
                var p = profile;
                var button = UIKit.Button("Entry", _list, p.displayName, () => Select(p), 20);
                var text = UIKit.LabelOf(button);
                text.alignment = TextAnchor.MiddleLeft;
                UIKit.Height(button, 72f);
                // 왼쪽 얼굴 사진 (공식 인물 원본 = 얼굴 클로즈업)
                var faceSprite = p.face != null ? p.face : p.portrait;
                if (faceSprite != null)
                {
                    var frame = UIKit.Image("FaceFrame", button.transform, (Sprite)null, new Color(0f, 0f, 0f, 0.35f));
                    var fr = frame.rectTransform;
                    fr.anchorMin = fr.anchorMax = new Vector2(0f, 0.5f);
                    fr.pivot = new Vector2(0f, 0.5f);
                    fr.sizeDelta = new Vector2(54f, 58f);
                    fr.anchoredPosition = new Vector2(10f, 0f);
                    // 얼굴 부분(그림 위쪽)만 잘라 낸 그림을 쓴다. RectMask2D로 가리면 처음 열 때 에디터가
                    // 잘라 내기용 셰이더를 컴파일하는 동안 화면이 청록색으로 번쩍여서 마스크를 쓰지 않는다
                    var face = UIKit.Image("Face", fr, FaceCrop(faceSprite, fr.sizeDelta), Color.white);
                    UIKit.Stretch(face.rectTransform);
                    text.rectTransform.offsetMin = new Vector2(76f, 4f);
                }
                else text.rectTransform.offsetMin = new Vector2(20f, 4f);
            }

            var current = profiles.Find(p => p.Id == _selected);
            if (current != null) Select(current);
            else if (profiles.Count > 0) Select(profiles[0]);
            else
            {
                _detail.SetActive(false);
                _empty.gameObject.SetActive(true);
            }
        }

        // 그림 위쪽을 칸 비율(가로 꽉 채움)로 잘라 낸 그림. 인물마다 한 번만 만든다
        static readonly Dictionary<Sprite, Sprite> FaceCrops = new Dictionary<Sprite, Sprite>();

        static Sprite FaceCrop(Sprite source, Vector2 box)
        {
            if (FaceCrops.TryGetValue(source, out var cached) && cached != null) return cached;
            var r = source.rect;
            float h = Mathf.Min(r.height, r.width * box.y / box.x);
            var crop = new Rect(r.x, r.yMax - h, r.width, h);
            var sprite = Sprite.Create(source.texture, crop, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
            sprite.name = source.name + "_Face";
            FaceCrops[source] = sprite;
            return sprite;
        }

        void Select(CharacterProfileData profile)
        {
            _selected = profile.Id;
            _detail.SetActive(true);
            _empty.gameObject.SetActive(false);
            _portrait.sprite = profile.portrait;
            _portrait.enabled = profile.portrait != null;
            _name.text = profile.displayName;
            _role.text = profile.role;

            var flow = Flow;
            var state = flow != null ? flow.State : null;
            var sb = new System.Text.StringBuilder();
            Paragraph(sb, "신원", profile.identity);
            Paragraph(sb, "인상", profile.impression);
            bool memoHeader = false;
            foreach (var memo in profile.memos)
            {
                if (memo == null || string.IsNullOrEmpty(memo.text)) continue;
                if (memo.condition != null && !memo.condition.IsMet(state)) continue;
                if (!memoHeader) { sb.Append("<b>메모</b>\n"); memoHeader = true; }
                sb.Append("· ").Append(memo.text).Append('\n');
            }
            _body.text = sb.Length > 0 ? sb.ToString().TrimEnd() : "아직 알아낸 것이 없다.";
        }

        static void Paragraph(System.Text.StringBuilder sb, string heading, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            sb.Append("<b>").Append(heading).Append("</b>\n").Append(text).Append("\n\n");
        }
    }
}
