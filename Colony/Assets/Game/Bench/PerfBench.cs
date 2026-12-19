using System;
using System.Collections;
using System.Reflection;
using Colony.Core;
using Colony.Game;
using UnityEngine;

namespace Colony.Bench
{
    // 성능 측정용 실행 파일에만 들어간다(COLONY_BENCH가 정의된 빌드에서만 컴파일된다).
    // 한 판 장면의 첫 구역에서 섞인 적 20마리(떼 14, 점액 4, 큰 것 2)를 한꺼번에 내보내고,
    // 모두 살아 있고 체력 막대가 보이는 동안 초당 화면 수를 재서 로그에 남긴 뒤 끝낸다.
    // -bench-boss를 주면 대신 둥지 중심을 멀리 하나 만들어 보스전을 열고, 2단계로 만들어 불러낸 떼 생물이 최대(8)가 된 상태를 잰다.
    public sealed class PerfBench : MonoBehaviour
    {
        // 적 수. 실행할 때 -bench-enemies <수>로 바꿀 수 있다(0이면 적을 내보내지 않는다).
        static int Enemies = 20;
        static bool Boss;
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        const float WindowSeconds = 5f;
        const float GatherSeconds = 2f;           // 적이 플레이어 주위로 몰려들 시간
        const float GiveUpSeconds = 30f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bench-enemies");
            if (at >= 0 && at + 1 < args.Length) Enemies = int.Parse(args[at + 1]);
            Boss = Array.IndexOf(args, "-bench-boss") >= 0;
            // Jay의 저장(해금)에 따라 측정이 달라지지 않게, 판이 시작하기(Start) 전에 저장 위치를 빈 임시 파일로 바꾼다.
            string save = System.IO.Path.Combine(Application.temporaryCachePath, "bench-progress.json");
            if (System.IO.File.Exists(save)) System.IO.File.Delete(save);
            SaveStore.Default = new SaveStore(save);
            DropSequence.Disabled = true;    // 판을 시작할 때의 강하 장면(시간 멈춤) 없이 바로 전투를 잰다
            foreach (var tuning in Resources.FindObjectsOfTypeAll<EncounterTuning>())
                tuning.maxAlive = Math.Max(tuning.maxAlive, Enemies);
            var player = FindAnyObjectByType<Player>();
            if (player != null)
            {
                player.Invulnerable = true;   // 측정 중에 전사해 적 출현이 멈추지 않게(판이 시작할 때 체력을 다시 정하므로 체력 대신 무적)
                player.SetControlEnabled(false);   // 측정 창에 들어간 키보드·마우스 입력이 결과를 흐트러뜨리지 않게
            }
            new GameObject("PerfBench").AddComponent<PerfBench>();
        }

        IEnumerator Start()
        {
            var director = FindAnyObjectByType<RunDirector>();
            while (director.CurrentZone == null) yield return null;
            var player = FindAnyObjectByType<Player>();
            if (Boss)
            {
                yield return BossFight(director, player);
                yield break;
            }
            var encounter = director.CurrentZone.Encounter;
            FindAnyObjectByType<Hud>().SetEncounter(encounter);
            int spitters = Enemies / 5, brutes = Enemies / 10;
            var wave = new WaveSpec { Swarmers = Enemies - spitters - brutes, Spitters = spitters, Brutes = brutes };
            if (Enemies > 0) encounter.BeginWaves(player.Body, player.Weapon, null, new[] { wave }, 9);

            float giveUp = Time.realtimeSinceStartup + GiveUpSeconds;
            while (encounter.Alive < Enemies && Time.realtimeSinceStartup < giveUp) yield return null;
            // 적이 다 나오지 않았으면 결과 줄에 무효라고 적고, 원인을 찾을 수 있게 그때의 상태를 함께 남긴다.
            string invalid = encounter.Alive < Enemies
                ? $" | 측정 무효: 적 {encounter.Alive}/{Enemies}마리만 나옴(시간 배율 {Time.timeScale}, 웨이브 {encounter.Wave}, 깊이 {director.Depth}, " +
                  $"보급 화면 {FindAnyObjectByType<SupplyScreen>()?.IsOpen}, 멈춤 메뉴 {FindAnyObjectByType<PauseMenu>()?.IsOpen}, 조작 {player.ControlEnabled})"
                : "";
            yield return new WaitForSecondsRealtime(GatherSeconds);
            // 모든 적의 체력 막대가 보이도록 한 번씩 살짝 맞힌다(가장 무거운 화면). 죽으면 목록에서 빠지므로 뒤에서부터.
            for (int i = encounter.Enemies.Count - 1; i >= 0; i--) encounter.Enemies[i].GetComponent<Damageable>().ApplyDamage(1);

            string synced = null, unsynced = null;
            yield return Measure(encounter, r => synced = r);
            QualitySettings.vSyncCount = 0;               // 여유가 얼마나 있는지 보려고 주사율 맞춤을 끈다
            yield return Measure(encounter, r => unsynced = r);

            Debug.Log($"COLONY_BENCH 적 {Enemies}마리(떼 {wave.Swarmers}, 점액 {spitters}, 큰 것 {brutes}) 기준, " +
                      $"화면 {Screen.width}x{Screen.height}, 주사율 {Screen.currentResolution.refreshRateRatio.value:F0}Hz | "
                      + $"vSync 켬: {synced} | vSync 끔: {unsynced}{invalid}");
            Application.Quit();
        }

