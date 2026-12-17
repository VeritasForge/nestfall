using UnityEngine;

namespace Colony.Game
{
    // 아주 천천히 자기 위축으로 돈다(수송선 창밖의 행성).
    public sealed class Spin : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 0.6f;

        void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
