# 3단계: 처음과 끝 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 게임을 켜면 걸어 다니는 수송선에서 시작해 강하정으로 출발하고, 구역 9개와 둥지 중심의 보스를 지나 엔딩을 본다. 죽으면 수송선으로 돌아오고, 판에서 모은 시료와 기록 조각이 남아 장비를 영구히 해금한다. 진행은 이 컴퓨터의 파일에 저장된다.

**Architecture:** 진행(시료, 해금 단계, 찾은 기록)과 그 규칙, 기록 고르기, 보스의 판단은 엔진을 모르는 `Colony.Core`에 두고 EditMode 검사로 고정한다. 파일 읽기·쓰기(`SaveStore`)와 장면 전환(`SceneFlow`)은 `Colony.Game`에 둔다. 장면은 수송선(`Ship`)과 한 판(`Run`) 둘이고, 판이 끝나면 결과를 저장한 뒤 수송선 장면을 연다. 보스전은 둥지 중심 프리팹(구역과 같은 틀)에서 기존 구역 전투(`ZoneEncounter`)에 보스와 불러낸 떼 생물을 맡겨 레이더·탄약·처치 집계를 그대로 쓴다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.3, Input System(코드 정의 입력), AI Navigation 2.0.17, uGUI + TextMesh Pro(Noto Sans KR, 코드로 만드는 화면), `JsonUtility`, Unity Test Framework(EditMode/PlayMode), Unity CLI(`~/.unity/bin/unity`).

**Spec:** `/Users/jay/workspace/nestfall/docs/superpowers/specs/2026-12-14-stage3-start-and-end-design.md` (바탕: `docs/superpowers/specs/2026-12-13-colony-shooter-design.md` 5절 3단계, 7절 저장)

## Global Constraints

- Unity `6000.7.0f1`, Universal Render Pipeline, 대상 기기 Mac, 조작은 키보드와 마우스.
- 성능 기준: 기준 장비(Apple M5 MacBook Air)에서 1920×1080, 초당 60장(측정값 59 이상). 보스전(보스 + 불러낸 떼 생물)도 같다.
- 게임 속 글자는 한국어.
- 다른 영화나 게임의 이름, 괴물, 부대, 회사, 맵, 생김새를 쓰지 않는다.
- 외부 자원은 무료만 쓴다. 저장소에 넣는 외부 파일은 CC0 또는 CC-BY(출처 표시)만.
- 3단계는 회색 상자. 수송선, 보스, 엔딩 화면 모두 회색 모양과 글자로 만든다. 모델·소리는 4단계.
- 판 도중에는 저장하지 않는다. 판이 끝나 수송선으로 돌아올 때(전사, 엔딩)와 장비를 해금할 때만 저장한다.
- 자동 검사와 확인 스크립트는 Jay의 실제 저장 파일을 쓰지 않는다.
- 작업 하나가 끝나면 플레이할 수 있어야 한다. 커밋하면 바로 `git push`(작업 갈래 `stage3-start-and-end`). main에 합치기, 강제 push, PR은 Jay가 요청할 때만.
- Jay에게 Unity 화면 작업을 시키지 않는다. 확인은 자동 검사, 재생 상태 확인 스크립트, 캡처로 하고, Jay는 플레이만 한다.
- 커밋 끝줄: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`

## Review Focus

설계가 말하지 않았지만 플레이하는 사람이 부딪히기 쉬운 상황이다. 각 줄의 검사는 표의 Task에 들어 있다.

| 상황 | 기대하는 동작 | 검사가 있는 곳 |
|---|---|---|
| 저장하는 도중에 게임이 꺼지거나 파일이 깨짐 | 옛 파일이 그대로 남거나(새 내용은 임시 파일에 다 쓴 뒤에만 바꿔 넣음), 깨진 파일이면 처음 상태로 시작하고 깨진 파일은 이름을 바꿔 남긴다 | Task 1 `Save_writes_a_temp_file_then_replaces`, `Broken_file_starts_fresh_and_is_kept_aside` |
| 자동 확인 스크립트가 저장 위치를 바꾼 채 끝남 | 다음 ▶ 재생(Jay의 플레이)은 진짜 저장 파일을 쓴다. 이 프로젝트는 재생할 때 정적 값이 초기화되지 않으므로(도메인 다시 불러오기 꺼짐) 재생 시작마다 되돌린다 | Task 1 `Default_store_is_reset_when_play_starts` |
| 보스가 죽는 프레임에 플레이어도 죽음 | 판의 끝은 한 번만 기록된다(먼저 일어난 쪽). 승리했으면 그 뒤 피해는 받지 않는다 | Task 7 `Boss_and_player_dying_together_finish_once` |
| 단말기 화면을 E로 닫음 | 닫힌 그 프레임의 E로 같은 단말기가 다시 열리지 않는다. Esc로도 닫힌다 | Task 3 `E_closes_the_screen_without_reopening_it` |
| 보급품 화면이 뜨자마자 R을 누르거나 연타 | 0.4초 입력 지연을 따르고, 다시 뽑기는 판마다 해금 단계만큼만 된다 | Task 4 `Reroll_is_used_once_and_respects_the_input_delay` |

## 이 계획을 쓰기 전에 확인한 것

- 재생에 들어갈 때 도메인을 다시 불러오지 않는다: `ProjectSettings/EditorSettings.asset`의 `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 1`. 그래서 정적 값(`SaveStore.Default`, `RunHandoff.LastResult`)은 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`로 재생 시작마다 되돌린다.
- 저장 위치: `Application.persistentDataPath`(회사 `DefaultCompany`, 제품 `Colony`). 에디터 재생과 Mac 실행 파일이 같은 곳을 쓴다.
- `Colony.Core`는 엔진을 참조하지 않는다(`noEngineReferences: true`). 저장 모양(`ProgressData`)은 `[Serializable]` 공개 필드로 Core에 두고, `JsonUtility`는 Game의 `SaveStore`에서만 쓴다.
- 다시 시작은 `GameLoop.Restart()` 한 곳이고 `RestartAction`의 기본값은 장면 다시 불러오기다. 이 이름을 쓰는 곳이 10개 파일(검사 7, 확인 스크립트 2, `RunDirector`)이라 이름은 그대로 두고 기본값만 "수송선 장면 열기"로 바꾼다("다시 시작 = 수송선에서 다음 대원이 다시 나간다").
- 소총은 한 발 25, 초당 10발(`Tuning/Rifle.asset`). 보스 체력 6000은 쉬지 않고 다 맞혀도 24초다.
- 빌드 장면 목록은 지금 `RunBuilder.BuildRunScene`이 `Run`만 넣는다. 3단계부터는 `ShipBuilder`가 `[Ship, Run]`으로 정하고 `RunBuilder`는 목록을 건드리지 않는다. 측정 빌드(`BenchBuild.cs`)는 자기 목록을 따로 쓴다.
- 플레이어 프리팹의 총 모형은 `ArenaBuilder.BuildGun`이 만든 `Gun` 오브젝트다.

## 모든 명령에 공통으로 쓰는 것

```bash
export PATH="$HOME/.unity/bin:$PATH"
PROJECT=/Users/jay/workspace/nestfall/Colony
cd $PROJECT
bash AgentScripts/recompile.sh                 # 컴파일 오류가 있으면 0이 아닌 값
bash AgentScripts/run-tests.sh all             # 실패나 0개면 0이 아닌 값. editor | playmode 로 좁힐 수 있다
bash AgentScripts/playcheck.sh <file.cs> [초]   # 재생 → 확인 스크립트 → 콘솔 오류 수 → 정지
unity command script run --file AgentScripts/<Builder>.cs --entry <Builder>.<Method> --project-path $PROJECT
```

도구 스크립트는 Jay가 재생 중이면 끝날 때까지 기다린다(`wait-idle.sh`).

## 모든 Task의 마지막에 하는 일

1. `bash AgentScripts/run-tests.sh all` → 실패 0.
2. `unity command console status --project-path $PROJECT` → `consoleErrors: 0`.
3. 검사·빌드가 바꾼 글꼴 파일(`NotoSansKR-Bold SDF.asset`, `LiberationSans SDF.asset`)은 새 글자를 위해 바꾼 게 아니면 `git checkout --`으로 되돌린다. 새 한글 글자가 들어간 화면을 만든 Task는 바뀐 글꼴 파일을 함께 커밋한다.
4. 장면을 다시 만든 Task는 에디터에 `Ship` 장면을 열어 둔다(Jay가 ▶를 누르면 수송선에서 시작하게).
5. 커밋하고 `git push`.

## 쓰는 스킬

| Task | 스킬 |
|---|---|
| 전부 | `superpowers:test-driven-development`, `unity-cli`(`references/playmode-verification-loop.md`) |
| 3, 4, 5, 8 (화면) | `create-ui`(uGUI, 코드로 만듦) |
| 6, 7 (보스) | `craft-game-floors`(`references/game-feel.md`의 예고 동작) |
| 7 (둥지 중심 길 찾기) | `initialize-ai-navigation` |
| 10 | `code-review`, `superpowers:verification-before-completion` |

