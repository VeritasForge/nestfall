using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 판 장면에서 수송선 장면으로 넘기는 지난 판의 결과. 수송선이 깨어남 글에 한 번 쓰고 비운다.
    // 파일이 아니라 메모리에만 있다(게임을 끄면 사라져도 되는 것).
    public static class RunHandoff
    {
        public static RunResult LastResult { get; set; }

        // 재생할 때 정적 값이 초기화되지 않으므로(도메인 다시 불러오기 꺼짐) 재생을 시작할 때마다 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay()
        {
            LastResult = null;
        }
    }
}
