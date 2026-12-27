using Scars.Controls;

namespace Scars.Core
{
    // 진행 중인 게임에 닿는 한 곳. 화면·소리·입력은 GameManager를 직접 찾지 않고 여기서 Flow를 받는다
    // GameManager(씬이 바뀌어도 남는 오브젝트)가 Awake에서 등록한다. 장소 씬만 따로 열어 Play하면 없으니 null을 견딘다
    public static class GameSession
    {
        static GameManager _host;

        public static GameFlow Flow => _host != null ? _host.Flow : null;

        public static bool IsActive => Flow != null;

        // 열린 팝업 화면 묶음 (우클릭 = 닫기, 조사 시간 멈춤)
        public static ScreenStack Screens => IsActive ? Flow.Screens : null;

        // 첫 단계부터 새로 (첫 단계 id는 GameManager 인스펙터 칸)
        public static void NewGame()
        {
            if (_host != null) _host.NewGame();
        }

        internal static bool Register(GameManager host)
        {
            if (_host != null && _host != host) return false;
            _host = host;
            return true;
        }

        internal static void Unregister(GameManager host)
        {
            if (_host == host) _host = null;
        }
    }
}
