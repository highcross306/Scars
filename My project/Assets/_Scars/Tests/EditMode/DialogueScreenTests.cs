using NUnit.Framework;
using Scars.Core;
using Scars.Data;
using Scars.Dialogue;
using Scars.UI;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    // 대화창·대화 배경이 언제 넘어가고 언제 남는지
    public class DialogueScreenTests
    {
        [Test]
        public void Keys_IgnoredWhileScreenOpen()
        {
            var flow = new GameFlow(null);
            Assert.IsTrue(DialogueView.AcceptsKeys(flow));
            flow.Screens.Push(new FakeScreen("pause"));
            Assert.IsFalse(DialogueView.AcceptsKeys(flow));
            flow.Screens.Back();
            Assert.IsTrue(DialogueView.AcceptsKeys(flow));
        }

        [TestCase(0f, 3f)]
        [TestCase(1f, 2f)]
        [TestCase(10f, 0f)]
        public void BgmAfterTimeout_CountsFromTimeoutSound(float since, float delay)
        {
            Assert.AreEqual(delay, Scars.Audio.GameSoundDirector.BgmDelay(since), 0.001f);
        }

        [Test]
        public void Backdrop_StaysUntilFinishedDialogueIsCleared()
        {
            var data = AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/_Scars/Data/Dialogue/dlg-p2-roy.asset");
            Assert.IsNotNull(data.Background);
            var runner = new DialogueRunner();
            runner.Start(data, new GameState());
            var shown = DialogueBackdrop.SpriteFor(runner, null);
            Assert.AreSame(data.Background, shown);

            for (int i = 0; i < 20 && !runner.IsFinished; i++)
                if (runner.HasChoices) runner.Choose(0); else runner.Advance();

            Assert.IsTrue(runner.IsFinished);
            Assert.AreSame(shown, DialogueBackdrop.SpriteFor(runner, shown));
            Assert.IsNull(DialogueBackdrop.SpriteFor(null, shown));
        }
    }
}
