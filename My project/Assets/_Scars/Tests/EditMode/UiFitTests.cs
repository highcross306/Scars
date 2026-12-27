using System.IO;
using System.Linq;
using NUnit.Framework;
using Scars.UI.Kit;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.Tests
{
    // 화면 크기 대응 · 아이콘 버튼 배치
    public class UiFitTests
    {
        static GameObject[] Prefabs()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Scars/Prefabs" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        }

        [Test]
        public void CanvasScalers_Expand_From1920x1080()
        {
            foreach (var prefab in Prefabs())
            foreach (var s in prefab.GetComponentsInChildren<CanvasScaler>(true).Where(c => c.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize))
            {
                Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, s.screenMatchMode, prefab.name);
                Assert.AreEqual(new Vector2(1920f, 1080f), s.referenceResolution, prefab.name);
            }
            foreach (var scene in Directory.GetFiles("Assets/_Scars/Scenes", "*.unity"))
            {
                var text = File.ReadAllText(scene);
                if (!text.Contains("m_UiScaleMode: 1")) continue;
                StringAssert.Contains("m_ScreenMatchMode: 1", text, scene);
                StringAssert.DoesNotContain("m_ScreenMatchMode: 0", text, scene);
            }
        }

        [Test]
        public void UIKitCanvas_Expands()
        {
            // EventSystem이 이미 있으면 새로 만들지 않는다 (편집 모드에서는 DontDestroyOnLoad를 못 쓴다)
            var events = new GameObject("ES", typeof(UnityEngine.EventSystems.EventSystem));
            var canvas = UIKit.Canvas("T", null, 0);
            try { Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, canvas.GetComponent<CanvasScaler>().screenMatchMode); }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
                Object.DestroyImmediate(events);
            }
        }

        [Test]
        public void IconButtons_IconAndLabelGrouped_InsideOrnament()
        {
            int count = 0;
            foreach (var prefab in Prefabs())
            foreach (var b in prefab.GetComponentsInChildren<Button>(true))
            {
                var icon = b.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name == "Icon");
                if (icon == null) continue;
                count++;
                var where = prefab.name + "/" + b.name;
                var content = b.transform.Find("Content") as RectTransform;
                Assert.IsNotNull(content, where + ": 아이콘·글자 묶음");
                Assert.AreSame(content, icon.transform.parent, where);
                Assert.GreaterOrEqual(content.offsetMin.x, UIKit.ButtonOrnamentInset, where + ": 귀퉁이 문양 안쪽");
                Assert.LessOrEqual(content.offsetMax.x, -UIKit.ButtonOrnamentInset, where);
                var layout = content.GetComponent<HorizontalLayoutGroup>();
                Assert.AreEqual(TextAnchor.MiddleCenter, layout.childAlignment, where + ": 가운데");
                var label = content.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    Assert.AreEqual(0, icon.transform.GetSiblingIndex(), where + ": 아이콘이 먼저");
                    Assert.IsFalse(label.text.StartsWith(" "), where + ": 공백으로 자리를 맞추지 않는다");
                }
            }
            Assert.Greater(count, 0);
        }

        [Test]
        public void UIKitAddIcon_GroupsIconWithLabel()
        {
            var parent = new GameObject("P", typeof(RectTransform));
            try
            {
                var button = UIKit.Button("B", parent.transform, "닫기", null);
                var icon = UIKit.AddIcon(button, null, 26f);
                Assert.AreEqual("Content", icon.transform.parent.name);
                Assert.AreSame(icon.transform.parent, UIKit.LabelOf(button).transform.parent);
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