## File Structure

경로는 `Colony/Assets/Game/` 기준(검사는 `Colony/Assets/Tests/`, 도구는 `Colony/AgentScripts/`).

```
Core/
  Unlocks.cs          장비 해금 6종의 이름표와 단계별 비용
  Progress.cs         진행(시료, 해금 단계, 찾은 기록, 출동 횟수, 엔딩, 최고 기록)과 그 규칙, 저장 모양, 판의 결과, 시작 장비
  RecordPicker.cs     이번 판에 놓을 기록 고르기(못 찾은 것 중 번호가 앞선 것부터)
  Story.cs            출동 안내, 기록 조각 12개, 엔딩 글, 제작진 목록
  BossBrain.cs        보스의 판단(세 단계, 연발·내려찍기·돌진·불러내기)
  TimeText.cs         "m:ss"와 판 기록 문장
  RunPlan.cs          (고침) 기록을 놓을 깊이
Runtime/Flow/
  SaveStore.cs        저장 파일 읽기·쓰기(임시 파일에 쓴 뒤 바꿔 넣기), 깨진 파일 남기기
  SceneFlow.cs        장면 이름과 여는 함수(Ship, Run)
  RunHandoff.cs       판 → 수송선으로 넘기는 지난 판 결과(메모리)
  RunDirector.cs      (고침) 시작 장비, 시료, 기록, 판의 끝 저장, 둥지 중심과 보스전, 엔딩
  GameLoop.cs         (고침) 다시 시작 = 수송선 장면 열기
Runtime/Ship/
  Terminal.cs         단말기(안내 문구, 쓰임 알림)
  Interactor.cs       바라보는 단말기 찾기, E로 쓰기
  ShipDirector.cs     수송선의 흐름(진행 읽기, 안내·깨어남 글, 단말기 연결, 출발)
Runtime/Zones/
  BossFight.cs        둥지 중심의 보스전(보스 만들기, 불러내기, 쓰러뜨림)
  ZoneEncounter.cs    (고침) 바깥에서 만든 적 맡기, 떼 생물 하나 만들기
Runtime/Enemies/EnemyBoss.cs, Runtime/Tuning/BossTuning.cs
Runtime/Combat/RecordPickup.cs
Runtime/Ui/
  ShipHud.cs          수송선 화면(조준점, 단말기 안내, 가진 시료)
  MessageScreen.cs    출동 안내·깨어남 글(클릭하면 닫힘)
  ArmoryScreen.cs     장비 해금 화면
  RecordsScreen.cs    기록 읽기 화면
  EndingScreen.cs     엔딩 글 → 제작진 → 판 기록
  Hud.cs, SupplyScreen.cs  (고침) 시료, 기록 점, 보스 막대 / 다시 뽑기
AgentScripts/
  ShipBuilder.cs      (새로) 수송선 장면, 빌드 장면 목록 [Ship, Run]
  ArenaBuilder.cs     (고침) 보스·기록 프리팹, 총 모형 연결, 시료 값
  ZoneBuilder.cs      (고침) 둥지 중심 프리팹
  RunBuilder.cs       (고침) 둥지 중심·기록 프리팹 연결, 빌드 목록은 건드리지 않음
  checks/ship.cs, checks/boss.cs, checks/loop.cs (새로), checks/run-bot.cs (보스까지)
```

## 시작 수치 (모두 수치 자산이나 한 곳의 상수에 두어 플레이 의견으로 고친다)

| 대상 | 값 |
|---|---|
| 시료 | 떼 생물 1, 점액 생물 2, 큰 생물 5, 보스 50(`EnemyTuning.sampleValue`), 구역 정리 +5(`EncounterTuning.zoneClearSamples`) |
| 장비 해금 | 강화 방탄복(최대 체력 +20) 60/120/200, 보조 추진기(대시 +1) 250, 산탄총 휴대 150, 유탄 발사기 휴대 300, 선발 보급 200, 재보급 요청 150 |
| 기록 | 판마다 최대 2개, 무기 상자가 없는 서로 다른 깊이에, 얕은 깊이에 번호가 앞선 것 |
| 보스 몸 | 체력 6000, 속도 2.2(3단계에서 ×1.5), 밀려남 0, 키 4m 안팎 |
| 보스 연발 | 3발 부채꼴(±14°), 0.12초 간격, 탄속 16, 한 발 12, 거리 24m 안, 준비 0.6초, 간격 1단계 3.0 / 2단계 2.5 / 3단계 2.0초 |
| 보스 내려찍기 | 거리 4.5m 안, 준비 0.8초, 피해 35, 반경 5m(앞쪽 반원) |
| 보스 돌진(3단계만) | 거리 14m 안, 준비 0.9초, 속도 16, 0.8초, 피해 30, 간격 5초 |
| 보스 그 밖 | 공격 뒤 숨 고르기 0.9초, 단계가 바뀔 때 예고 1.5초, 불러내기(2단계부터) 간격 2단계 6초 / 3단계 5초, 한 번에 3마리, 불러낸 것 동시에 최대 8 |
| 수송선 | 방 12×12m, 천장 4m. 단말기는 서쪽(기록)·동쪽(장비)·북쪽(강하정), 쓰는 거리 2m |
| 엔딩 | 보스가 쓰러진 뒤 2초 정적, 1초 동안 어두워짐, 장마다 0.6초 입력 지연 |

---

### Task 1: 진행 규칙과 저장 파일

**이 Task가 끝나면:** 게임 화면은 그대로다. 진행의 규칙(해금 비용, 시작 장비, 판의 결과 더하기)과 저장 파일 읽기·쓰기가 검사로 고정된다.

**Files:**
- Create: `Core/Unlocks.cs`, `Core/Progress.cs`, `Runtime/Flow/SaveStore.cs`, `Tests/EditMode/ProgressTests.cs`, `Tests/PlayMode/SaveStoreTests.cs`

**Interfaces:**
- Produces:
  - `enum UnlockId { ArmoredVest, AuxThruster, CarryShotgun, CarryLauncher, AdvanceSupply, Resupply }`
  - `UnlockDef { UnlockId Id; string Title; string Description; int[] Costs; int MaxLevel => Costs.Length }`, `UnlockCatalog.All`(위 순서), `UnlockCatalog.Get(UnlockId)`
  - `[Serializable] ProgressData { int version = 1; int samples; int[] unlockLevels; int[] foundRecords; int sorties; bool endingSeen; float bestClearSeconds; }`
  - `RunResult { int Samples; IReadOnlyList<int> Records; bool Won; float Seconds; int Depth }` (Depth: 마지막으로 들어간 깊이, 둥지 중심은 10)
  - `readonly struct Loadout { int MaxHealthBonus; int ExtraDashCharges; bool StartWithShotgun; bool StartWithLauncher; bool AdvanceSupply; int Rerolls }`
  - `Progress`: `int Samples`, `int Sorties`, `bool EndingSeen`, `float BestClearSeconds`(0이면 아직 없음), `IReadOnlyCollection<int> FoundRecords`, `int Level(UnlockId)`, `int NextCost(UnlockId)`(최고 단계면 -1), `bool TryUnlock(UnlockId)`, `Loadout Loadout`, `void RecordRun(RunResult)`, `ProgressData ToData()`, `static Progress FromData(ProgressData)`
  - `SaveStore(string path)`, `const string FileName = "progress.json"`, `string Path`, `Progress Load()`, `void Save(Progress)`, `static SaveStore Default { get; set; }`(처음 읽을 때 `persistentDataPath/progress.json`, 재생 시작마다 null로 되돌림)

- [x] **Step 1: 실패하는 검사**

```csharp
// EditMode ProgressTests
[Test] public void Unlock_spends_samples_and_raises_the_level()      // 시료 100: ArmoredVest → true, 시료 40, Level 1, NextCost 120
[Test] public void Unlock_without_enough_samples_changes_nothing()   // 시료 59: false, 시료 59, Level 0
[Test] public void Maxed_unlock_has_no_next_cost()                   // ArmoredVest 3단계 뒤 NextCost -1, TryUnlock false
[Test] public void Loadout_follows_the_unlock_levels()               // 방탄복 2 → MaxHealthBonus 40, 추진기 1 → ExtraDashCharges 1, 재보급 1 → Rerolls 1
[Test] public void RecordRun_adds_samples_records_and_a_sortie()     // {Samples 37, Records [1,2]} → Samples +37, FoundRecords {1,2}, Sorties 1
[Test] public void Won_run_marks_the_ending_and_keeps_the_best_time()  // Won 900초 → EndingSeen, Best 900; 뒤에 1000초 → 900 그대로; 800초 → 800
[Test] public void FromData_repairs_bad_values()                      // samples -5 → 0, 레벨 9 → MaxLevel, 기록 0·13·중복 → 버림, null → 새 진행
[Test] public void Data_round_trip_keeps_everything()

// PlayMode SaveStoreTests (Temp 폴더의 임시 경로)
[Test] public void Missing_file_loads_a_fresh_progress()
[Test] public void Saved_progress_loads_back()
[Test] public void Save_writes_a_temp_file_then_replaces()            // Save 뒤 Path만 있고 Path + ".tmp"는 없다. 저장 중 예외를 흉내 낸 경우(쓰기 전 임시 파일만 남은 상태) Load는 옛 내용
[Test] public void Broken_file_starts_fresh_and_is_kept_aside()       // "{깨짐" → Load는 새 진행, 같은 폴더에 progress.broken-*.json 1개
[Test] public void Default_store_is_reset_when_play_starts()          // Default = 임시 → 초기화 함수(ResetOnPlay) 호출 → Default.Path가 persistentDataPath/progress.json
```

