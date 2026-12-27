using System.Collections.Generic;
using Scars.Controls;
using Scars.Core;
using Scars.Data;
using Scars.UI.Kit;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace Scars.UI
{
    // 인물 일지 (C). 열고 닫기는 ScreenStack이 부른다 (InputRouter 칸에 넣는다)
    // 배치·그림·글꼴은 프리팹 Prefabs/UI/CharacterJournalView에서 고친다 (사건 수첩과 같은 틀, 씬 3곳이 같은 프리팹)
    // 왼쪽 인물 목록, 오른쪽 초상화 + 이름·역할·신원·인상 + 조건을 만족한 메모
    // 지금은 데이터베이스의 모든 인물을 보인다 (프로필 카드를 언제 주는지는 미결). id가 test-로 시작하는 시험용 인물은 뺀다
    public class CharacterJournalView : MonoBehaviour, IScreen
    {
        public bool CanClose => true;

        public string PauseReason => "journal";

        [SerializeField] Button closeButton;
        [SerializeField] RectTransform list;
        [Tooltip("인물 목록 한 줄 견본 (Templates 아래 꺼진 칸). 자식 FaceFrame/Face에 얼굴 사진")]
        [SerializeField] Button entryTemplate;
        [SerializeField] GameObject detail;
        [SerializeField] TMP_Text empty;
        [SerializeField] Image portrait;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text role;
        [SerializeField] TMP_Text body;
        string _selected;

        static GameFlow Flow => GameSession.Flow;

        void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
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
            UIKit.DestroyChildren(list);
            var profiles = Profiles(Flow);
            foreach (var profile in profiles)
            {
                var p = profile;
                var button = Instantiate(entryTemplate, list);
                button.name = "Entry";
                button.onClick.AddListener(() => Select(p));
                var text = UIKit.LabelOf(button);
                text.text = p.DisplayName;
                // 왼쪽 얼굴 사진 (공식 인물 원본 = 얼굴 클로즈업)
                var faceSprite = p.Face != null ? p.Face : p.Portrait;
                var frame = (RectTransform)button.transform.Find("FaceFrame");
                frame.gameObject.SetActive(faceSprite != null);
                if (faceSprite != null)
                {
                    // 얼굴 부분(그림 위쪽)만 잘라 낸 그림을 쓴다. RectMask2D로 가리면 처음 열 때 에디터가
                    // 잘라 내기용 셰이더를 컴파일하는 동안 화면이 청록색으로 번쩍여서 마스크를 쓰지 않는다
                    frame.Find("Face").GetComponent<Image>().sprite = FaceCrop(faceSprite, frame.sizeDelta);
                    text.rectTransform.offsetMin = new Vector2(76f, 4f);
                }
                else text.rectTransform.offsetMin = new Vector2(20f, 4f);
            }

            var current = profiles.Find(p => p.Id == _selected);
            if (current != null) Select(current);
            else if (profiles.Count > 0) Select(profiles[0]);
            else
            {
                detail.SetActive(false);
                empty.gameObject.SetActive(true);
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
            detail.SetActive(true);
            empty.gameObject.SetActive(false);
            portrait.sprite = profile.Portrait;
            portrait.enabled = profile.Portrait != null;
            nameText.text = profile.DisplayName;
            role.text = profile.Role;

            var flow = Flow;
            var state = flow != null ? flow.State : null;
            var sb = new System.Text.StringBuilder();
            Paragraph(sb, "신원", profile.Identity);
            Paragraph(sb, "인상", profile.Impression);
            bool memoHeader = false;
            foreach (var memo in profile.Memos)
            {
                if (memo == null || string.IsNullOrEmpty(memo.Text)) continue;
                if (memo.Condition != null && !memo.Condition.IsMet(state)) continue;
                if (!memoHeader) { sb.Append("<b>메모</b>\n"); memoHeader = true; }
                sb.Append("· ").Append(memo.Text).Append('\n');
            }
            body.text = sb.Length > 0 ? sb.ToString().TrimEnd() : "아직 알아낸 것이 없다.";
        }

        static void Paragraph(System.Text.StringBuilder sb, string heading, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            sb.Append("<b>").Append(heading).Append("</b>\n").Append(text).Append("\n\n");
        }
    }
}
