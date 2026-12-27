using System.Linq;
using NUnit.Framework;
using Scars.Data;
using Scars.UI.Kit;
using UnityEditor;

namespace Scars.Tests
{
    // 데이터(대사·카드·판별 등)에 쓰인 글자는 모두 글꼴 에셋에 미리 담겨 있다
    // (빠지면 실행 중 동적 그림에 더해져 글꼴 에셋이 바뀐다)
    public class GameTextGlyphTests
    {
        [Test]
        public void AllDataCharacters_ArePrebakedInFonts()
        {
            var chars = AssetDatabase.FindAssets("t:DataAsset", new[] { "Assets/_Scars/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<DataAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .SelectMany(a => EditorJsonUtility.ToJson(a))
                .Where(c => c > 127 && !char.IsSurrogate(c))
                .Distinct().ToArray();
            Assert.Greater(chars.Length, 300);
            var text = new string(chars);
            foreach (var font in new[] { ScarsArt.Regular, ScarsArt.Bold })
            {
                font.HasCharacters(text, out var missing, true, false);
                var list = missing == null ? "" : string.Concat(missing.Select(u => char.ConvertFromUtf32((int)u)));
                Assert.IsEmpty(list, font.name + "에 없는 글자");
            }
        }
    }
}