        // 판의 둥지 중심 프리팹을 첫 구역에서 먼 곳(z 200)에 만들어 보스전을 열고, 보스를 2단계로 만든 뒤
        // 불러낸 떼 생물이 최대가 되면 잰다. 측정 빌드에만 들어가므로 판의 숨은 값을 그대로 읽어 쓴다.
        static IEnumerator BossFight(RunDirector director, Player player)
        {
            var prefab = (ZoneLayout)typeof(RunDirector).GetField("nestCore", Private).GetValue(director);
            var core = Instantiate(prefab, new Vector3(0f, 0f, 200f), Quaternion.identity);
            core.gameObject.SetActive(true);
            core.Encounter.Configure(
                (EncounterTuning)typeof(RunDirector).GetField("encounterTuning", Private).GetValue(director),
                (EnemyRoster)typeof(RunDirector).GetField("roster", Private).GetValue(director),
                (AmmoPickup)typeof(RunDirector).GetField("ammoPickup", Private).GetValue(director),
                core.SpawnPoints);
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(core.Entry.position + new Vector3(0f, 0.1f, 4f), Quaternion.identity);
            controller.enabled = true;
            yield return null;

            var fight = core.GetComponent<Colony.Game.BossFight>();
            var tuning = (BossTuning)typeof(Colony.Game.BossFight).GetField("tuning", Private).GetValue(fight);
            tuning.summonInterval2 = 0.5f;                // 측정을 빨리 시작하려고 불러내기 간격만 줄인다
            fight.Begin(core.Encounter, player.Body, player.Weapon, player.Stats);
            var hud = FindAnyObjectByType<Hud>();
            hud.SetEncounter(core.Encounter);
            var bossBody = fight.Boss.GetComponent<Damageable>();
            hud.ShowBoss("둥지 여왕", bossBody.Health);
            bossBody.ApplyDamage(bossBody.Health.Max / 2);   // 2단계: 불러내기
            float giveUp = Time.realtimeSinceStartup + GiveUpSeconds;
            while (fight.SummonedAlive < tuning.summonMaxAlive && Time.realtimeSinceStartup < giveUp) yield return null;
            yield return new WaitForSecondsRealtime(GatherSeconds);

            string synced = null, unsynced = null;
            yield return Measure(core.Encounter, r => synced = r);
            QualitySettings.vSyncCount = 0;
            yield return Measure(core.Encounter, r => unsynced = r);
            Debug.Log($"COLONY_BENCH 보스전(보스 + 불러낸 떼 {fight.SummonedAlive}) 기준, " +
                      $"화면 {Screen.width}x{Screen.height}, 주사율 {Screen.currentResolution.refreshRateRatio.value:F0}Hz | "
                      + $"vSync 켬: {synced} | vSync 끔: {unsynced}");
            Application.Quit();
        }

        static IEnumerator Measure(ZoneEncounter encounter, Action<string> done)
        {
            yield return null;                            // 설정을 바꾼 프레임은 빼고 잰다
            int frames = 0, over20 = 0, minAlive = int.MaxValue;
            var drops = new System.Text.StringBuilder();
            float worst = 0f, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < WindowSeconds)
            {
                yield return null;
                frames++;
                float dt = Time.unscaledDeltaTime;
                if (dt > worst) worst = dt;
                if (dt > 0.020f) { over20++; drops.Append($" {Time.realtimeSinceStartup - t0:F2}s"); }
                minAlive = Mathf.Min(minAlive, encounter.Alive);
            }
            float elapsed = Time.realtimeSinceStartup - t0;
            done($"평균 {frames / elapsed:F1}장/초, 20ms 넘는 프레임 {over20}개({drops} ), 가장 긴 프레임 {worst * 1000f:F1}ms, 측정 중 최소 적 수 {minAlive}");
        }
    }
}
