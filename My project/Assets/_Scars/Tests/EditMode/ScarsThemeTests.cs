using TMPro;
using NUnit.Framework;
using Scars.UI.Kit;
using UnityEngine;

namespace Scars.Tests
{
    // UI 테마 에셋(Resources/ScarsTheme): 화면 코드가 쓰는 그림·글꼴 칸이 모두 채워져 있어야 한다
    public class ScarsThemeTests
    {
        [Test]
        public void ThemeAsset_Loads_AllSlotsFilled()
        {
            var theme = Resources.Load<ScarsTheme>(ScarsTheme.ResourcePath);
            Assert.IsNotNull(theme, "Resources/ScarsTheme.asset");
            foreach (var prop in typeof(ScarsTheme).GetProperties())
            {
                if (prop.PropertyType != typeof(Sprite) && prop.PropertyType != typeof(TMP_FontAsset)) continue;
                Assert.IsTrue((Object)prop.GetValue(theme) != null, "빈 칸: " + prop.Name);
            }
        }

        [Test]
        public void ScarsArt_ReadsTheme()
        {
            var theme = Resources.Load<ScarsTheme>(ScarsTheme.ResourcePath);
            Assert.AreSame(theme.PanelDark, ScarsArt.PanelDark);
            Assert.AreSame(theme.TimerDanger, ScarsArt.TimerDanger);
            Assert.AreSame(theme.BoldFont, ScarsArt.Bold);
        }
    }
}
