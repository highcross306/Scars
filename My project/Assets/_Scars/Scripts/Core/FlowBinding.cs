using System;

namespace Scars.Core
{
    // 진행 중인 게임(GameFlow)의 이벤트에 붙었다 떨어지기. 화면은 OnEnable에서 Enable, OnDisable(또는 OnDestroy)에서 Disable
    // 게임이 나중에 생기거나 바뀌어도 GameSession.FlowChanged로 따라간다. 붙는 순간 attach가 불려 지금 상태를 그릴 수 있다
    public sealed class FlowBinding
    {
        readonly Action<GameFlow> _attach;
        readonly Action<GameFlow> _detach;
        bool _enabled;

        public FlowBinding(Action<GameFlow> attach, Action<GameFlow> detach)
        {
            _attach = attach;
            _detach = detach;
        }

        // 지금 붙어 있는 게임. 없으면 null
        public GameFlow Flow { get; private set; }

        public void Enable()
        {
            if (_enabled) return;
            _enabled = true;
            GameSession.FlowChanged += Set;
            Set(GameSession.Flow);
        }

        public void Disable()
        {
            if (!_enabled) return;
            _enabled = false;
            GameSession.FlowChanged -= Set;
            Set(null);
        }

        void Set(GameFlow flow)
        {
            if (flow == Flow) return;
            // 떼는 동안에는 Flow가 비어 있다 (떼기 처리에서 화면을 갱신해도 옛 게임을 보지 않는다)
            var old = Flow;
            Flow = null;
            if (old != null) _detach?.Invoke(old);
            Flow = flow;
            if (Flow != null) _attach?.Invoke(Flow);
        }
    }
}
