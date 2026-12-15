using UnityEngine;

namespace Colony.Game
{
    // 게임 끄기(시작 화면의 나가기, 멈춤 메뉴의 게임 끄기). 에디터에서는 재생을 멈춘다.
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
