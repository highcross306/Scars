using NUnit.Framework;
using Scars.UI.Kit;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scars.Tests
{
    // 6단계: UI 컴포넌트의 알림은 event(+=), 조건은 Set…Condition으로 받는다
    public class UiComponentEventTests
    {
        GameObject _go;

        [TearDown]
        public void TearDown() { if (_go != null) Object.DestroyImmediate(_go); }

        [Test]
        public void CodeScreen_RaisesOpenedClosed_ToEverySubscriber()
        {
            _go = new GameObject("Screen");
            var screen = CodeScreen.Create(_go, "test");
            int opened = 0, closed = 0;
            screen.Opened += () => opened++;
            screen.Opened += () => opened++;
            screen.Closed += () => closed++;
            screen.Open();
            Assert.IsTrue(screen.IsOpen);
            screen.Close();
            Assert.AreEqual(2, opened);
            Assert.AreEqual(1, closed);
            Assert.AreEqual("test", screen.PauseReason);
        }

        [Test]
        public void CodeScreen_CloseCondition()
        {
            _go = new GameObject("Screen");
            var screen = CodeScreen.Create(_go, null);
            Assert.IsNull(screen.PauseReason, "빈 멈춤 이유 = 시간 계속 흐름");
            Assert.IsTrue(screen.CanClose);
            bool allow = false;
            screen.SetCloseCondition(() => allow);
            Assert.IsFalse(screen.CanClose);
            allow = true;
            Assert.IsTrue(screen.CanClose);
            screen.SetCloseCondition(null);
            Assert.IsTrue(screen.CanClose);
        }

        [Test]
        public void CardDropTarget_RaisesDroppedWithTokenId()
        {
            _go = new GameObject("Target");
            var target = _go.AddComponent<CardDropTarget>();
            var tokenGo = new GameObject("Token");
            tokenGo.transform.SetParent(_go.transform);
            var token = tokenGo.AddComponent<CardDragToken>();
            token.CardId = "item-reagent";
            string got = null;
            target.Dropped += id => got = id;
            target.OnDrop(new PointerEventData(null) { pointerDrag = tokenGo });
            Assert.AreEqual("item-reagent", got);

            got = null;
            token.CardId = "";
            target.OnDrop(new PointerEventData(null) { pointerDrag = tokenGo });
            Assert.IsNull(got, "id 없는 카드는 무시");
        }
    }
}