- [x] **Step 2: 실행해서 실패 확인.** `run-tests.sh all` → 새 검사가 컴파일 오류 또는 실패.
- [x] **Step 3: 구현.** `Progress`는 `ProgressData`를 안에 두지 않고 자기 필드로 들고, `ToData`/`FromData`에서 바꾼다. `SaveStore.Save`는 `Path + ".tmp"`에 다 쓴 뒤 `File.Replace`(옛 파일이 없으면 `File.Move`). 깨진 파일은 `progress.broken-yyyyMMdd-HHmmss.json`으로 이름을 바꾼다. 재생 시작 초기화는 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)] static void ResetOnPlay()`.
- [x] **Step 4: 검사 통과, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "진행 규칙과 저장 파일" 후 push.**

---

### Task 2: 시료와 판의 결과

**이 Task가 끝나면:** 판 중에 화면 오른쪽 위에 "시료 N"이 보이고 적을 잡을 때마다 오른다. 전사하거나 9구역을 정리하면 그 판의 결과(시료, 깊이, 시간)가 저장 파일에 더해진다. 아직 수송선은 없어서 전사하면 지금처럼 새 판이 시작된다.

**Files:**
- Create: `Runtime/Flow/RunHandoff.cs`
- Modify: `Runtime/Tuning/EnemyTuning.cs`, `Runtime/Tuning/EncounterTuning.cs`, `Runtime/Enemies/Enemy.cs`, `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `AgentScripts/ArenaBuilder.cs`(점액 2, 큰 생물 5), `Tests/PlayMode/RunDirectorTests.cs`, `Tests/PlayMode/HudTests.cs`

**Interfaces:**
- Consumes: Task 1 `Progress`, `RunResult`, `SaveStore`
- Produces:
  - `EnemyTuning.sampleValue`(기본 1), `Enemy.SampleValue`, `EncounterTuning.zoneClearSamples`(기본 5)
  - `RunHandoff.LastResult`(정적, 재생 시작마다 null)
  - `RunDirector`: `SaveStore Store { get; set; }`(null이면 파일에 쓰지 않음), `Progress Progress`, `int Samples`, `RunResult Result`(판이 끝나면 채워짐), `Begin(int seed, Progress progress)`, `Begin(int seed)`(= 새 진행으로), `event Action<RunResult> RunFinished`
  - `Hud.SetSamples(int)`, `Hud.SamplesText`("시료 37")

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Kills_and_clears_add_samples()            // 깊이 1 구역 정리(떼 1마리, sampleValue 1) → Samples 1 + 5, Hud.SamplesText "시료 6"
[UnityTest] public IEnumerator Death_records_the_run_once()              // 전사 → Result.Won false, Depth 1, Progress.Sorties 1, Progress.Samples == Samples, RunFinished 1번, RunHandoff.LastResult 같음
[UnityTest] public IEnumerator Clearing_the_last_zone_records_a_won_run() // 3구역 → Result.Won true (Task 7에서 보스 처치로 옮김)
[UnityTest] public IEnumerator Run_with_a_store_saves_and_without_one_writes_nothing()  // 임시 경로 Store → 전사 뒤 파일 있음 / Store null → 파일 없음
[UnityTest] public IEnumerator Samples_plate_shows_the_count()           // HudTests
[Test] public void Last_result_is_reset_when_play_starts()               // RunHandoff.LastResult = 무엇 → 초기화 함수 → null
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** `RunDirector.Start`는 `Store = SaveStore.Default; Begin(Environment.TickCount, Store.Load())`. 처치는 각 구역 `Encounter.EnemyKilled`에서 더하고, 정리 보너스는 `OnZoneCleared`에서 더한다. 판의 끝(`Finish(bool won)`)은 한 번만: `Result` 채우기 → `Progress.RecordRun` → `Store?.Save` → `RunHandoff.LastResult` → `RunFinished`. 전사는 `OnPlayerDied`, 승리는 `CompleteRun`에서 부른다. 빌더로 `Spitter.asset` 2, `Brute.asset` 5를 넣는다: `ArenaBuilder`의 적 수치 자산을 만드는 곳에 값을 넣고, 이미 있는 자산은 새 진입점 `ArenaBuilder.SetSampleValues`로 고친다.
- [x] **Step 4: 검사 통과. `checks/run.cs` 앞에 `run.Store = null;`을 넣어 Jay의 저장을 건드리지 않게 하고 재생 확인, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "시료와 판의 결과" 후 push.**

---

### Task 3: 걸어 다니는 수송선

**이 Task가 끝나면:** 게임은 수송선에서 시작한다. 처음 켜면 출동 안내 글이 뜨고, 방을 걸어 다니며 북쪽 강하정에서 E를 누르면 첫 구역으로 간다. 전사하면 2초 뒤 수송선에서 "대원 N호 투입 준비"와 지난 판 결과를 보며 깨어난다. 기록·장비 단말기는 아직 "준비 중" 안내만 띄운다. 수송선에서는 총이 보이지 않고 쏘지 않는다.

**Files:**
- Create: `Runtime/Flow/SceneFlow.cs`, `Runtime/Ship/Terminal.cs`, `Runtime/Ship/Interactor.cs`, `Runtime/Ship/ShipDirector.cs`, `Runtime/Ui/ShipHud.cs`, `Runtime/Ui/MessageScreen.cs`, `Core/Story.cs`(출동 안내만), `Scenes/Ship.unity`, `AgentScripts/ShipBuilder.cs`, `AgentScripts/checks/ship.cs`, `Tests/PlayMode/ShipTests.cs`, `Tests/PlayMode/MessageScreenTests.cs`
- Modify: `Runtime/Flow/GameLoop.cs`, `Runtime/Player/Player.cs`, `AgentScripts/ArenaBuilder.cs`(`Player.gunView` 연결, 플레이어 프리팹 다시 만들기), `AgentScripts/RunBuilder.cs`(빌드 목록 손대지 않기), `Tests/PlayMode/GameLoopTests.cs`

**Interfaces:**
- Consumes: Task 1 `Progress`, `SaveStore`; Task 2 `RunHandoff.LastResult`
- Produces:
  - `SceneFlow.ShipScene = "Ship"`, `SceneFlow.RunScene = "Run"`, `SceneFlow.LoadShip()`, `SceneFlow.LoadRun()`
  - `GameLoop.RestartAction` 기본값 = `SceneFlow.LoadShip`(이름은 그대로)
  - `Player.SetArmed(bool)`: false면 총 모형(`gunView`)을 숨기고 사격·재장전·근접·무기 키를 무시한다. `Player.Armed`
  - `Terminal`: `string Prompt`(예: "기록 읽기"), `event Action Used`, `void Use()`
  - `Interactor`: `Init(Transform eye)`, `Terminal Current`(눈에서 앞으로 2m 안에 보이는 단말기), `bool Use()`(E가 부르는 것), `bool Enabled`
  - `ShipDirector`: `SaveStore Store`, `Progress Progress`, `Action LaunchAction`(기본 `SceneFlow.LoadRun`), `Begin(Progress progress, RunResult lastResult)`, `bool ScreenOpen`
  - `MessageScreen`: `Show(string title, string body, Action onClosed)`, `IsOpen`, `TitleText`, `BodyText`, `Close()`(클릭·E·Esc, 0.4초 입력 지연)
  - `ShipHud`: `SetPrompt(string)`(null이면 숨김), `PromptText`, `SetSamples(int)`, `SamplesText`
  - `Story.BriefingTitle`, `Story.Briefing`

- [x] **Step 1: 실패하는 검사**

