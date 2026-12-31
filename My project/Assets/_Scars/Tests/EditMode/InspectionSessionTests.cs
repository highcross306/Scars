using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Scars.Core;
using Scars.Data;
using Scars.Investigation;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    public class InspectionSessionTests
    {
        readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created) Object.DestroyImmediate(obj);
            _created.Clear();
        }

        QuizData MakeJudgment(string solution, params string[] options)
        {
            var quiz = ScriptableObject.CreateInstance<QuizData>();
            var so = new SerializedObject(quiz);
            SetArray(so.FindProperty("solution"), new[] { solution });
            SetArray(so.FindProperty("options"), options);
            so.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(quiz);
            return quiz;
        }

        static void SetArray(SerializedProperty prop, string[] values)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = values[i];
        }

        InspectableData MakeTarget(string grant = "base", string item = null, string[] steps = null,
            QuizData judgment = null, string upgrade = "up")
        {
            var target = ScriptableObject.CreateInstance<InspectableData>();
            var so = new SerializedObject(target);
            so.FindProperty("id").stringValue = "target";
            so.ApplyModifiedPropertiesWithoutUndo();
            target.GrantClueId = grant;
            target.RequiredItemId = item;
            target.Steps = steps ?? new string[0];
            target.Judgment = judgment;
            target.UpgradeClueId = upgrade;
            _created.Add(target);
            return target;
        }

        static InspectionSession Start(InspectableData target, GameState state)
        {
            var session = new InspectionSession();
            session.Begin(target, state);
            return session;
        }

        [Test]
        public void Collect_GivesBaseCardOnce()
        {
            var state = new GameState();
            var s = Start(MakeTarget(), state);

            Assert.IsTrue(s.Collect());
            Assert.IsFalse(s.Collect());
            Assert.IsTrue(state.Clues.Has("base"));
        }

        [Test]
        public void DeepInspect_RequiresBaseCardFirst()
        {
            var state = new GameState();
            var s = Start(MakeTarget(judgment: MakeJudgment("y", "n", "y")), state);

            Assert.IsFalse(s.CanDeepInspect());
            Assert.IsFalse(s.Judge("y"));
            s.Collect();
            Assert.IsTrue(s.CanDeepInspect());
        }

        [Test]
        public void FullFlow_Item_Steps_DeepTruth_UpgradesInPlace()
        {
            var state = new GameState();
            state.Clues.Add("other");
            state.Clues.Add("tool");
            var s = Start(MakeTarget(item: "tool", steps: new[] { "s1", "s2" }, judgment: MakeJudgment("y", "n", "y")), state);
            s.Collect();

            Assert.IsFalse(s.ClickStep("s1"), "도구 전에는 조작 불가");
            Assert.IsTrue(s.UseItem("tool"));
            Assert.IsFalse(s.Judge("y"), "조작 전에는 판별 불가");
            Assert.IsTrue(s.ClickStep("s1"));
            Assert.IsTrue(s.ClickStep("s2"));
            Assert.IsTrue(s.StepsDone);
            Assert.IsTrue(s.Judge("y"));

            Assert.IsTrue(s.IsUpgraded);
            CollectionAssert.AreEqual(new[] { "other", "tool", "up" }, state.Clues.All.ToArray());
            Assert.IsFalse(s.CanDeepInspect());
        }

        [Test]
        public void UseItem_OtherOrNotOwned_IsNotUsed()
        {
            var state = new GameState();
            var s = Start(MakeTarget(item: "tool", judgment: MakeJudgment("y", "n", "y")), state);
            s.Collect();

            Assert.IsFalse(s.UseItem("tool"), "도구 없음");
            state.Clues.Add("wrong");
            Assert.IsFalse(s.UseItem("wrong"));
            Assert.IsFalse(s.ItemReady);
        }

        [Test]
        public void ClickStep_OtherTarget_KeepsProgress()
        {
            var state = new GameState();
            var s = Start(MakeTarget(steps: new[] { "s1", "s2", "s3" }, judgment: MakeJudgment("y", "y")), state);
            s.Collect();

            Assert.IsTrue(s.ClickStep("s1"));
            Assert.IsFalse(s.ClickStep("s3"));
            Assert.AreEqual(1, s.StepProgress);
            Assert.IsTrue(s.ClickStep("s2"));
        }

        [Test]
        public void Judge_SurfaceReading_KeepsBaseCard_EvenAfterReopen()
        {
            var state = new GameState();
            var target = MakeTarget(judgment: MakeJudgment("y", "n", "y"));
            var s = Start(target, state);
            s.Collect();

            Assert.IsFalse(s.Judge("n"));
            Assert.IsTrue(s.IsBaseCardKept);

            var reopened = Start(target, state);
            Assert.IsFalse(reopened.CanDeepInspect());
            Assert.IsFalse(reopened.Judge("y"));
            Assert.IsTrue(state.Clues.Has("base"));
        }

        [TestCase("없는 보기")]
        [TestCase("")]
        [TestCase(null)]
        public void Judge_InvalidAnswer_DoesNotLock(string answer)
        {
            var state = new GameState();
            var s = Start(MakeTarget(judgment: MakeJudgment("y", "n", "y")), state);
            s.Collect();

            Assert.IsFalse(s.Judge(answer));
            Assert.IsFalse(s.IsBaseCardKept, "잘못된 입력으로 판별 기회를 잃으면 안 된다");
            Assert.IsTrue(s.Judge("y"));
            Assert.IsTrue(s.IsUpgraded);
        }

        [Test]
        public void HiddenMechanism_NoBaseCard_StepsOnly_GivesUpgradeCard()
        {
            var state = new GameState();
            var s = Start(MakeTarget(grant: "", steps: new[] { "a", "b" }), state);

            Assert.IsFalse(s.Collect());
            Assert.IsTrue(s.CanDeepInspect());
            s.ClickStep("a");
            Assert.IsFalse(state.Clues.Has("up"));
            s.ClickStep("b");
            Assert.IsTrue(state.Clues.Has("up"));
            Assert.IsTrue(s.IsUpgraded);
        }

        [Test]
        public void Reopen_ResetsItemAndSteps()
        {
            var state = new GameState();
            state.Clues.Add("tool");
            var target = MakeTarget(item: "tool", steps: new[] { "s1", "s2" }, judgment: MakeJudgment("y", "y"));
            var s = Start(target, state);
            s.Collect();
            s.UseItem("tool");
            s.ClickStep("s1");

            var reopened = Start(target, state);
            Assert.IsFalse(reopened.ItemReady);
            Assert.AreEqual(0, reopened.StepProgress);
        }

        [Test]
        public void NoDeepInspection_CannotDeepInspect()
        {
            var state = new GameState();
            var s = Start(MakeTarget(upgrade: ""), state);
            s.Collect();

            Assert.IsFalse(s.HasDeepInspection);
            Assert.IsFalse(s.CanDeepInspect());
        }

        [Test]
        public void NullTargetOrState_IsSafe()
        {
            var s = Start(null, new GameState());

            Assert.IsFalse(s.Collect());
            Assert.IsFalse(s.CanDeepInspect());
            Assert.IsFalse(s.UseItem("x"));
            Assert.IsFalse(s.ClickStep("x"));
            Assert.IsFalse(s.Judge("x"));
            Assert.IsFalse(Start(MakeTarget(), null).Collect());
        }

        // FINAL: 손 기록 대조는 피아노 줄 기본 카드와 업그레이드 카드 둘 다로 할 수 있다
        [Test]
        public void UseItem_AcceptsAlternativeItem()
        {
            var state = new GameState();
            var target = MakeTarget(item: "wire");
            target.AlternativeItemIds = new[] { "wire-deep" };
            var s = Start(target, state);
            state.Clues.Add("base");
            state.Clues.Add("wire");
            state.Clues.Upgrade("wire", "wire-deep");

            Assert.IsTrue(s.UseItem("wire-deep"));
            Assert.IsTrue(state.Clues.Has("up"));
        }

        [Test]
        public void UseItem_RejectsAlternativeNotHeld()
        {
            var state = new GameState();
            var target = MakeTarget(item: "wire");
            target.AlternativeItemIds = new[] { "wire-deep" };
            var s = Start(target, state);
            state.Clues.Add("base");

            Assert.IsFalse(s.UseItem("wire-deep"));
            Assert.IsFalse(s.UseItem("other"));
        }

        InspectableData MakeOutcomeTarget()
        {
            var target = MakeTarget(judgment: MakeJudgment("a", "a", "b", "plain"), upgrade: null);
            target.JudgmentOutcomes = new[]
            {
                new JudgmentOutcome { Answer = "a", ClueId = "will-a" },
                new JudgmentOutcome { Answer = "b", ClueId = "will-b" },
            };
            return target;
        }

        // FINAL: 유언장은 판별 답에 따라 서로 배타인 두 카드 중 하나가 된다
        [Test]
        public void Judge_Outcomes_UpgradeToChosenCard()
        {
            var state = new GameState();
            var s = Start(MakeOutcomeTarget(), state);
            state.Clues.Add("base");

            Assert.IsTrue(s.Judge("b"));
            Assert.IsTrue(state.Clues.Has("will-b"));
            Assert.IsFalse(state.Clues.Has("will-a"));
            Assert.IsFalse(state.Clues.Has("base"));
            Assert.IsTrue(s.IsUpgraded);
            Assert.AreEqual("will-b", s.UpgradedClueId);
            Assert.IsFalse(s.Judge("a"));
        }

        [Test]
        public void Judge_Outcomes_UnmappedOptionKeepsBase()
        {
            var state = new GameState();
            var s = Start(MakeOutcomeTarget(), state);
            state.Clues.Add("base");

            Assert.IsFalse(s.Judge("plain"));
            Assert.IsTrue(s.IsBaseCardKept);
            Assert.IsTrue(state.Clues.Has("base"));
            Assert.IsFalse(s.CanDeepInspect());
        }

        [Test]
        public void Judge_Outcomes_InvalidAnswerIsIgnored()
        {
            var state = new GameState();
            var s = Start(MakeOutcomeTarget(), state);
            state.Clues.Add("base");

            Assert.IsFalse(s.Judge("zzz"));
            Assert.IsFalse(s.Judge(""));
            Assert.IsFalse(s.IsBaseCardKept);
            Assert.IsTrue(s.CanDeepInspect());
        }

        [Test]
        public void InspectableData_UpgradeHelpers()
        {
            var target = MakeOutcomeTarget();
            var state = new GameState();
            Assert.IsTrue(target.HasUpgrade);
            Assert.IsTrue(target.IsUpgradeClue("will-a"));
            Assert.IsFalse(target.IsUpgradeClue("base"));
            Assert.IsNull(target.HeldUpgradeClueId(state.Clues));
            state.Clues.Add("will-a");
            Assert.AreEqual("will-a", target.HeldUpgradeClueId(state.Clues));
        }


        // 판별 답마다 반응 대사. 결과 카드가 없는 답(겉보기 해석)도 반응 대사를 가질 수 있다
        [Test]
        public void ReactionNodeFor_ByAnswer()
        {
            var target = MakeOutcomeTarget();
            target.JudgmentOutcomes = new[]
            {
                new JudgmentOutcome { Answer = "a", ClueId = "will-a", ReactionNodeId = "ok" },
                new JudgmentOutcome { Answer = "plain", ClueId = "", ReactionNodeId = "wrong" },
            };
            Assert.AreEqual("ok", target.ReactionNodeFor("a"));
            Assert.AreEqual("wrong", target.ReactionNodeFor("plain"));
            Assert.IsNull(target.ReactionNodeFor("b"));
            Assert.IsNull(target.ReactionNodeFor(""));

            var state = new GameState();
            state.Clues.Add("base");
            var s = Start(target, state);
            Assert.IsFalse(s.Judge("plain"), "결과 카드가 빈 답은 기본 카드 유지");
            Assert.IsTrue(s.IsBaseCardKept);
        }

        // 조작 순서 → 도구 (약병: 유리 조각 들기 → 시약, 손 흔적: 바닥 쓸기 → 줄 카드 대조)
        [Test]
        public void ItemAfterSteps_StepsFirstThenItem()
        {
            var state = new GameState();
            state.Clues.Add("tool");
            var target = MakeTarget(item: "tool", steps: new[] { "s1" });
            target.ItemAfterSteps = true;
            var s = Start(target, state);
            s.Collect();

            Assert.IsFalse(s.AwaitingItem, "조작 전에는 도구를 받지 않는다");
            Assert.IsFalse(s.UseItem("tool"));
            Assert.IsTrue(s.StepsUnlocked);
            Assert.IsTrue(s.ClickStep("s1"));
            Assert.IsTrue(s.AwaitingItem);
            Assert.IsTrue(s.UseItem("tool"));
            Assert.IsTrue(s.IsUpgraded, "판별이 없으면 도구를 쓰는 순간 끝난다");
        }

        [Test]
        public void ItemFirst_Default_StepsLockedUntilItem()
        {
            var state = new GameState();
            state.Clues.Add("tool");
            var s = Start(MakeTarget(item: "tool", steps: new[] { "s1" }), state);
            s.Collect();

            Assert.IsTrue(s.AwaitingItem);
            Assert.IsFalse(s.StepsUnlocked);
            Assert.IsTrue(s.UseItem("tool"));
            Assert.IsFalse(s.AwaitingItem);
            Assert.IsTrue(s.StepsUnlocked);
        }

        // 일괄형/분리형: styledStepId 단계에만 적용
        [Test]
        public void StepStyle_AppliesOnlyToStyledStep()
        {
            var target = MakeTarget(steps: new[] { "drawer-open", "drawer-switch" });
            target.StyledStepId = "drawer-open";
            target.SplitSoundIds = new[] { "a", "b", "c" };
            target.StepSoundIds = new[] { "", "switch" };

            target.StepStyle = StepStyle.Split;
            Assert.AreEqual(3, target.SplitPresses("drawer-open"));
            Assert.AreEqual(1, target.SplitPresses("drawer-switch"));
            Assert.IsFalse(target.IsBatchStep("drawer-open"));

            target.StepStyle = StepStyle.Batch;
            Assert.IsTrue(target.IsBatchStep("drawer-open"));
            Assert.IsFalse(target.IsBatchStep("drawer-switch"));
            Assert.AreEqual(1, target.SplitPresses("drawer-open"));

            Assert.IsNull(target.StepSoundId(0), "빈 칸은 소리 없음");
            Assert.AreEqual("switch", target.StepSoundId(1));
            Assert.IsNull(target.StepSoundId(5));
        }

        [Test]
        public void OnlyLastStepLeft_TrueJustBeforeTakingOut()
        {
            var s = Start(MakeTarget(grant: "", steps: new[] { "open", "switch", "take" }), new GameState());
            Assert.IsFalse(s.OnlyLastStepLeft);
            s.ClickStep("open");
            Assert.IsFalse(s.OnlyLastStepLeft);
            s.ClickStep("switch");
            Assert.IsTrue(s.OnlyLastStepLeft);
            s.ClickStep("take");
            Assert.IsFalse(s.OnlyLastStepLeft);
        }

        // 책상 서랍은 열기 전에 편지 그림을 보여 주지 않는다
        [Test]
        public void DrawerImage_IsNotTheLetter()
        {
            const string dir = "Assets/_Scars/Data/Study/";
            var drawer = UnityEditor.AssetDatabase.LoadAssetAtPath<InspectableData>(dir + "inspect-letter.asset");
            var letter = UnityEditor.AssetDatabase.LoadAssetAtPath<ClueCardData>(dir + "clue-letter-roy.asset");
            Assert.IsNotNull(drawer.Image);
            Assert.AreNotSame(letter.Image, drawer.Image);
        }

        // 카드를 주지 않는 관찰 전용 대상 (벽난로)
        [Test]
        public void ObservationOnly_NoCardNoUpgrade()
        {
            Assert.IsTrue(MakeTarget(grant: "", upgrade: "").IsObservationOnly);
            Assert.IsFalse(MakeTarget(grant: "", upgrade: "up").IsObservationOnly, "책상 서랍은 업그레이드 카드가 있다");
            Assert.IsFalse(MakeTarget().IsObservationOnly);
        }
    }
}
