using System.Linq;
using NUnit.Framework;
using Scars.UI.Kit;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    // 7단계: 모든 글자는 TextMeshPro, 글꼴은 나눔명조 TMP 에셋 (한자 殘痕은 대체 글꼴)
    public class TextMeshProTests
    {
        static GameObject[] Prefabs()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Scars/Prefabs" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        }

        [Test]
        public void Prefabs_HaveNoLegacyText_AndUseNanum()
        {
            foreach (var prefab in Prefabs())
            {
                Assert.IsEmpty(prefab.GetComponentsInChildren<UnityEngine.UI.Text>(true), prefab.name + ": uGUI Text가 남아 있다");
                foreach (var text in prefab.GetComponentsInChildren<TMP_Text>(true))
                {
                    Assert.IsNotNull(text.font, prefab.name + "/" + text.name);
                    StringAssert.StartsWith("NanumMyeongjo", text.font.name, prefab.name + "/" + text.name);
                }
            }
        }

        [Test]
        public void Theme_Fonts_AreNanum_WithBoldWeight_AndHanjaFallback()
        {
            var regular = ScarsArt.Regular;
            var bold = ScarsArt.Bold;
            Assert.AreEqual("NanumMyeongjo-Regular SDF", regular.name);
            Assert.AreEqual("NanumMyeongjo-Bold SDF", bold.name);
            Assert.AreSame(bold, regular.fontWeightTable[7].regularTypeface, "<b>는 굵은 글꼴 에셋");
            Assert.AreSame(regular, TMP_Settings.defaultFontAsset);
            foreach (var font in new[] { regular, bold })
            {
                Assert.IsTrue(font.HasCharacters("가설 수첩 조사 정밀 감식 판별 0123456789"), font.name);
                Assert.IsTrue(font.fallbackFontAssetTable.Any(f => f != null && f.HasCharacters("殘痕")), font.name + " 한자 대체");
            }
        }

        [Test]
        public void UIKit_Text_IsTextMeshPro()
        {
            var parent = new GameObject("Parent", typeof(RectTransform));
            try
            {
                var text = UIKit.Text("T", parent.transform, "글자", 20, Color.white, TextAnchor.UpperLeft, true);
                Assert.IsInstanceOf<TextMeshProUGUI>(text);
                Assert.AreSame(ScarsArt.Bold, text.font);
                Assert.AreEqual(TextAlignmentOptions.TopLeft, text.alignment);
                Assert.IsTrue(text.enableWordWrapping);
                Assert.AreEqual(TextOverflowModes.Truncate, text.overflowMode);
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
