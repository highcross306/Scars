using System.Collections.Generic;
using NUnit.Framework;
using Scars.Core;
using Scars.Dialogue;
using UnityEngine;

namespace Scars.Tests
{
    public class DialogueRunnerTests
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        DialogueData MakeDialogue(string start, params DialogueNode[] nodes)
        {
            var dialogue = ScriptableObject.CreateInstance<DialogueData>();
            dialogue.startNodeId = start;
            dialogue.nodes.AddRange(nodes);
            _created.Add(dialogue);
            return dialogue;
        }

        static DialogueNode Node(string id, string next = null, params DialogueChoice[] choices)
        {
            var node = new DialogueNode { id = id, nextId = next };
            node.choices.AddRange(choices);
            return node;
        }

        static DialogueChoice Choice(string next, string[] flags = null, string[] present = null,
            string ending = null, string[] needFlags = null)
        {
            var choice = new DialogueChoice { nextId = next };
            choice.effect.setFlags = flags ?? new string[0];
            choice.effect.endingId = ending;
            choice.presentClueIds = present ?? new string[0];
            choice.condition.requiredFlags = needFlags ?? new string[0];
            return choice;
        }

        static DialogueRunner Run(DialogueData dialogue, GameState state)
        {
            var runner = new DialogueRunner();
            runner.Start(dialogue, state);
            return runner;
        }

        Sprite MakeSprite()
        {
            var tex = new Texture2D(2, 2);
            _created.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            _created.Add(sprite);
            return sprite;
        }

        // ── 대화 배경 ──

        [Test]
        public void Background_UsesDialogueBackground()
        {
            var bg = MakeSprite();
            var d = MakeDialogue("a", Node("a", "b"), Node("b"));
            d.background = bg;
            var r = Run(d, new GameState());

            Assert.AreSame(bg, r.CurrentBackground);
            r.Advance();
            Assert.AreSame(bg, r.CurrentBackground);
        }

        [Test]
        public void Background_NodeChangesIt_FromThatLineOn()
        {
            var first = MakeSprite();
            var second = MakeSprite();
            var b = Node("b", "c");
            b.background = second;
            var d = MakeDialogue("a", Node("a", "b"), b, Node("c"));
            d.background = first;
            var r = Run(d, new GameState());

            Assert.AreSame(first, r.CurrentBackground);
            r.Advance();
            Assert.AreSame(second, r.CurrentBackground);
            r.Advance();
            Assert.AreSame(second, r.CurrentBackground);
        }

        [Test]
        public void Background_NoneOrFinished_Null()
        {
            var d = MakeDialogue("a", Node("a"));
            var r = Run(d, new GameState());
            Assert.IsNull(r.CurrentBackground);

            d.background = MakeSprite();
            r = Run(d, new GameState());
            r.Advance();
            Assert.IsTrue(r.IsFinished);
            Assert.IsNull(r.CurrentBackground);
        }

        [Test]
        public void Start_EntersStartNode()
        {
            var r = Run(MakeDialogue("b", Node("a"), Node("b")), new GameState());

            Assert.AreEqual("b", r.Current.id);
            Assert.IsFalse(r.IsFinished);
        }

        [Test]
        public void Start_WithoutDialogueOrMissingStart_IsFinished()
        {
            Assert.IsTrue(Run(null, new GameState()).IsFinished);
            Assert.IsTrue(Run(MakeDialogue("none", Node("a")), new GameState()).IsFinished);
        }

        [Test]
        public void Advance_FollowsNextIdUntilEnd()
        {
            var r = Run(MakeDialogue("a", Node("a", "b"), Node("b")), new GameState());

            Assert.IsTrue(r.Advance());
            Assert.AreEqual("b", r.Current.id);
            Assert.IsTrue(r.Advance());
            Assert.IsTrue(r.IsFinished);
            Assert.IsFalse(r.Advance());
        }

        [Test]
        public void Advance_RefusedWhileChoicesAreShown()
        {
            var r = Run(MakeDialogue("a", Node("a", "b", Choice("b")), Node("b")), new GameState());

            Assert.IsFalse(r.Advance());
            Assert.AreEqual("a", r.Current.id);
        }

        [Test]
        public void OnEnter_AppliesEffect()
        {
            var node = Node("a");
            node.onEnter.giveClueIds = new[] { "card" };
            node.onEnter.setFlags = new[] { "met" };
            var state = new GameState();

            Run(MakeDialogue("a", node), state);

            Assert.IsTrue(state.Clues.Has("card"));
            Assert.IsTrue(state.HasFlag("met"));
        }