```csharp
// ShipTests (InputTestFixture)
[UnityTest] public IEnumerator Looking_at_a_terminal_shows_its_prompt()     // 단말기 1.5m 앞에서 바라보면 PromptText "E  강하"; 등을 돌리거나 3m 밖이면 숨김
[UnityTest] public IEnumerator E_on_the_pod_launches_the_run()             // LaunchAction 1번
[UnityTest] public IEnumerator First_launch_shows_the_briefing()           // Sorties 0, lastResult null → TitleText == Story.BriefingTitle
[UnityTest] public IEnumerator Waking_shows_the_last_run()                 // Sorties 3, lastResult {Depth 4, Samples 86, Records [5]} → "대원 4호 투입 준비", 본문에 "구역 4에서 전사", "+86", "기록 1개"
[UnityTest] public IEnumerator E_closes_the_screen_without_reopening_it()   // 단말기로 연 화면을 0.5초 뒤 E로 닫음 → 같은 프레임·다음 프레임에 다시 열리지 않음. Esc로도 닫힘
[UnityTest] public IEnumerator Ship_player_is_unarmed()                     // SetArmed(false) → gunView 꺼짐, 클릭해도 Fired 0
// GameLoopTests
[Test] public void Default_restart_goes_to_the_ship()                      // RestartAction == SceneFlow.LoadShip
// MessageScreenTests
[UnityTest] public IEnumerator Click_right_after_opening_is_ignored_then_closes()
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.**
  - 수송선 장면(`ShipBuilder.BuildShipScene`): 12×12m 방, 천장 4m, 회색 벽. 단말기 셋은 몸통 상자 + 색 화면판(기록 하늘색, 장비 주황, 강하정은 문이 열린 좁은 칸 + 붉은 등) + `Terminal` + 충돌체. 플레이어(프리팹) 남쪽에서 북쪽을 봄. `ShipDirector`, `ShipHud`, `MessageScreen`. 빌드 장면 목록 `[Ship, Run]`.
  - 단말기·안내 화면이 열린 동안 `player.SetMenuOpen(true)`, `Interactor.Enabled = false`; 닫힌 다음 프레임에 다시 켠다.
  - 깨어남 글: 제목 `대원 {Sorties + 1}호 투입 준비`, 본문 줄 — `구역 {Depth}에서 전사`(Won이면 `둥지 중심을 무너뜨렸다`), `얻은 시료 +{Samples} (가진 시료 {Progress.Samples})`, `찾은 기록 {n}개`(0이면 줄 없음). 읽은 뒤 `RunHandoff.LastResult = null`.
  - 출동 안내 글(`Story.Briefing`, 3~5문장): 채굴 식민지와 연락이 끊겼고 해병이 조사와 소탕을 위해 강하한다. 다른 작품의 이름을 쓰지 않는다.
  - 지난 판 결과 없이 켰고 출동한 적이 있으면(Sorties > 0) 제목 `대원 {Sorties + 1}호 투입 준비`와 본문 "출동 대기"만 보인다.
  - 기록·장비 단말기는 이 Task에서 `MessageScreen`으로 "준비 중"을 띄운다(Task 4, 5에서 바꿈).
- [x] **Step 4: 장면 만들기 → 재생 확인(`checks/ship.cs`: 수송선에서 강하 → Run 장면 → 플레이어 체력 0 → 2초 뒤 Ship 장면, 깨어남 글 확인, 시작에 `SaveStore.Default`와 `run.Store`를 임시 경로로), 캡처 2장(수송선 안, 깨어남 글), 콘솔 오류 0. 에디터에 Ship 장면을 열어 둔다.**
- [x] **Step 5: 커밋 "걸어 다니는 수송선" 후 push.**

---

### Task 4: 장비 해금과 시작 장비

**이 Task가 끝나면:** 장비 단말기에서 시료로 6종을 해금한다. 해금은 바로 저장되고, 다음 판부터 효과가 있다: 체력·대시가 늘고, 산탄총·유탄 발사기를 들고 시작하며(그 무기의 상자는 나오지 않음), 선발 보급이면 첫 구역 전에 카드를 고르고, 재보급이면 카드 화면에서 R로 한 번 다시 뽑는다. **여기서 Jay의 첫 플레이를 부탁한다.**

**Files:**
- Create: `Runtime/Ui/ArmoryScreen.cs`, `Tests/PlayMode/ArmoryScreenTests.cs`
- Modify: `Runtime/Ship/ShipDirector.cs`, `Runtime/Flow/RunDirector.cs`, `Runtime/Player/Player.cs`, `Runtime/Player/PlayerMotor.cs`, `Runtime/Ui/SupplyScreen.cs`, `Tests/PlayMode/RunDirectorTests.cs`, `Tests/PlayMode/SupplyScreenTests.cs`, `Tests/PlayMode/ShipTests.cs`

**Interfaces:**
- Consumes: Task 1 `Loadout`, `UnlockCatalog`, `Progress.TryUnlock`; Task 3 `ShipDirector`
- Produces:
  - `ArmoryScreen`: `Show(Progress progress, Action<UnlockId> onUnlocked, Action onClosed)`, `RowCount`, `RowText(int)`(예: "강화 방탄복  1/3  다음 120"), `Click(int)`, `SamplesText`, `IsOpen`
  - `Player.ApplyLoadout(Loadout)`: 기본 최대 체력에 `MaxHealthBonus`를 더하고 가득 채운다. `PlayerMotor.SetBaseDashBonus(int)`
  - `SupplyScreen.Show(IReadOnlyList<UpgradeDef> options, Action<UpgradeDef> onChosen, Action onReroll = null, int rerollsLeft = 0)`, `RerollVisible`, `Reroll()`(R 키·버튼이 부름, 입력 지연 적용)

- [x] **Step 1: 실패하는 검사**

```csharp
// ArmoryScreenTests
[UnityTest] public IEnumerator Clicking_an_affordable_row_unlocks_and_reports()   // 시료 200, Click(방탄복) → Level 1, 시료 140, onUnlocked(ArmoredVest) 1번, RowText 갱신
[UnityTest] public IEnumerator Clicking_without_enough_samples_does_nothing()
[UnityTest] public IEnumerator Maxed_row_shows_done()                              // "완료"
// ShipTests
[UnityTest] public IEnumerator Unlocking_saves_right_away()                       // 임시 Store, 해금 → 파일의 Level 1
// RunDirectorTests
[UnityTest] public IEnumerator Loadout_raises_health_and_dash()                    // 방탄복 2, 추진기 1 → Health.Max 140 가득, Dash.Max 3
[UnityTest] public IEnumerator Carried_weapons_start_in_hand_and_get_no_cache()    // 산탄총 휴대 → Slots 2(소총이 손에), 산탄총 상자 없음
[UnityTest] public IEnumerator Advance_supply_offers_cards_before_the_first_zone() // Begin 직후 supplies.IsOpen, 고르면 Stats에 1개, 입구 닫힘·출구 닫힘 그대로
[UnityTest] public IEnumerator Reroll_draws_new_cards_once()                       // 재보급 1: 정리 → R → 다른 카드 3장, RerollVisible false, 다시 R 무시
// SupplyScreenTests
[UnityTest] public IEnumerator Reroll_is_used_once_and_respects_the_input_delay()  // 뜨자마자 R 무시, 0.5초 뒤 R → onReroll 1번
[UnityTest] public IEnumerator No_reroll_option_without_rerolls()
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** `RunDirector.Begin`에서 `player.ApplyLoadout(progress.Loadout)`, 휴대 무기는 `Weapon.Give` 뒤 `Equip(0)`(소총을 손에), 그 뒤 첫 구역을 만든다(상자 판단이 무기를 본 뒤). 다시 뽑기는 덱에서 새로 3장. 장비 단말기는 `ArmoryScreen`을 열고, 해금마다 `Store.Save`. 화면 모양: 가운데 패널, 줄마다 이름·효과·단계·다음 비용, 살 수 있는 줄은 밝게, 위에 "시료 N".
- [x] **Step 4: 재생 확인(`checks/ship.cs`에 해금 → 강하 → 시작 장비 확인을 더함), 캡처(장비 화면), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "장비 해금과 시작 장비" 후 push.**
- [x] **Step 6: Jay의 첫 플레이.** "죽으면 돌아와 해금하고 다시 나가기"가 재미있는지, 시료가 너무 빠르거나 느린지 묻는다. 수치 의견은 자산 값을 바로 고쳐 반영하고(재생 중이면 멈추지 않고) 결정은 기록에 남긴다.

---

### Task 5: 기록 조각과 이야기

**이 Task가 끝나면:** 판마다 무기 상자가 없는 두 구역에 기록 조각(바닥의 자료판과 하늘색 빛기둥)이 놓이고, 레이더에 하늘색 점으로 보인다. 밟으면 "기록 발견: 제목"이 뜬다. 판이 끝나면 저장되고, 수송선의 기록 단말기에서 12칸 목록과 글을 읽는다. 엔딩 글도 이 Task에서 함께 쓴다. **Jay에게 이야기를 읽어 달라고 부탁한다.**

