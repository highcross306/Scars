using NUnit.Framework;
using Scars.Core;

namespace Scars.Tests
{
    public class ConditionTests
    {
        static Condition Make(string[] flags = null, string[] clues = null)
        {
            return new Condition { requiredFlags = flags ?? new string[0], requiredClueIds = clues ?? new string[0] };
        }

        [Test]
        public void Empty_IsAlwaysMet()
        {
            Assert.IsTrue(Make().IsMet(new GameState()));
            Assert.IsTrue(Make().IsMet(null));
        }

        [Test]
        public void RequiredFlag_MetOnlyWhenSet()
        {
            var c = Make(flags: new[] { "f" });
            var state = new GameState();

            Assert.IsFalse(c.IsMet(state));
            state.SetFlag("f");
            Assert.IsTrue(c.IsMet(state));
        }

        [Test]
        public void RequiredClue_MetOnlyWhenOwned()
        {
            var c = Make(clues: new[] { "c" });
            var state = new GameState();

            Assert.IsFalse(c.IsMet(state));
            state.Clues.Add("c");
            Assert.IsTrue(c.IsMet(state));
        }

        [Test]
        public void AllRequirements_MustBeMet()
        {
            var c = Make(new[] { "f1", "f2" }, new[] { "c" });
            var state = new GameState();
            state.SetFlag("f1");
            state.Clues.Add("c");

            Assert.IsFalse(c.IsMet(state));
            state.SetFlag("f2");
            Assert.IsTrue(c.IsMet(state));
        }

        [Test]
        public void EmptyEntries_AreIgnored()
        {
            var c = Make(new[] { "", null }, new[] { "" });

            Assert.IsTrue(c.IsMet(new GameState()));
        }

        [Test]
        public void NullArrays_AreTreatedAsEmpty()
        {
            var c = new Condition { requiredFlags = null, requiredClueIds = null };

            Assert.IsTrue(c.IsMet(new GameState()));
        }

        [Test]
        public void NullState_WithRequirement_IsNotMet()
        {
            Assert.IsFalse(Make(flags: new[] { "f" }).IsMet(null));
            Assert.IsFalse(Make(clues: new[] { "c" }).IsMet(null));
        }

        [Test]
        public void AnyOfClueIds_NeedsOne()
        {
            var c = new Condition { anyOfClueIds = new[] { "will", "will-damaged", "" } };
            var state = new GameState();
            Assert.IsFalse(c.IsMet(state));
            state.Clues.Add("will-damaged");
            Assert.IsTrue(c.IsMet(state));
        }

        [Test]
        public void AnyOfClueIds_OnlyBlanks_Ignored()
        {
            Assert.IsTrue(new Condition { anyOfClueIds = new[] { "" } }.IsMet(new GameState()));
        }

        [Test]
        public void ForbiddenClueIdsAndFlags_Block()
        {
            var c = new Condition { forbiddenClueIds = new[] { "wire-deep" }, forbiddenFlags = new[] { "f" } };
            var state = new GameState();
            Assert.IsTrue(c.IsMet(state));
            Assert.IsTrue(c.IsMet(null));
            state.Clues.Add("wire-deep");
            Assert.IsFalse(c.IsMet(state));
            var other = new GameState();
            other.SetFlag("f");
            Assert.IsFalse(c.IsMet(other));
        }

        [Test]
        public void LetterStates_MatchAny()
        {
            var c = new Condition { letterStates = new[] { LetterState.Hidden, LetterState.Public } };
            var state = new GameState("letter");
            Assert.IsFalse(c.IsMet(state));
            Assert.IsFalse(c.IsMet(null));
            state.Clues.Add("letter");
            state.InvestigationOpen = true;
            state.ApplyLetter(LetterEvent.Hide);
            Assert.IsTrue(c.IsMet(state));
        }

        // FINAL v1.0 A 가설: wire_base AND (will_base OR will_a) AND NOT wire_deep
        [Test]
        public void HypothesisA_EvidenceGate()
        {
            var a = new Condition
            {
                requiredClueIds = new[] { "clue-pianowire" },
                anyOfClueIds = new[] { "clue-will", "clue-will-damaged" },
                forbiddenClueIds = new[] { "clue-pianowire-friction" },
            };
            var state = new GameState();
            state.Clues.Add("clue-pianowire");
            Assert.IsFalse(a.IsMet(state));
            state.Clues.Add("clue-will");
            Assert.IsTrue(a.IsMet(state));
            state.Clues.Upgrade("clue-will", "clue-will-staged");
            Assert.IsFalse(a.IsMet(state), "will_b는 A 증거가 아니다");

            var deep = new GameState();
            deep.Clues.Add("clue-pianowire");
            deep.Clues.Add("clue-will-damaged");
            deep.Clues.Upgrade("clue-pianowire", "clue-pianowire-friction");
            Assert.IsFalse(a.IsMet(deep));
        }
    }
}
