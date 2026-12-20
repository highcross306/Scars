using NUnit.Framework;
using Scars.Core;

namespace Scars.Tests
{
    // 편지 5상태 (FINAL v1.0): NOT_FOUND → FOUND → HIDDEN·PUBLIC, HIDDEN → PUBLIC·DESTROYED
    public class LetterStateTests
    {
        static GameState Found(bool investigating = true)
        {
            var state = new GameState("letter");
            state.InvestigationOpen = true;
            Assert.IsTrue(state.ApplyLetter(LetterEvent.Discover));
            state.InvestigationOpen = investigating;
            return state;
        }

        [Test]
        public void StartsNotFound()
        {
            Assert.AreEqual(LetterState.NotFound, new GameState("letter").Letter);
        }

        [Test]
        public void GettingLetterCard_Finds()
        {
            var state = new GameState("letter");
            LetterState? changed = null;
            state.LetterChanged += s => changed = s;
            state.Clues.Add("letter");
            Assert.AreEqual(LetterState.Found, state.Letter);
            Assert.AreEqual(LetterState.Found, changed);
        }

        [Test]
        public void Discover_GivesCard_OnlyWhileInvestigating()
        {
            var closed = new GameState("letter");
            Assert.IsFalse(closed.ApplyLetter(LetterEvent.Discover));

            var state = Found();
            Assert.AreEqual(LetterState.Found, state.Letter);
            Assert.IsTrue(state.Clues.Has("letter"));
        }

        [Test]
        public void Hide_OnlyWhileInvestigating()
        {
            var after = Found(investigating: false);
            Assert.IsFalse(after.ApplyLetter(LetterEvent.Hide));
            Assert.AreEqual(LetterState.Found, after.Letter);

            var during = Found();
            Assert.IsTrue(during.ApplyLetter(LetterEvent.Hide));
            Assert.AreEqual(LetterState.Hidden, during.Letter);
            Assert.IsTrue(during.Clues.Has("letter"), "숨겨도 카드는 가지고 있다");
        }

        [Test]
        public void Found_AfterInvestigation_CanOnlyPublish()
        {
            var state = Found(investigating: false);
            Assert.IsFalse(state.CanApplyLetter(LetterEvent.Accept));
            Assert.IsFalse(state.CanApplyLetter(LetterEvent.Decline));
            Assert.IsTrue(state.ApplyLetter(LetterEvent.Publish));
            Assert.AreEqual(LetterState.Public, state.Letter);
        }

        [Test]
        public void Hidden_Decline_Publishes()
        {
            var state = Found();
            state.ApplyLetter(LetterEvent.Hide);
            state.InvestigationOpen = false;
            Assert.IsTrue(state.ApplyLetter(LetterEvent.Decline));
            Assert.AreEqual(LetterState.Public, state.Letter);
        }

        [Test]
        public void Hidden_Accept_DestroysAndRemovesCard()
        {
            var state = Found();
            state.ApplyLetter(LetterEvent.Hide);
            state.InvestigationOpen = false;
            Assert.IsTrue(state.ApplyLetter(LetterEvent.Accept));
            Assert.AreEqual(LetterState.Destroyed, state.Letter);
            Assert.IsFalse(state.Clues.Has("letter"));
            Assert.IsFalse(state.Clues.Add("letter"), "파기한 편지는 다시 얻을 수 없다");
        }

        [Test]
        public void PublicAndDestroyed_AreFinal()
        {
            var pub = Found();
            pub.ApplyLetter(LetterEvent.Publish);
            foreach (LetterEvent e in System.Enum.GetValues(typeof(LetterEvent)))
                Assert.IsFalse(pub.ApplyLetter(e), e.ToString());

            var gone = Found();
            gone.ApplyLetter(LetterEvent.Hide);
            gone.ApplyLetter(LetterEvent.Accept);
            gone.InvestigationOpen = true;
            foreach (LetterEvent e in System.Enum.GetValues(typeof(LetterEvent)))
                Assert.IsFalse(gone.ApplyLetter(e), e.ToString());
        }

        [Test]
        public void NoLetterId_CardAddDoesNothing()
        {
            var state = new GameState();
            state.Clues.Add("letter");
            Assert.AreEqual(LetterState.NotFound, state.Letter);
        }
    }
}