**Files:**
- Create: `Core/RecordPicker.cs`, `Runtime/Combat/RecordPickup.cs`, `Runtime/Ui/RecordsScreen.cs`, `Prefabs/RecordPickup.prefab`, `Tests/EditMode/RecordPickerTests.cs`, `Tests/EditMode/StoryTests.cs`, `Tests/PlayMode/RecordsScreenTests.cs`
- Modify: `Core/Story.cs`, `Core/RunPlan.cs`, `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `Runtime/Ship/ShipDirector.cs`, `AgentScripts/ArenaBuilder.cs`, `AgentScripts/RunBuilder.cs`, `Tests/EditMode/RunPlanTests.cs`, `Tests/PlayMode/RunDirectorTests.cs`, `Tests/PlayMode/HudRadarTests.cs`

**Interfaces:**
- Consumes: Task 1 `Progress.FoundRecords`, `RunResult.Records`; Task 2 `RunDirector.Finish`
- Produces:
  - `RecordEntry { int Id; string Title; string Author; string Body }`, `Story.Records`(12개, Id 1~12), `Story.EndingPages`(4~6장), `Story.RecordCount = 12`
  - `RecordPicker.Pick(IReadOnlyCollection<int> found, int total, int count) -> IReadOnlyList<int>`(못 찾은 것 중 작은 번호부터 오름차순)
  - `RunPlan.RecordDepths(int count) -> IReadOnlyList<int>`(1~구역 수 중 무기 상자 깊이를 뺀 서로 다른 깊이, 오름차순, 시드로 정해짐)
  - `RecordPickup`: `Init(int recordId, Player player)`, `event Action<int> Taken`(한 번)
  - `Hud.SetRecordMarkers(IReadOnlyList<Transform>)`(하늘색), `Hud.RecordMarkerCount`
  - `RecordsScreen`: `Show(IReadOnlyCollection<int> found, Action onClosed)`, `RowText(int)`("01 제목" 또는 "01 ???"), `Select(int)`, `BodyText`, `IsOpen`

- [x] **Step 1: 실패하는 검사**

```csharp
[Test] public void Picks_the_lowest_unfound_records_first()      // found {1,3}, 12, 2 → [2,4]
[Test] public void Picks_nothing_when_all_are_found()
[Test] public void Record_depths_avoid_weapon_depths()            // 시드 100개, 구역 9개: 서로 다름, 1~9, ShotgunDepth·LauncherDepth 아님, 오름차순, 같은 시드 같은 결과
[Test] public void Story_has_twelve_records_with_short_bodies()   // Id 1~12 한 번씩, 제목·글쓴이 비지 않음, 본문 400자 이하, EndingPages 4~6장
[UnityTest] public IEnumerator Records_are_placed_picked_and_saved_when_the_run_ends()  // 3구역 판(무기 깊이 밖)에 기록 → 밟기 → NoticeText "기록 발견: …" → 전사 → Progress.FoundRecords에 있음
[UnityTest] public IEnumerator No_records_once_all_are_found()
[UnityTest] public IEnumerator Radar_shows_records_in_sky_blue()
[UnityTest] public IEnumerator Records_screen_hides_unfound_titles()     // found {1} → RowText(0) "01 …제목", RowText(1) "02 ???", Select(1) → BodyText 비어 있음
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 이야기 쓰기(`Core/Story.cs`).** 한 조각은 3~8문장, 글쓴이를 밝힌다. 줄거리(번호 순서대로 읽으면 드러나는 흐름):

| 번호 | 글쓴이 | 내용 |
|---|---|---|
| 1 | 채굴 감독 | 새 광맥 발견. 광석이 손에 따뜻하다 |
| 2 | 지질 기술자 | 광석이 맥박처럼 미세하게 떨린다. 장비 오류로 적어 둔다 |
| 3 | 의무관 | 광부들 손에 청록 반점. 해롭지 않다고 판단 |
| 4 | 채굴 감독 | 생산량을 맞추려고 더 깊이 파기로 한다 |
| 5 | 광부 | 깊은 갱도에서 첫 실종. 벽이 숨 쉬는 소리 |
| 6 | 통신 기사 | 통로가 밤사이 바뀐다. 마지막 구조 요청을 보낸다 |
| 7 | 의무관 | 실종자를 찾았다. 둥지에 감싸인 채 살아 있다 |
| 8 | 앞선 해병 | 첫 분대의 기록. 적이 몰려와 길이 막혔다 |
| 9 | 지질 기술자 | 광맥 지도를 겹쳐 보니 거대한 몸의 핏줄 모양이다 |
| 10 | 앞선 해병 | 시료를 모아 오라는 명령에 의문을 적는다 |
| 11 | 채굴 감독 | 마지막 기록: "우리가 판 것은 광석이 아니었다" |
| 12 | 의무관 | 시료를 다룬 손에 같은 반점. 뒤에 올 대원에게 경고 |

  엔딩 글(4~6장): 둥지 중심의 보스는 땅속에 잠든 거대한 생물의 몸을 지키던 것이었다. 주민들이 판 "광석"이 그 몸이었고, 대원이 모아 온 시료도 같은 것이었다. 마지막 장은 대원이 무엇을 하기로 하는지(예: 갱도를 막고 시료를 더 보내지 않는다)로 닫는다. 다른 작품의 이름·회사·부대를 쓰지 않는다.
- [x] **Step 4: 구현.** 기록 프리팹: 바닥에 눕힌 얇은 판(0.6×0.05×0.4, 짙은 회색) + 하늘색 빛기둥(0.3×4×0.3, 빛을 받지 않는 재질) + 감지 상자 1.6×2×1.6. 자리는 그 깊이 구역의 `WeaponSpots` 중 `Plan.WeaponSpotPick`이 고른 곳. 얕은 깊이에 번호가 앞선 기록. 이번 판에 찾은 기록은 `RunResult.Records`로 저장된다(판 도중 저장 없음). 기록 단말기는 `RecordsScreen`.
- [x] **Step 5: 검사 통과, 재생 확인(기록 하나를 주워 전사 → 수송선 기록 화면), 캡처 2장(구역의 기록, 기록 화면), 콘솔 오류 0. 새 한글 글자가 들어간 글꼴 파일은 함께 커밋.**
- [x] **Step 6: 커밋 "기록 조각과 이야기" 후 push.** Jay에게 기록 12개와 엔딩 글을 읽고 고칠 곳을 말해 달라고 부탁한다(글은 계획 문서가 아니라 대화에 표로 보인다). 고친 글은 같은 Task에서 다시 커밋한다.

---

### Task 6: 보스의 판단과 몸

**이 Task가 끝나면:** 보스(회색의 큰 몸)가 혼자서 세 단계로 싸운다: 점액 연발과 내려찍기 → 불러내기 요청 → 빨라지고 돌진. 아직 판에는 나오지 않고 확인 스크립트(`checks/boss.cs`)의 빈 방에서 본다.

**Files:**
- Create: `Core/BossBrain.cs`, `Runtime/Tuning/BossTuning.cs`, `Runtime/Enemies/EnemyBoss.cs`, `Prefabs/Boss.prefab`, `Tuning/Boss.asset`, `Tests/EditMode/BossBrainTests.cs`, `Tests/PlayMode/EnemyBossTests.cs`, `AgentScripts/checks/boss.cs`
- Modify: `Runtime/Zones/ZoneEncounter.cs`, `AgentScripts/ArenaBuilder.cs`, `Tests/PlayMode/ZoneEncounterTests.cs`

**Interfaces:**
- Produces:
  - `enum BossAction { Approach, PhaseShift, VolleyWindUp, Volley, SlamWindUp, Slam, ChargeWindUp, Charge, Recover, Summon }`
  - `struct BossTimings { SlamRange, SlamWindUp, VolleyRange, VolleyWindUp, ChargeRange, ChargeWindUp, ChargeDuration, ChargeCooldown, Recover, PhaseShift; float[] VolleyInterval; float[] SummonInterval }`(배열은 단계 1~3 순서, 불러내기 1단계는 0 = 안 함)
  - `BossBrain(BossTimings)`, `int Phase`(1~3), `BossAction Tick(float dt, float distance, bool canSee, float healthFraction)`
  - `BossTuning : EnemyTuning`(시작 수치 표의 값, `AcidGlob glob`, `int summonCount`, `int summonMaxAlive`, `float phase3SpeedMultiplier`, `BossTimings Timings`)
  - `EnemyBoss : Enemy`: `int Phase`, `BossAction Action`, `event Action<int> SummonRequested`(마리 수)
  - `ZoneEncounter.Adopt(Enemy enemy)`(바깥에서 만든 적을 살아 있는 목록에 넣고 죽음·탄약·`EnemyKilled`를 똑같이 처리), `ZoneEncounter.SpawnSwarmer(Transform point) -> Enemy`(지금 깊이의 떼 생물 속도로)

- [x] **Step 1: 실패하는 검사**

