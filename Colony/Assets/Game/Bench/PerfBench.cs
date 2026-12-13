using System;
using System.Collections;
using Colony.Core;
using Colony.Game;
using UnityEngine;

namespace Colony.Bench
{
    // 성능 측정용 실행 파일에만 들어간다(COLONY_BENCH가 정의된 빌드에서만 컴파일된다).
    // 한 판 장면의 첫 구역에서 섞인 적 20마리(떼 14, 점액 4, 큰 것 2)를 한꺼번에 내보내고,
    // 모두 살아 있고 체력 막대가 보이는 동안 초당 화면 수를 재서 로그에 남긴 뒤 끝낸다.
    public sealed class PerfBench : MonoBehaviour
    {
        // 적 수. 실행할 때 -bench-enemies <수>로 바꿀 수 있다(0이면 적을 내보내지 않는다).
        static int Enemies = 20;
        const float WindowSeconds = 5f;
        const float GatherSeconds = 2f;           // 적이 플레이어 주위로 몰려들 시간
        const float GiveUpSeconds = 30f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-bench-enemies");
            if (at >= 0 && at + 1 < args.Length) Enemies = int.Parse(args[at + 1]);
            foreach (var tuning in Resources.FindObjectsOfTypeAll<EncounterTuning>())
                tuning.maxAlive = Math.Max(tuning.maxAlive, Enemies);
            var player = FindAnyObjectByType<Player>();
            if (player != null)
            {
                player.Body.Init(1000000);   // 측정 중에 전사해 장면이 다시 시작되지 않게
                player.SetControlEnabled(false);   // 측정 창에 들어간 키보드·마우스 입력이 결과를 흐트러뜨리지 않게
            }
            new GameObject("PerfBench").AddComponent<PerfBench>();
        }

        IEnumerator Start()
        {
            var director = FindAnyObjectByType<RunDirector>();
            while (director.CurrentZone == null) yield return null;
            var encounter = director.CurrentZone.Encounter;
            var player = FindAnyObjectByType<Player>();
            FindAnyObjectByType<Hud>().SetEncounter(encounter);
            int spitters = Enemies / 5, brutes = Enemies / 10;
            var wave = new WaveSpec { Swarmers = Enemies - spitters - brutes, Spitters = spitters, Brutes = brutes };
            if (Enemies > 0) encounter.BeginWaves(player.Body, player.Weapon, null, new[] { wave }, 9);

            float giveUp = Time.realtimeSinceStartup + GiveUpSeconds;
            while (encounter.Alive < Enemies && Time.realtimeSinceStartup < giveUp) yield return null;
            yield return new WaitForSecondsRealtime(GatherSeconds);
            // 모든 적의 체력 막대가 보이도록 한 번씩 살짝 맞힌다(가장 무거운 화면). 죽으면 목록에서 빠지므로 뒤에서부터.
            for (int i = encounter.Enemies.Count - 1; i >= 0; i--) encounter.Enemies[i].GetComponent<Damageable>().ApplyDamage(1);

            string synced = null, unsynced = null;
            yield return Measure(encounter, r => synced = r);
            QualitySettings.vSyncCount = 0;               // 여유가 얼마나 있는지 보려고 주사율 맞춤을 끈다
            yield return Measure(encounter, r => unsynced = r);

            Debug.Log($"COLONY_BENCH 적 {Enemies}마리(떼 {wave.Swarmers}, 점액 {spitters}, 큰 것 {brutes}) 기준, " +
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
