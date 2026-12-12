using UnityEngine;

namespace Colony.Game
{
    // 흩어지는 조각들. 물리 엔진 없이 간단히 날리고 떨어뜨려(충돌체가 없어 사격이나 이동을 막지 않는다)
    // 바닥에서 튀게 하고, 수명의 마지막 부분에 작아지며 사라진다.
    public sealed class DebrisBurst : MonoBehaviour
    {
        const float PieceSize = 0.15f;
        const float SpawnHeight = 0.5f;      // 몸 가운데 높이에서 터진다
        const float SpawnSpread = 0.25f;
        const float Gravity = -20f;
        const float Bounce = 0.35f;          // 바닥에 닿을 때 남는 위 방향 속도의 비율
        const float Friction = 0.6f;         // 바닥에 닿을 때 남는 옆 방향 속도의 비율
        const float ShrinkFraction = 0.3f;   // 수명의 마지막 30% 동안 작아진다
        const float SpinDegreesPerSecond = 540f;

        Transform[] _pieces;
        Vector3[] _velocities;
        Vector3[] _spinAxes;
        float _floorY;
        float _life;
        float _age;

        public int PieceCount => _pieces.Length;

        // floorPoint는 죽은 대상이 서 있던 바닥 위의 점이다.
        public static DebrisBurst Spawn(Vector3 floorPoint, Material material, FeelTuning feel)
        {
            var burst = new GameObject("Debris").AddComponent<DebrisBurst>();
            burst.Build(floorPoint, material, feel.debrisPieces, feel.debrisSpeed, feel.debrisSeconds);
            return burst;
        }

        void Build(Vector3 floorPoint, Material material, int count, float speed, float life)
        {
            _floorY = floorPoint.y;
            _life = life;
            _pieces = new Transform[count];
            _velocities = new Vector3[count];
            _spinAxes = new Vector3[count];
            Vector3 center = floorPoint + Vector3.up * SpawnHeight;
            for (int i = 0; i < count; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = "Piece";
                piece.transform.SetParent(transform, false);
                piece.transform.position = center + Random.insideUnitSphere * SpawnSpread;
                piece.transform.localScale = Vector3.one * PieceSize;
                var renderer = piece.GetComponent<Renderer>();
                if (material != null) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                Vector3 direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) + 0.3f;   // 위쪽으로 퍼지게
                _velocities[i] = direction.normalized * (speed * Random.Range(0.5f, 1f));
                _spinAxes[i] = Random.onUnitSphere;
                _pieces[i] = piece.transform;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _life)
            {
                Destroy(gameObject);
                return;
            }

            float t = _age / _life;
            float scale = t < 1f - ShrinkFraction ? 1f : (1f - t) / ShrinkFraction;
            float halfSize = PieceSize * 0.5f * scale;
            for (int i = 0; i < _pieces.Length; i++)
            {
                Vector3 v = _velocities[i];
                v.y += Gravity * dt;
                Vector3 p = _pieces[i].position + v * dt;
                if (p.y < _floorY + halfSize)
                {
                    p.y = _floorY + halfSize;
                    v.y = -v.y * Bounce;
                    v.x *= Friction;
                    v.z *= Friction;
                }
                _velocities[i] = v;
                _pieces[i].position = p;
                _pieces[i].Rotate(_spinAxes[i], SpinDegreesPerSecond * dt * Mathf.Clamp01(v.magnitude), Space.World);
                _pieces[i].localScale = Vector3.one * (PieceSize * scale);
            }
        }
    }
}