```csharp
// BossBrainTests
[Test] public void Phase_follows_health()                        // 1.0 → 1, 0.66 → 2, 0.33 → 3 (경계는 아래 단계)
[Test] public void Phase_change_pauses_with_a_tell()             // 1단계 다가오던 중 0.6 → PhaseShift를 1.5초 동안, 그동안 공격 없음
[Test] public void Slams_when_close_and_seen()                   // 거리 3, 보임 → SlamWindUp 0.8초 → Slam 한 번 → Recover
[Test] public void Volleys_on_the_phase_interval()               // 거리 15, 보임, 1단계: 3초마다 VolleyWindUp → Volley; 3단계: 2초마다
[Test] public void No_attack_without_sight()                     // 거리 3·15, 안 보임 → Approach (불러내기는 예외)
[Test] public void Summons_only_from_phase_two()                 // 1단계 20초 동안 Summon 0번, 2단계 6초마다 1번
[Test] public void Charges_only_in_phase_three()                 // 거리 10, 보임: 1·2단계 돌진 없음, 3단계 ChargeWindUp → Charge(0.8초) → Recover, 간격 5초
// EnemyBossTests
[UnityTest] public IEnumerator Volley_fires_three_globs_in_a_fan()   // 3발, 가운데 발과 양쪽의 각도 차 14°±1
[UnityTest] public IEnumerator Slam_does_not_hit_through_a_wall()    // 큰 생물의 규칙: 벽 너머·높이 차 1.5m 넘으면 피해 없음
[UnityTest] public IEnumerator Phase_three_moves_faster()            // 체력 30% → MoveSpeed == moveSpeed × 1.5
[UnityTest] public IEnumerator Summon_request_reports_the_count()    // 2단계 → SummonRequested(3)
// ZoneEncounterTests
[UnityTest] public IEnumerator Adopted_enemy_keeps_the_zone_open_until_it_dies()   // 웨이브 0개로 시작 + Adopt → IsCleared false, 그 적이 죽으면 true, EnemyKilled 1번
[UnityTest] public IEnumerator SpawnSwarmer_is_tracked_like_a_wave_enemy()
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 판단의 우선순위(공격 사이 판단 시점마다): 단계가 올랐으면 PhaseShift → 불러내기 시간이 됐으면 Summon(한 틱) → 보이고 내려찍기 거리면 내려찍기 → 3단계이고 보이고 돌진 거리이며 간격이 지났으면 돌진 → 보이고 연발 거리이며 간격이 지났으면 연발 → Approach. 예고를 시작하면 끝까지 간다. 몸(회색 단계): 지름 2.4m·키 4m 캡슐 + 등의 혹 셋, 예고 때 몸을 낮추고(내려찍기·돌진·연발) 단계가 바뀔 때 좌우로 떤다. 길 찾기 반지름은 다른 적과 같이 0.4(2단계 결정). 연발은 점액 생물의 `AcidGlob`를 쓴다.
- [x] **Step 4: 재생 확인(`checks/boss.cs`: 빈 방에 보스와 무적 플레이어, 체력을 단계별로 깎으며 동작 기록), 캡처(예고 중인 보스), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "보스의 판단과 몸" 후 push.**

---

### Task 7: 둥지 중심과 보스전

**이 Task가 끝나면:** 아홉 번째 구역을 정리하면 보급품 카드를 고르고, 통로 끝에 붙은 둥지 중심(둥근 큰 방)으로 들어간다. 입구가 잠기고 화면 위에 "둥지 여왕"과 체력 막대가 뜬다. 2단계부터 벽의 둥지 구멍 넷에서 떼 생물이 나온다. 보스를 쓰러뜨리면 남은 떼 생물도 쓰러지고 판이 승리로 끝난다(엔딩은 Task 8, 그 전까지는 지금의 결과 화면).

**Files:**
- Create: `Runtime/Zones/BossFight.cs`, `Zones/NestCore.prefab`(+ 길 찾기 지도), `Tests/PlayMode/BossFightTests.cs`
- Modify: `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `AgentScripts/ZoneBuilder.cs`(`BuildNestCore`, `BuildZone`에 저장 전 손질 인자), `AgentScripts/RunBuilder.cs`, `Tests/PlayMode/RunDirectorTests.cs`, `Tests/PlayMode/HudTests.cs`

**Interfaces:**
- Consumes: Task 6 `EnemyBoss`, `BossTuning`, `ZoneEncounter.Adopt`, `ZoneEncounter.SpawnSwarmer`
- Produces:
  - `BossFight`(둥지 중심 프리팹에 붙음): 직렬화 `EnemyBoss bossPrefab`, `BossTuning tuning`, `Transform bossSpawn`, `Transform[] nestHoles`; `Begin(ZoneEncounter encounter, Damageable target, PlayerWeapon weapon, PlayerStats stats)`, `EnemyBoss Boss`, `bool IsDefeated`, `event Action Defeated`, `int SummonedAlive`
  - `RunDirector`: 직렬화 `ZoneLayout nestCore`, `bool InBossFight`, 깊이 10 = 둥지 중심
  - `Hud.ShowBoss(string name, Health health)`, `BossVisible`, `BossName`, `BossFill`(0~1)

- [x] **Step 1: 실패하는 검사.** Task 2의 `Clearing_the_last_zone_records_a_won_run`은 이제 승리가 아니므로 `Clearing_the_last_zone_is_not_yet_a_win`(Result 없음, 카드가 뜸)으로 바꾼다.

```csharp
// RunDirectorTests (검사용 둥지 중심: MakeZone + BossFight, 체력 50의 약한 보스)
[UnityTest] public IEnumerator After_the_last_zone_a_card_then_the_nest_core()     // 3구역 정리 → 카드 → 고르면 출구 열림, NextZone == 둥지 중심
[UnityTest] public IEnumerator Entering_the_nest_core_starts_the_boss_fight()      // 들어가면 입구 닫힘, InBossFight, Hud.BossVisible, BossName "둥지 여왕"
[UnityTest] public IEnumerator Killing_the_boss_wins_the_run()                     // 보스 처치 → Result.Won, Depth 10, 시료에 보스 50 포함
[UnityTest] public IEnumerator Boss_and_player_dying_together_finish_once()        // 같은 프레임 → RunFinished 1번
// BossFightTests
[UnityTest] public IEnumerator Summons_come_from_the_nest_holes_up_to_the_cap()    // 요청 3마리씩 4번 → SummonedAlive 8, 모두 구멍 위치에서
[UnityTest] public IEnumerator Boss_death_takes_the_summoned_with_it()             // 보스 처치 → 불러낸 것 모두 죽음, 구역 정리
// HudTests
[UnityTest] public IEnumerator Boss_bar_follows_health()                           // 체력 절반 → BossFill 0.5, 구역 표시·웨이브 판 숨김
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 둥지 중심(`ZoneBuilder.BuildNestCore`): 공통 틀 34×34m, 네 모서리를 10m 비스듬한 덩어리로 막아 둥글게(Zone12와 같은 방식), 동·서·북 벽과 남쪽 모서리 근처에 둥지 구멍 4개(벽에 붙은 어두운 반원 덩어리 + 출현 지점), 보스 자리 (0, 0, 20), 무기 자리 없음, 출구 문은 닫힌 채. 보스전은 `encounter.BeginWaves(target, weapon, stats, 빈 웨이브, 9)` 뒤 보스를 만들어 `Adopt`한다. `RunDirector`: 마지막 구역을 정리하면 카드를 고르게 하고 `AttachNextZone`이 깊이 10에 `nestCore`를 붙인다. 들어가면 `BossFight.Begin`, `hud.SetEncounter(nestCore.Encounter)` 뒤 `hud.ShowBoss("둥지 여왕", boss 체력)`. 둥지 중심 정리(보스와 불러낸 것 모두 죽음) → `CompleteRun`(승리). 판 기록의 구역별 시간에 둥지 중심 시간이 열 번째로 들어간다.
- [x] **Step 4: 재생 확인(`checks/run.cs`를 둥지 중심까지 늘림: 보스 체력을 단계마다 깎아 단계와 불러내기를 기록하고 처치), 캡처(보스전), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "둥지 중심과 보스전" 후 push.**

---

### Task 8: 엔딩

**이 Task가 끝나면:** 보스를 쓰러뜨리면 2초 정적 뒤 화면이 어두워지고, 엔딩 글이 한 장씩(클릭이나 스페이스로 넘김) 나온 뒤 제작진 목록과 이번 판의 기록(걸린 시간, 구역별 시간)이 보인다. 클릭하면 수송선으로 돌아가 "둥지 중심을 무너뜨렸다"는 깨어남 글을 본다. 엔딩을 본 뒤에도 계속 플레이할 수 있다.

**Files:**
- Create: `Runtime/Ui/EndingScreen.cs`, `Core/TimeText.cs`, `Tests/PlayMode/EndingScreenTests.cs`, `Tests/EditMode/TimeTextTests.cs`
- Modify: `Core/Story.cs`(제작진 목록), `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `AgentScripts/RunBuilder.cs`, `Tests/PlayMode/RunDirectorTests.cs`, `Tests/PlayMode/HudTests.cs`

