using UnityEngine.SceneManagement;

namespace Colony.Game
{
    // 게임의 장면 둘: 수송선(판과 판 사이)과 한 판. 빌드 장면 목록에서 수송선이 먼저다(게임이 수송선으로 켜진다).
    public static class SceneFlow
    {
        public const string ShipScene = "Ship";
        public const string RunScene = "Run";

        public static void LoadShip() => SceneManager.LoadScene(ShipScene);
        public static void LoadRun() => SceneManager.LoadScene(RunScene);
    }
}
