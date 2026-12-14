using System.Collections.Generic;
using UnityEngine;

namespace Colony.Game
{
    public enum EffectKind { Muzzle, Spark, Goo, Explosion, Spit, SpitSplash, Fire, Steam }

    // 파티클 효과를 내는 곳(장면마다 하나, 판 장면에 있다). 종류마다 프리팹을 풀에 최대 32개까지 만들어 두고 다 끝난 것을 다시 쓴다.
    // 다 끝난 것이 없으면 가장 오래된 것을 처음부터 다시 낸다 — 효과가 한꺼번에 쏟아져도 오브젝트가 늘지 않는다.
    // Play는 어디서나 부를 수 있고, 장면에 Effects가 없으면 셈만 하고 아무것도 만들지 않는다(검사, 수송선).
    // 효과의 앞(+Z)이 normal을 향하고, scale은 크기 배율이다(파티클은 오브젝트 크기를 따른다).
    // follow를 주면 효과가 그 물체의 자식이 되어(로컬 공간) 함께 움직인다(총구 불꽃: 쏘며 움직여도 총에 붙어 있게). 없으면 그 자리에 남는다.
    // follow가 사라지면(장면이 바뀜) 그 효과도 함께 사라지고 풀에서 빠진다.
    public sealed class Effects : MonoBehaviour
    {
        public const int PoolSize = 32;
        static readonly int KindCount = System.Enum.GetValues(typeof(EffectKind)).Length;

        [SerializeField] ParticleSystem[] prefabs = new ParticleSystem[0];   // EffectKind 순서. 빈 칸은 그 효과를 내지 않는다

        static Effects _active;
        static int[] _played = new int[KindCount];
        static Vector3[] _lastAt = new Vector3[KindCount];
        static float[] _lastScale = new float[KindCount];

        List<ParticleSystem>[] _pools;
        int[] _oldest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _active = null;
            _played = new int[KindCount];
            _lastAt = new Vector3[KindCount];
            _lastScale = new float[KindCount];
        }

        public static void Play(EffectKind kind, Vector3 at, Vector3 normal, float scale = 1f, Transform follow = null)
        {
            int index = (int)kind;
            _played[index]++;
            _lastAt[index] = at;
            _lastScale[index] = scale;
            if (_active != null) _active.Spawn(index, at, normal, scale, follow);
        }

        // 검사용: 지금까지 낸 횟수(장면에 Effects가 없어도 센다), 마지막으로 낸 자리와 크기.
        public static int PlayedCount(EffectKind kind) => _played[(int)kind];
        public static Vector3 LastPosition(EffectKind kind) => _lastAt[(int)kind];
        public static float LastScale(EffectKind kind) => _lastScale[(int)kind];

        public int InstanceCount(EffectKind kind) => _pools == null ? 0 : _pools[(int)kind].Count;

        static readonly System.Predicate<ParticleSystem> IsGone = particles => particles == null;

        void OnEnable() => _active = this;

        void OnDisable()
        {
            if (_active == this) _active = null;
        }

        void Spawn(int kind, Vector3 at, Vector3 normal, float scale, Transform follow)
        {
            if (kind >= prefabs.Length || prefabs[kind] == null) return;
            if (_pools == null)
            {
                _pools = new List<ParticleSystem>[KindCount];
                for (int i = 0; i < KindCount; i++) _pools[i] = new List<ParticleSystem>();
                _oldest = new int[KindCount];
            }
            var pool = _pools[kind];
            pool.RemoveAll(IsGone);
            if (_oldest[kind] >= pool.Count) _oldest[kind] = 0;
            ParticleSystem particles = null;
            foreach (var candidate in pool)
                if (!candidate.IsAlive(true))
                {
                    particles = candidate;
                    break;
                }
            if (particles == null && pool.Count < PoolSize)
            {
                particles = Instantiate(prefabs[kind], transform);
                pool.Add(particles);
            }
            else if (particles == null)
            {
                particles = pool[_oldest[kind]];
                _oldest[kind] = (_oldest[kind] + 1) % PoolSize;
            }
            var place = particles.transform;
            place.SetPositionAndRotation(at, normal.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(normal) : Quaternion.identity);
            if (place.parent != transform) place.SetParent(transform, true);
            place.localScale = Vector3.one * scale;
            if (follow != null) place.SetParent(follow, true);   // 지금의 크기·자리를 지킨 채 붙인다
            foreach (var part in particles.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = part.main;
                main.simulationSpace = follow != null ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            }
            particles.gameObject.SetActive(true);
            particles.Clear(true);
            particles.Play(true);
        }
    }
}
