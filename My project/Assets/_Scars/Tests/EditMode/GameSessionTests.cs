using NUnit.Framework;
using Scars.Core;
using UnityEngine;

namespace Scars.Tests
{
    // GameSession: 게임에 닿는 한 곳. 먼저 등록한 GameManager 하나만 쓰고, 없으면 모두 null
    public class GameSessionTests
    {
        GameObject _a;
        GameObject _b;

        [SetUp]
        public void SetUp()
        {
            // EditMode에서는 Awake가 돌지 않아 직접 등록한다
            _a = new GameObject("a", typeof(GameManager));
            _b = new GameObject("b", typeof(GameManager));
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Unregister(_a.GetComponent<GameManager>());
            GameSession.Unregister(_b.GetComponent<GameManager>());
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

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
            var a = _a.GetComponent<GameManager>();
            var b = _b.GetComponent<GameManager>();
            Assert.IsTrue(GameSession.Register(a));
            Assert.IsTrue(GameSession.Register(a), "같은 것을 다시 등록해도 된다");
            Assert.IsFalse(GameSession.Register(b), "두 번째 GameManager는 스스로 사라져야 한다");
        }

        [Test]
        public void Unregister_OnlyCurrentHost()
        {
            var a = _a.GetComponent<GameManager>();
            var b = _b.GetComponent<GameManager>();
            GameSession.Register(a);
            GameSession.Unregister(b);
            Assert.IsFalse(GameSession.Register(b), "다른 것을 해제해도 지금 것은 남는다");
            GameSession.Unregister(a);
            Assert.IsTrue(GameSession.Register(b));
        }
    }
}
