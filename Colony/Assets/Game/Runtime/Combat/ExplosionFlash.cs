using UnityEngine;

namespace Colony.Game
{
    // 회색 상자 단계의 폭발 표시: 터진 자리에서 공이 폭발 반경만큼 부풀었다가 사라진다(0.2초).
    public sealed class ExplosionFlash : MonoBehaviour
    {
        const float Seconds = 0.2f;

        float _radius;
        float _age;

        public static ExplosionFlash Spawn(Vector3 at, float radius, Material material)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Explosion Flash";
            Destroy(ball.GetComponent<Collider>());
            var renderer = ball.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ball.transform.position = at;
            var flash = ball.AddComponent<ExplosionFlash>();
            flash._radius = radius;
            flash.Grow(0f);
            return flash;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }
            Grow(_age / Seconds);
        }

        void Grow(float progress)
        {
            transform.localScale = Vector3.one * (_radius * 2f * Mathf.Lerp(0.2f, 1f, Mathf.Sqrt(progress)));
        }
    }
}