**Interfaces:**
- Consumes: Task 5 `Story.EndingPages`; Task 7 승리 흐름
- Produces:
  - `TimeText.Clock(float seconds) -> string`("12:05"), `TimeText.RunRecord(float total, IReadOnlyList<float> zoneSeconds) -> string`(구역 1~9와 "둥지 중심")
  - `Story.Credits`(만든 사람 Jay, 개발 도움 Claude, 글꼴 Noto Sans KR — SIL Open Font License 1.1, 엔진 Unity)
  - `EndingScreen`: `Show(IReadOnlyList<string> pages, Action onFinished)`, `PageIndex`, `PageCount`, `PageText`, `Advance()`(장마다 0.6초 입력 지연), `IsOpen`

**지워도 되는 것(같은 Task에서 지운다):** 결과 화면(`Hud.ShowRunComplete`, `RunCompleteVisible`, `RunCompleteText`, `RunCompleteZonesText`, 결과 패널), `RunDirector.StartNewRun`과 결과 화면 클릭(`_click`), 그 검사(`Click_after_the_results_starts_a_new_run`, Hud의 결과 화면 검사). 같은 일을 엔딩의 마지막 장이 한다. 남은 이름은 `grep -rn "RunComplete\|StartNewRun" Colony/Assets Colony/AgentScripts`로 0인지 본다.

- [x] **Step 1: 실패하는 검사**

