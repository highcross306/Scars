using UnityEngine;

namespace Scars.Core
{
    // 게임 종료. 빌드에서는 프로그램을 끄고, 에디터에서는 Play를 멈춘다 (Application.Quit은 에디터에서 아무 일도 하지 않는다)
    public static class GameExit
    {
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
