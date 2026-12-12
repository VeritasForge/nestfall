using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colony.Game
{
    // 한 판의 흐름: 플레이어가 전사하면 조작을 끄고 잠시 뒤 처음부터 다시 시작한다.
    public sealed class GameLoop : MonoBehaviour
    {
        const float KillPlaneY = -10f;           // 이 높이 아래로 떨어지면 전사
        const float RestartDelaySeconds = 2f;

        [SerializeField] Player player;
        [SerializeField] WaveSpawner waves;
        [SerializeField] Hud hud;

        bool _begun;
        float _restartAt;
        bool _restarted;

        public bool IsOver { get; private set; }
        public event Action PlayerDied;           // 한 번만 발생

        // 다시 시작하는 방법. 기본은 현재 장면을 다시 불러오는 것이다.
        public Action RestartAction { get; set; } = ReloadActiveScene;

        void Awake()
        {
            // 화면 주사율에 맞춰 그린다. 끄면 초당 수천 장을 그리며 열과 전력을 낭비한다.
            QualitySettings.vSyncCount = 1;
        }

        void Start()
        {
            if (player != null && !_begun) Begin(player, waves, hud);
        }

        public void Begin(Player target, WaveSpawner waveSpawner = null, Hud hudToBind = null)
        {
            player = target;
            waves = waveSpawner;
            hud = hudToBind;
            _begun = true;
            player.Body.Health.Died += OnPlayerDied;
            if (waves != null) waves.Begin(player.Body, player.Weapon);
            if (hud != null) hud.Bind(player, waves, this);
        }

        void Update()
        {
            if (!_begun) return;
            if (!IsOver)
            {
                if (player.transform.position.y < KillPlaneY) player.Body.ApplyDamage(int.MaxValue);
                return;
            }
            if (_restarted || Time.time < _restartAt) return;
            _restarted = true;
            RestartAction?.Invoke();
        }

        void OnPlayerDied()
        {
            if (IsOver) return;
            IsOver = true;
            player.SetControlEnabled(false);
            _restartAt = Time.time + RestartDelaySeconds;
            PlayerDied?.Invoke();
        }

        static void ReloadActiveScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
