using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colony.Game
{
    // 플레이어가 전사하면 조작을 끄고 잠시 뒤 처음부터 다시 시작한다. 다시 시작은 이곳 한 군데서만 한다.
    public sealed class GameLoop : MonoBehaviour
    {
        const float KillPlaneY = -10f;           // 이 높이 아래로 떨어지면 전사
        const float RestartDelaySeconds = 2f;

        [SerializeField] Player player;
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
            if (player != null && !_begun) Begin(player, hud);
        }

        public void Begin(Player target, Hud hudToBind = null)
        {
            player = target;
            hud = hudToBind;
            _begun = true;
            player.Body.Health.Died += OnPlayerDied;
            if (hud != null) hud.Bind(player, this);
        }

        void Update()
        {
            if (!_begun) return;
            if (!IsOver)
            {
                if (player.transform.position.y < KillPlaneY) player.Body.ApplyDamage(int.MaxValue);
                return;
            }
            if (Time.time >= _restartAt) Restart();
        }

        // 새 판을 시작한다(한 번만). 전사 뒤에는 저절로, 판을 끝낸 뒤에는 클릭으로 부른다.
        public void Restart()
        {
            if (_restarted) return;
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