        [Test]
        public void AvailableChoices_HidesChoicesWithUnmetCondition()
        {
            var hidden = Choice("x", needFlags: new[] { "truth" });
            var shown = Choice("y");
            var r = Run(MakeDialogue("a", Node("a", null, hidden, shown)), new GameState());

            CollectionAssert.AreEqual(new[] { shown }, r.AvailableChoices());
        }

        [Test]
        public void AvailableChoices_ShowsChoiceOnceConditionIsMet()
        {
            var state = new GameState();
            state.SetFlag("truth");
            var r = Run(MakeDialogue("a", Node("a", null, Choice("x", needFlags: new[] { "truth" }))), state);

            Assert.AreEqual(1, r.AvailableChoices().Count);
        }

        [Test]
        public void Advance_AllowedWhenEveryChoiceIsHidden()
        {
            var r = Run(MakeDialogue("a", Node("a", "b", Choice("x", needFlags: new[] { "truth" })), Node("b")),
                new GameState());

            Assert.IsTrue(r.Advance());
            Assert.AreEqual("b", r.Current.id);
        }

        [Test]
        public void Choose_IndexIsAmongAvailableChoices()
        {
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("x", needFlags: new[] { "truth" }), Choice("y")),
                Node("x"), Node("y")), new GameState());

            Assert.IsTrue(r.Choose(0));
            Assert.AreEqual("y", r.Current.id);
        }

        [Test]
        public void Choose_AppliesEffectThenMoves()
        {
            var state = new GameState();
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b", flags: new[] { "asked" })), Node("b")), state);

            r.Choose(0);

            Assert.IsTrue(state.HasFlag("asked"));
            Assert.AreEqual("b", r.Current.id);
        }

        [Test]
        public void Choose_OutOfRange_ReturnsFalse()
        {
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b")), Node("b")), new GameState());

            Assert.IsFalse(r.Choose(-1));
            Assert.IsFalse(r.Choose(1));
            Assert.AreEqual("a", r.Current.id);
        }

        [Test]
        public void Choose_ReactionCanLoopBackToSameQuestion()
        {
            // 다른 선택지를 고르면 반응 후 같은 질문으로 돌아와 다시 고르게 하는 구조
            var r = Run(MakeDialogue("q",
                Node("q", null, Choice("answer"), Choice("reaction")),
                Node("reaction", "q"), Node("answer")), new GameState());

            r.Choose(1);
            Assert.AreEqual("reaction", r.Current.id);
            r.Advance();
            Assert.AreEqual("q", r.Current.id);
        }

        [Test]
        public void Choose_WithEnding_RaisesEndingAndFinishes()
        {
            var state = new GameState();
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b", flags: new[] { "f" }, ending: "e1")), Node("b")),
                state);
            string reached = null;
            r.EndingReached += id => reached = id;

            Assert.IsTrue(r.Choose(0));

            Assert.AreEqual("e1", reached);
            Assert.IsTrue(r.IsFinished);
            Assert.IsTrue(state.HasFlag("f"));
        }

        [Test]
        public void OnEnterWithEnding_RaisesEndingAndFinishes()
        {
            var node = Node("b", "c");
            node.onEnter.endingId = "e2";
            var r = Run(MakeDialogue("a", Node("a", "b"), node, Node("c")), new GameState());
            string reached = null;
            r.EndingReached += id => reached = id;

            r.Advance();

            Assert.AreEqual("e2", reached);
            Assert.IsTrue(r.IsFinished);
        }

        [Test]
        public void Choose_RefusesPresentChoice()
        {
            var state = new GameState();
            state.Clues.Add("letter");
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b", present: new[] { "letter" })), Node("b")), state);

            Assert.IsFalse(r.Choose(0));
            Assert.AreEqual("a", r.Current.id);
        }

        [Test]
        public void Present_MatchingCards_TakesChoice()
        {
            var state = new GameState();
            state.Clues.Add("letter");
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("b", flags: new[] { "shown" }, present: new[] { "letter" })), Node("b")), state);

            Assert.IsTrue(r.Present(new[] { "letter" }));
            Assert.AreEqual("b", r.Current.id);
            Assert.IsTrue(state.HasFlag("shown"));
        }

        [Test]
        public void Present_SeveralCards_OrderDoesNotMatter()
        {
            var state = new GameState();
            foreach (var id in new[] { "c1", "c2", "c3" }) state.Clues.Add(id);
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("b", present: new[] { "c1", "c2", "c3" })), Node("b")), state);

            Assert.IsTrue(r.Present(new[] { "c3", "c1", "c2" }));
        }

        [Test]
        public void Present_DuplicatesAndBlanks_AreIgnored()
        {
            var state = new GameState();
            foreach (var id in new[] { "c1", "c2" }) state.Clues.Add(id);
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("b", present: new[] { "c1", "", "c2", "c1" })), Node("b")), state);

            Assert.IsTrue(r.Present(new[] { "c2", "c1", "c2", null }));
            Assert.AreEqual("b", r.Current.id);
        }

        [Test]
        public void Start_DuplicateNodeId_FirstWins()
        {
            var first = Node("a", "b");
            var second = Node("a");
            var r = Run(MakeDialogue("a", first, second, Node("b")), new GameState());

            Assert.AreSame(first, r.Current);
        }

        [TestCase("c1,c2")]
        [TestCase("c1,c2,c3,c4")]
        [TestCase("c4")]
        public void Present_WrongSet_ChangesNothing(string given)
        {
            var state = new GameState();
            foreach (var id in new[] { "c1", "c2", "c3", "c4" }) state.Clues.Add(id);
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("b", flags: new[] { "shown" }, present: new[] { "c1", "c2", "c3" })),
                Node("b")), state);

            Assert.IsFalse(r.Present(given.Split(',')));
            Assert.AreEqual("a", r.Current.id);
            Assert.IsFalse(state.HasFlag("shown"));
        }

        [Test]
        public void Present_CardNotHeld_ReturnsFalse()
        {
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b", present: new[] { "letter" })), Node("b")),
                new GameState());

            Assert.IsFalse(r.Present(new[] { "letter" }));
            Assert.AreEqual("a", r.Current.id);
        }

        [Test]
        public void Present_PicksChoiceMatchingTheCards()
        {
            var state = new GameState();
            state.Clues.Add("x");
            state.Clues.Add("y");
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("bx", present: new[] { "x" }), Choice("by", present: new[] { "y" })),
                Node("bx"), Node("by")), state);

            Assert.IsTrue(r.Present(new[] { "y" }));
            Assert.AreEqual("by", r.Current.id);
        }

        [Test]
        public void Present_HiddenChoiceCannotBeTaken()
        {
            var state = new GameState();
            state.Clues.Add("letter");
            var r = Run(MakeDialogue("a",
                Node("a", null, Choice("b", present: new[] { "letter" }, needFlags: new[] { "truth" })), Node("b")),
                state);

            Assert.IsFalse(r.Present(new[] { "letter" }));
        }

        [Test]
        public void Present_WithEnding_RaisesEnding()
        {
            var state = new GameState();
            state.Clues.Add("letter");
            var r = Run(MakeDialogue("a", Node("a", null, Choice("b", present: new[] { "letter" }, ending: "e4")),
                Node("b")), state);
            string reached = null;
            r.EndingReached += id => reached = id;

            r.Present(new[] { "letter" });

            Assert.AreEqual("e4", reached);
            Assert.IsTrue(r.IsFinished);
        }

        // ── 화면이 쓰는 상태 ──

        [Test]
        public void HasChoices_OnlyWhenAChoiceIsShown()
        {
            var state = new GameState();
            var r = Run(MakeDialogue("a", Node("a", "b", Choice("b", needFlags: new[] { "f" })), Node("b", null, Choice(null))), state);

            Assert.IsFalse(r.HasChoices);
            Assert.IsTrue(r.Advance());
            Assert.IsTrue(r.HasChoices);
            Assert.IsTrue(r.Choose(0));
            Assert.IsFalse(r.HasChoices);
        }

        [Test]
        public void IsEvidenceChoice_TrueOnlyWithPresentCards()
        {
            Assert.IsTrue(DialogueRunner.IsEvidenceChoice(Choice("a", present: new[] { "clue" })));
            Assert.IsFalse(DialogueRunner.IsEvidenceChoice(Choice("a")));
            Assert.IsFalse(DialogueRunner.IsEvidenceChoice(Choice("a", present: new[] { "" })));
            Assert.IsFalse(DialogueRunner.IsEvidenceChoice(null));
        }

        [Test]
        public void NextDialogue_EndsAndRemembersBundle()
        {
            var choice = Choice("after");
            choice.effect.nextDialogueId = "ms";
            var runner = new DialogueRunner();
            runner.Start(MakeDialogue("a", Node("a", null, choice), Node("after")), new GameState());

            Assert.IsTrue(runner.Choose(0));
            Assert.IsTrue(runner.IsFinished);
            Assert.AreEqual("ms", runner.NextDialogueId);
        }

        [Test]
        public void NextDialogue_EndingWins()
        {
            var choice = Choice("after", ending: "e3");
            choice.effect.nextDialogueId = "ms";
            var runner = new DialogueRunner();
            string ending = null;
            runner.EndingReached += e => ending = e;
            runner.Start(MakeDialogue("a", Node("a", null, choice)), new GameState());

            runner.Choose(0);
            Assert.AreEqual("e3", ending);
            Assert.IsNull(runner.NextDialogueId);
        }

        [Test]
        public void Effect_LetterEvent_Applied()
        {
            var state = new GameState("letter");
            state.Clues.Add("letter");
            state.InvestigationOpen = true;
            state.ApplyLetter(LetterEvent.Hide);
            var choice = Choice("b");
            choice.effect.letterEvent = LetterEvent.Accept;
            var runner = new DialogueRunner();
            runner.Start(MakeDialogue("a", Node("a", null, choice), Node("b")), state);

            runner.Choose(0);
            Assert.AreEqual(LetterState.Destroyed, state.Letter);
            Assert.IsFalse(state.Clues.Has("letter"));
        }


        // ── 갈래·지나가는 노드·시작 대사 지정 ──

        [Test]
        public void Branches_FirstMetConditionWins_ElseNextId()
        {
            var gate = Node("gate", "else");
            gate.branches.Add(new DialogueBranch { condition = new Condition { requiredFlags = new[] { "h01" } }, nextId = "e1" });
            gate.branches.Add(new DialogueBranch { condition = new Condition { requiredFlags = new[] { "h08" } }, nextId = "truth" });
            var dialogue = MakeDialogue("gate", gate, Node("e1"), Node("truth"), Node("else"));

            var state = new GameState();
            state.SetFlag("h08");
            var r = Run(dialogue, state);
            r.Advance();
            Assert.AreEqual("truth", r.Current.id);

            r = Run(dialogue, new GameState());
            r.Advance();
            Assert.AreEqual("else", r.Current.id);
        }

        [Test]
        public void PassThrough_AppliesOnEnterAndSkips()
        {
            var route = Node("route", "line");
            route.passThrough = true;
            route.onEnter.setFlags = new[] { "seen" };
            var dialogue = MakeDialogue("start", Node("start", "route"), route, Node("line"));
            var state = new GameState();
            var r = Run(dialogue, state);

            r.Advance();
            Assert.AreEqual("line", r.Current.id);
            Assert.IsTrue(state.HasFlag("seen"));
        }

        [Test]
        public void PassThrough_AtStart_WithBranch()
        {
            var route = Node("route", "generic");
            route.passThrough = true;
            route.branches.Add(new DialogueBranch { condition = new Condition { requiredFlags = new[] { "h03" } }, nextId = "h03" });
            var dialogue = MakeDialogue("route", route, Node("h03", "generic"), Node("generic"));
            var state = new GameState();
            state.SetFlag("h03");

            Assert.AreEqual("h03", Run(dialogue, state).Current.id);
            Assert.AreEqual("generic", Run(dialogue, new GameState()).Current.id);
        }

        [Test]
        public void PassThrough_EmptyEnd_FinishesDialogue()
        {
            var end = Node("end");
            end.passThrough = true;
            var r = Run(MakeDialogue("end", end), new GameState());
            Assert.IsTrue(r.IsFinished);
        }

        [Test]
        public void PassThrough_StopsWhenItHasVisibleChoice()
        {
            var node = Node("pick", null, Choice("a"));
            node.passThrough = true;
            var r = Run(MakeDialogue("pick", node, Node("a")), new GameState());
            Assert.AreEqual("pick", r.Current.id);
        }

        [Test]
        public void PassThrough_Loop_EndsSafely()
        {
            var a = Node("a", "b");
            a.passThrough = true;
            var b = Node("b", "a");
            b.passThrough = true;
            var r = Run(MakeDialogue("a", a, b), new GameState());
            Assert.IsTrue(r.IsFinished);
        }

        [Test]
        public void PassThrough_NextDialogue_EndsWithNextId()
        {
            var to = Node("to");
            to.passThrough = true;
            to.onEnter.nextDialogueId = "dlg-next";
            var r = Run(MakeDialogue("start", Node("start", "to"), to), new GameState());
            r.Advance();
            Assert.IsTrue(r.IsFinished);
            Assert.AreEqual("dlg-next", r.NextDialogueId);
        }

        [Test]
        public void Start_AtNode()
        {
            var dialogue = MakeDialogue("first", Node("first", "second"), Node("second"), Node("third"));
            var r = new DialogueRunner();
            r.Start(dialogue, new GameState(), "third");
            Assert.AreEqual("third", r.Current.id);
            r.Start(dialogue, new GameState(), null);
            Assert.AreEqual("first", r.Current.id);
        }
    }
}
