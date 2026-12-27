using System.Collections.Generic;
using NUnit.Framework;
using Scars.Core;
using Scars.Data;
using UnityEngine;

namespace Scars.Tests
{
    // GameSession: 게임에 닿는 한 곳. 먼저 등록한 GameManager 하나만 쓰고, 없으면 모두 null
    // FlowBinding: 게임이 생기고 사라질 때 이벤트로 붙었다 떨어진다
    public class GameSessionTests
    {
        GameObject _a;
        GameObject _b;
        GameDatabase _db;

        [SetUp]
        public void SetUp()
        {
            // EditMode에서는 Awake가 돌지 않아 직접 등록한다
            _a = new GameObject("a", typeof(GameManager));
            _b = new GameObject("b", typeof(GameManager));
            _db = ScriptableObject.CreateInstance<GameDatabase>();
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Unregister(A);
            GameSession.Unregister(B);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_db);
        }

        GameManager A => _a.GetComponent<GameManager>();
        GameManager B => _b.GetComponent<GameManager>();
        GameFlow NewFlow() { return new GameFlow(_db); }

        [Test]
        public void NoHost_AllNull_NewGameDoesNothing()
        {
            Assert.IsNull(GameSession.Flow);
            Assert.IsFalse(GameSession.IsActive);
            Assert.IsNull(GameSession.Screens);
            Assert.DoesNotThrow(GameSession.NewGame);
        }

        [Test]
        public void Register_FirstWins_SecondRefused()
        {
            var flow = NewFlow();
            Assert.IsTrue(GameSession.Register(A, flow));
            Assert.AreSame(flow, GameSession.Flow);
            Assert.AreSame(flow.Screens, GameSession.Screens);
            Assert.IsTrue(GameSession.Register(A, flow), "같은 것을 다시 등록해도 된다");
            Assert.IsFalse(GameSession.Register(B, NewFlow()), "두 번째 GameManager는 스스로 사라져야 한다");
            Assert.AreSame(flow, GameSession.Flow);
        }

        [Test]
        public void Unregister_OnlyCurrentHost()
        {
            GameSession.Register(A, NewFlow());
            GameSession.Unregister(B);
            Assert.IsTrue(GameSession.IsActive, "다른 것을 해제해도 지금 것은 남는다");
            GameSession.Unregister(A);
            Assert.IsNull(GameSession.Flow);
            Assert.IsTrue(GameSession.Register(B, NewFlow()));
        }

        [Test]
        public void FlowChanged_OnRegisterAndUnregister()
        {
            var seen = new List<GameFlow>();
            System.Action<GameFlow> record = f => seen.Add(f);
            GameSession.FlowChanged += record;
            try
            {
                var flow = NewFlow();
                GameSession.Register(A, flow);
                GameSession.Register(A, flow);
                GameSession.Register(B, NewFlow());
                GameSession.Unregister(A);
                CollectionAssert.AreEqual(new GameFlow[] { flow, null }, seen, "바뀔 때만 알린다");
            }
            finally { GameSession.FlowChanged -= record; }
        }

        [Test]
        public void Binding_AttachesNow_IfGameExists()
        {
            var flow = NewFlow();
            GameSession.Register(A, flow);
            GameFlow attached = null;
            var binding = new FlowBinding(f => attached = f, null);
            binding.Enable();
            Assert.AreSame(flow, attached);
            Assert.AreSame(flow, binding.Flow);
            binding.Disable();
        }

        [Test]
        public void Binding_FollowsLateGame_AndDetaches()
        {
            var log = new List<string>();
            var binding = new FlowBinding(f => log.Add("attach"), f => log.Add("detach"));
            binding.Enable();
            Assert.IsEmpty(log, "게임이 없으면 붙지 않는다");

            GameSession.Register(A, NewFlow());
            GameSession.Unregister(A);
            GameSession.Register(B, NewFlow());
            binding.Disable();
            CollectionAssert.AreEqual(new[] { "attach", "detach", "attach", "detach" }, log);

            GameSession.Unregister(B);
            GameSession.Register(A, NewFlow());
            Assert.AreEqual(4, log.Count, "Disable 뒤에는 따라가지 않는다");
        }

        [Test]
        public void Binding_DuringDetach_FlowIsEmpty()
        {
            // 떼기 처리에서 화면을 갱신해도 끝난 게임을 보지 않는다 (서재 화면의 발견 수)
            var flow = NewFlow();
            GameSession.Register(A, flow);
            FlowBinding binding = null;
            GameFlow seen = flow;
            GameFlow detached = null;
            binding = new FlowBinding(null, f => { detached = f; seen = binding.Flow; });
            binding.Enable();
            GameSession.Unregister(A);
            Assert.AreSame(flow, detached, "뗄 때는 옛 게임을 넘겨준다");
            Assert.IsNull(seen);
            binding.Disable();
        }

        [Test]
        public void Binding_EnableTwice_AttachesOnce()
        {
            GameSession.Register(A, NewFlow());
            int count = 0;
            var binding = new FlowBinding(f => count++, null);
            binding.Enable();
            binding.Enable();
            Assert.AreEqual(1, count);
            binding.Disable();
            binding.Disable();
        }
    }
}
