using UnityEngine;

namespace Colony.Game
{
    // 적의 소리(적 프리팹에 붙는다): 맞으면 신음(잦으면 거름), 죽으면 비명, 살아 있는 동안 가끔 울음.
    // 보스는 울음 대신 포효를 쓰고, 단계가 바뀔 때마다도 포효한다.
    public sealed class CreatureVoice : MonoBehaviour
    {
        const float HurtGapSeconds = 0.3f;

        [SerializeField] SoundCue call = SoundCue.EnemyCall;
        [SerializeField] Vector2 callEvery = new Vector2(6f, 14f);   // 초. 0이면 울지 않음

        Damageable _body;
        EnemyBoss _boss;
        float _nextCall;
        float _lastHurt = -1f;
        int _phase;
        bool _dead;

        void Start()
        {
            _body = GetComponent<Damageable>();
            _boss = GetComponent<EnemyBoss>();
            if (_body != null)
            {
                _body.Damaged += OnDamaged;
                _body.Died += OnDied;
            }
            _phase = _boss != null ? _boss.Phase : 0;
            ScheduleCall();
        }

        void OnDestroy()
        {
            if (_body == null) return;
            _body.Damaged -= OnDamaged;
            _body.Died -= OnDied;
        }

        void Update()
        {
            if (_dead) return;
            if (_boss != null && _boss.Phase != _phase)
            {
                _phase = _boss.Phase;
                SoundBoard.Play(SoundCue.BossRoar, transform.position);
            }
            if (callEvery.y > 0f && Time.time >= _nextCall)
            {
                SoundBoard.Play(call, transform.position);
                ScheduleCall();
            }
        }

        void ScheduleCall() => _nextCall = Time.time + Random.Range(callEvery.x, callEvery.y);

        void OnDamaged(int amount)
        {
            if (_dead || _body.Health.IsDead) return;
            if (_lastHurt >= 0f && Time.time - _lastHurt < HurtGapSeconds) return;
            _lastHurt = Time.time;
            SoundBoard.Play(SoundCue.EnemyHurt, transform.position);
        }

        void OnDied()
        {
            if (_dead) return;
            _dead = true;
            SoundBoard.Play(SoundCue.EnemyDie, transform.position);
        }
    }
}
