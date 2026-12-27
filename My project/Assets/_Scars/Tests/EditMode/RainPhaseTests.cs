using System.Linq;
using NUnit.Framework;
using Scars.Data;
using UnityEditor;

namespace Scars.Tests
{
    // 비 소리는 현장 조사(서재) 단계에서만 들린다
    public class RainPhaseTests
    {
        [Test]
        public void OnlyInvestigationPhase_AllowsRain()
        {
            var phases = AssetDatabase.FindAssets("t:PhaseData", new[] { "Assets/_Scars/Data/Phases" })
                .Select(g => AssetDatabase.LoadAssetAtPath<PhaseData>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.GreaterOrEqual(phases.Count, 5);
            foreach (var p in phases)
                Assert.AreEqual(p.Kind == PhaseKind.Investigation, p.RainAudible, p.Id);
        }
    }
}