```csharp
[Test] public void Clock_formats_minutes_and_seconds()                       // 0 → "0:00", 65.9 → "1:05", 725 → "12:05"
[Test] public void Run_record_lists_zones_and_the_nest_core()
[UnityTest] public IEnumerator Pages_advance_after_the_delay_and_finish_once()   // 장 수 + 2(제작진, 기록), 0.6초 전 클릭 무시, 마지막 장 다음 onFinished 1번
[UnityTest] public IEnumerator Winning_shows_the_ending_then_goes_to_the_ship()  // 보스 처치 → 2초 뒤 EndingScreen.IsOpen, 끝까지 넘기면 RestartAction 1번, Progress.EndingSeen
[UnityTest] public IEnumerator No_damage_after_winning()                         // 승리 뒤 피해 무시(2단계의 규칙 유지)
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 화면: 검은 바탕(1초 동안 어두워짐), 가운데 글 한 장, 아래 "클릭하면 넘어갑니다". 마지막 두 장은 제작진 목록과 `TimeText.RunRecord`. `RunDirector.CompleteRun`은 `Finish(true)` 뒤 2초 기다렸다가 `EndingScreen.Show(Story.EndingPages + 제작진 + 기록, loop.Restart)`.
- [x] **Step 4: 재생 확인(`checks/run.cs` 끝까지 → 엔딩 장 넘기기 → 수송선 깨어남 글), 캡처(엔딩 첫 장, 기록 장), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "엔딩" 후 push.**

---

### Task 9: 한 바퀴 확인, 길이와 난이도, Jay의 플레이

**이 Task가 끝나면:** 켜기 → 수송선 → 강하 → 9구역 → 보스 → 엔딩 → 수송선이 자동 확인으로 끊김 없이 돈다. 보스전도 초당 60장이다. Jay가 끝까지 한 판 하고, 그 기록으로 한 판 길이(15~20분)와 난이도를 맞춘다(2단계에서 미룬 일).

**Files:**
- Create: `AgentScripts/checks/loop.cs`
- Modify: `AgentScripts/checks/run-bot.cs`(보스까지, 수송선 출발), `Game/Bench/PerfBench.cs`·`AgentScripts/bench.sh`(보스전 측정: 보스 + 불러낸 떼 생물 8), 수치 자산(`Encounter.asset`, `Boss.asset`, 시료·해금 비용)

- [x] **Step 1: `checks/loop.cs`**: 임시 저장 위치로 시작 → 수송선에서 강하 → 무적으로 9구역과 보스 → 엔딩 넘기기 → 수송선 깨어남 글. 확인: 저장 파일의 Sorties 1, EndingSeen, 시료 > 0, 콘솔 오류 0. 끝에 `SaveStore.Default = null`.
- [x] **Step 2: 측정.** `bench.sh`(구역 적 20마리) 59 이상, `bench.sh boss` 59 이상.
- [x] **Step 3: 자동 조작 두 가지(정확한 봇, 사람처럼 조준하는 봇)로 보스 포함 한 판의 시간과 보스전 시간을 잰다.** 기록만 하고, 길이 판단은 Jay의 플레이로 한다(2단계 결정).
- [x] **Step 4: Jay의 플레이.** 수송선부터 엔딩까지 한 판을 부탁한다. 구역별 시간(엔딩의 기록 장)과 의견을 받아 수치를 고친다: 길이는 웨이브 수·적 수·출현 간격, 보스는 체력·간격, 진행은 시료·해금 비용. 바꾼 값과 이유를 기록에 남긴다.
- [x] **Step 5: 커밋 "한 바퀴 확인과 길이 맞추기" 후 push.**

---

### Task 10: 3단계 마무리 확인

| 기준 | 확인 방법 |
|---|---|
| 켜서 수송선에서 출발해 보스를 쓰러뜨리고 엔딩을 봄 | `checks/loop.cs` + Jay의 플레이 |
| 껐다 켜도 기록·시료·해금이 남음 | `SaveStoreTests` + 재생을 두 번(첫 재생에서 해금, 둘째 재생 시작 때 그대로인지) |
| 죽으면 수송선, 새 판은 첫 구역부터 | `checks/ship.cs` |
| 한 판(9구역 + 보스) 15~20분 | Jay의 엔딩 기록 장 |
| 보스전 초당 60장 | `bench.sh boss` 59 이상 |
| 자동 검사 전부 통과, 콘솔 오류 0 | `run-tests.sh all`, `console status` |
| 코드 검토 결함 정리 | 내장 `code-review` high + 새 문맥 검토자 1명, 고친 것은 검사 먼저 |

- [x] **Step 1~7: 위 표를 차례로 확인한다.** 못 미치면 원인을 찾아 고친 뒤 다시.
- [x] **Step 8: 계획 끝에 "3단계를 마치며"(정한 것, 미룬 작은 문제)를 적고 커밋 "3단계 완료" 후 push. main에 합칠지와 4단계를 시작할지 Jay에게 묻는다.**

## 3단계를 마치며 (2026-12-14)

Jay가 중간 플레이 확인을 미루고 "끝까지 만들어 달라"고 해서(2026-12-14), Jay의 플레이와 이야기 읽기는 아래 "Jay가 점검할 것"으로 한꺼번에 넘긴다.

### 완료 기준 확인

| 기준 | 결과 |
|---|---|
| 켜서 수송선에서 출발해 보스를 쓰러뜨리고 엔딩을 봄 | 자동 확인(checks/loop.cs): 출동 안내 → 강하 → 9구역 → 둥지 중심 보스 → 엔딩 7장(글 5, 제작진, 판 기록) → 수송선 "대원 2호 투입 준비 / 둥지 중심을 무너뜨렸다", 콘솔 오류 0. Jay의 플레이는 아직 |
| 껐다 켜도 기록·시료·해금이 남음 | 저장 검사 8개 통과. 재생을 두 번 나눠 첫 재생에서 해금(방탄복 1, 시료 240, 기록 1·2)한 것이 둘째 재생에서 그대로 읽힘 |
| 죽으면 수송선, 새 판은 첫 구역부터 | checks/ship.cs: 전사 2초 뒤 수송선, "구역 1에서 전사 / 얻은 시료 / 찾은 기록", 다음 강하는 구역 1부터 |
| 한 판(9구역 + 보스) 15~20분 | **미충족, Jay의 플레이로 맞춘다.** 자동 조작 봇은 보스까지 가지 못했다(정확한 봇 구역 5에서 2.2분, 사람처럼 조준하는 봇 구역 4에서 1.6분, 해금을 모두 한 봇 구역 9에서 탄약이 떨어져 4.9분) |
| 보스전 초당 60장 | Mac 실행 파일, 1920×1080, vSync 켬: 보스 + 불러낸 떼 8마리 60.0장/초, 구역 적 20마리 60.0장/초 |
| 자동 검사 전부 통과, 콘솔 오류 0 | 292개 통과, 오류 0 |
| 코드 검토 결함 정리 | 두 갈래 검토(내장 code-review high + 처음 보는 검토자 1명). 고칠 것 7개를 고쳤고(아래), 미룬 작은 문제는 맨 아래에 있다 |

검토에서 나와 고친 것:

- 저장 파일을 잠깐 열 수 없으면(잠김, 권한) 깨진 파일로 치우고 다음 저장이 빈 진행으로 덮어썼다 → 그 파일을 그대로 두고 이번에는 저장하지 않는다. 깨진 파일의 이름을 바꿀 수 없어 수송선이 시작되지 않던 것도 같다
- 보스가 쓰러진 뒤 승리 처리까지 한 프레임 사이에 날아오던 점액에 맞으면 패배로 기록됐다 → 쓰러뜨린 그 순간부터 피해를 받지 않는다
- 화면 주사율 맞춤이 판 장면에서만 켜져, 수송선에서는 한계 없이 그렸다(팬 없는 노트북의 발열) → 첫 장면 전에 켠다
- 기록을 하나도 못 찾았을 때 기록 화면이 비어 있었다 → 찾는 법("구역 바닥의 하늘색 빛기둥")을 보인다
- 확인 스크립트가 저장 위치를 임시 파일로 못 바꿔도 그냥 진행했다 → 멈춘다
- 성능 측정 실행 파일이 게임과 같은 저장 위치를 써서 Jay의 진행을 읽고(측정이 틀어짐), 고치기 전 측정 중 전사로 Jay의 저장 파일에 출동 2를 썼다 → 측정은 빈 임시 저장으로 시작한다. 쓰인 파일은 지우지 않고 `progress.bench-artifact-20261214.json`으로 이름을 바꿔 두어 Jay는 처음 상태로 시작한다
- 틀린 주석 3곳

### 실행하며 도우미가 정한 것

각 줄은 "어디서 — 무엇을 정했는가 — 왜 — 틀렸다면 무슨 손해인가"다.

- Task 1 — 기록 개수 12를 진행(Progress) 한 곳에 두고 이야기(Story)가 그것을 가리킨다 — 저장 값 검사에 필요하고 같은 수를 두 곳에 두지 않으려고 — 틀렸다면 상수 위치만 다르다.
- Task 1 — 빈 저장 파일과 해금 목록 순서를 지키는 검사 2개를 더했다 — 빈 파일은 쓰다 꺼진 흔한 모양이고 저장 파일이 목록 순서에 기댄다 — 틀렸다면 검사가 둘 더 있을 뿐.
- Task 2 — 확인 스크립트마다 저장을 끄는 대신, 확인 도구(playcheck.sh)가 실행 전에 저장 위치를 임시 파일로 바꾼다 — 앞으로 쓸 확인 스크립트까지 한 곳에서 보호되고, 판의 끝 저장도 실제로 확인할 수 있다 — 틀렸다면 그 도구를 거치지 않은 확인이 Jay의 파일을 쓸 수 있다.
- Task 2 — 저장이 실패해도 오류만 남기고 판의 흐름은 이어 간다 — 디스크 문제로 전사 뒤 수송선에 못 가는 일이 없게 — 틀렸다면 그 판의 결과만 잃는다.
- Task 3 — 화면을 Esc로 닫은 프레임에는 Esc를 "마우스 풀기"로 읽지 않는다 — 안 그러면 닫자마자 시점이 돌지 않는다 — 틀렸다면 한 번 클릭해야 시점이 돈다.
- Task 3 — 식민지 이름을 "베른 광구"로 지었다 — 안내 글에 이름이 있어야 자연스럽다 — 틀렸다면 글 몇 곳을 고친다.
- Task 3 — 새 화면들의 캔버스 만들기를 화면 부품(UiParts)으로 묶고, 동작 중인 보급품 화면은 그대로 두었다 — 틀렸다면 캔버스 코드가 한 벌 더 있다.
- Task 3 — 안내 화면은 스페이스로도 닫힌다 — 글을 넘기는 흔한 키 — 틀렸다면 키 하나.
- Task 3 — 단말기는 막는 몸통과 따로 눈높이까지 닿는 감지 상자를 둔다 — 서서 바라봐도 안내가 뜨게 — 틀렸다면 상자 크기만 고친다.
- Task 4 — 다시 뽑기는 지금 카드가 아닌 것부터 뽑는다(덱에 "빼고 뽑기"를 더함) — 계획의 "다른 카드 3장"을 지키려면 필요하다 — 틀렸다면 함수 하나가 더 있을 뿐.
- Task 4 — 다시 뽑기는 한 번 알리면 숨고, 판이 남은 횟수를 세어 새 카드로 다시 띄운다 — 연타해도 한 번만 쓰인다.
- Task 4 — Jay의 플레이 확인(작업 4, 9)과 이야기 읽기(작업 5)를 Jay의 지시로 3단계 끝으로 미뤘다 — 틀렸다면 방향이 어긋난 것을 끝에 가서야 안다.
- Task 5 — 레이더 검사는 기록 점의 색 대신 무기 상자 점과 따로 세는지와 위치로 본다 — 색은 캡처와 코드로 확인 — 틀렸다면 색이 바뀌어도 검사가 모른다.
- Task 5 — 확인 스크립트는 체력을 바꾸지 않고 무적으로 다닌다 — 체력 객체를 바꾸면 게임 흐름의 전사 연결이 끊긴다(1단계의 미룬 문제 "사망을 두 경로로 구독") — 틀렸다면 다른 확인 스크립트도 같은 함정에 빠질 수 있다.
- Task 6 — 새 단계가 시작되면 바로 한 번 불러낸다 — 단계가 바뀐 것이 바로 느껴지게 — 틀렸다면 한 줄 고친다.
- Task 6 — 보스도 머리 위 체력 막대를 단다(다른 적과 같은 조립) — 화면 위 보스 막대와 겹치지만 해롭지 않다.
- Task 6 — 보스의 시야·높이 규칙은 큰 생물의 것을 옮겨 적었다(동작 중인 적 코드를 건드리지 않음) — 틀렸다면 같은 규칙이 두 곳에 있다.
- Task 7 — 판의 결과에 "둥지 중심에서 끝났는지"를 더했다 — 수송선이 "둥지 중심에서 전사"라고 쓰려면 필요하다.
- Task 7 — 보스전에서는 구역 표시 자리를 보스 막대로 가린다.
- Task 7 — 둥지 중심에 점액 연발을 피할 기둥 넷을 더했다(설계에 없음) — 보스는 보이지 않으면 공격하지 않으므로 숨을 곳이 된다 — 틀렸다면 기둥을 빼면 된다.
- Task 8 — 엔딩 첫 장은 어두워지는 1초 동안 넘기지 않는다 — 보스를 쏘던 클릭이 첫 장을 건너뛰지 않게.
- Task 8 — 제작진 목록: 만든 사람 Jay, 개발 도움 Claude, 글꼴 Noto Sans KR(SIL OFL 1.1), 엔진 Unity. 4단계에서 외부 모델·소리를 쓰면 작품·작가·사용 조건을 더한다.
- Task 8 — 9구역 뒤의 결과 화면과 "클릭하면 새 판"은 엔딩이 대신해 지웠다.
- Final — 검사 하나(수송선의 E로 화면 닫기)가 입력 패키지 안쪽 예외로 한 번 실패했다가 다시 돌리니 통과했다 — 검사 도구의 간헐 문제로 보고 원인은 확인하지 못했다 — 틀렸다면 가끔 검사가 한 번 실패한다.

### 미룬 작은 문제 (4단계 이후에 다시 본다)

- 엔딩 화면이 장면에 연결되지 않으면 보스를 쓰러뜨린 뒤 수송선으로 돌아가지 못한다(지금 장면에는 연결됨)
- 구역을 처음부터 다시 조립할 때 둥지 중심은 따로 조립해야 한다(ZoneBuilder.BuildAllZones에 빠짐)
- 아직 최대가 아닌 강화가 3장 이하일 때 다시 뽑기를 쓰면 같은 카드가 나온다(실제로는 거의 없음)
- 보스가 쓰러질 때 함께 쓰러지는 불러낸 떼 생물도 처치로 쳐서 시료와 탄약 상자가 나온다
- 가장 빠른 완주 기록과 엔딩을 봤는지는 저장만 하고 게임 안에서 보여 주지 않는다
- 기록 조각 곁에 설계의 "쓰러진 대원"이 없다(4단계 겉모습 작업에서)
- 판 끝·해금 저장이 실패하면 수송선이 옛 값을 보인다(오류만 남음)
- 화면 4개(안내, 장비, 기록, 엔딩)에 "열기 → 입력 지연 → 한 번만 닫기" 코드가 비슷하게 있고, 판 진행(RunDirector)이 약 400줄로 커졌다(4단계 전에 나눌지 본다)

### Jay가 점검할 것

1. 에디터의 ▶로 수송선부터 한 판: 출동 안내 → 걸어 다니기 → 강하 → 전사 → "대원 N호 투입 준비"
2. 해금 루프: 시료가 모이는 빠르기와 해금 비용이 맞는지(한두 판에 뭔가 살 수 있는지)
3. 기록 조각 12개와 엔딩 글 5장 읽기(기록 단말기, 또는 이 계획의 Task 5 줄거리 표와 `Colony/Assets/Game/Core/Story.cs`)
4. 보스전: 세 단계가 읽히는지, 예고를 보고 피할 수 있는지, 체력 6000이 너무 길거나 짧은지
5. 끝까지 한 판: 엔딩의 기록 장에 나오는 구역별 시간으로 15~20분 맞추기(2단계부터 미룬 일)
6. 후반 탄약: 자동 조작 봇은 7~9구역에서 탄약이 떨어졌다

### 다음으로 넘긴 일

- 난이도와 한 판 길이(15~20분): Jay의 끝까지 한 판으로 맞춘다
- 적과 보스의 생김새, 수송선·둥지 중심의 겉모습, 소리: 4단계
