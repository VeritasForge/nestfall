using UnityEngine;

namespace Colony.Game
{
    // 화면 주사율에 맞춰 그린다(vSync). 끄면 초당 수천 장을 그리며 열과 전력을 낭비한다(팬 없는 노트북에서 열이 오르면 느려진다).
    // 게임이 수송선으로 켜지든 판으로 켜지든, 첫 장면을 불러오기 전에 한 번 켠다.
    public static class FrameRate
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply()
        {
            QualitySettings.vSyncCount = 1;
        }
    }
}
