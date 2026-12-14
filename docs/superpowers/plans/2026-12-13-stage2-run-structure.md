# 2단계: 판의 구조 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 구역 9개가 잠기는 문으로 이어지고, 구역마다 섞인 적 3종을 정리하면 보급품 카드 3장 중 하나를 골라 다음 구역으로 가는 한 판을 만든다. 산탄총·유탄 발사기는 쓰러진 대원 자리에서 줍는다.

**Architecture:** 판의 규칙(구역 순서 뽑기, 구역마다 나올 적, 강화 카드 뽑기와 효과, 적의 판단)은 엔진을 모르는 `Colony.Core`에 두고 EditMode 검사로 고정한다. 구역은 저마다 길 찾기 지도를 품은 프리팹이고, `RunDirector`가 앞 구역의 출구에 다음 구역의 입구를 맞춰 붙인다. 화면에는 지금 구역과 다음 구역만 있다. 모든 모양은 회색 상자이고 3D 그림은 4단계에서 입힌다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.3, Input System 1.x(코드 정의 입력), AI Navigation 2.0.17(`NavMeshSurface`, 구역마다 미리 구운 지도), uGUI + TextMesh Pro(Noto Sans KR), Unity Test Framework(EditMode/PlayMode), Unity CLI 1.3(`~/.unity/bin/unity`).

**Spec:** `/Users/jay/workspace/nestfall/docs/superpowers/specs/2026-12-13-colony-shooter-design.md` (5절 2단계, 4절 "무기와 탄약"·"첫 완성판에 넣을 분량", 8절 "만드는 사람에게 맡긴 것")

## Global Constraints

- Unity `6000.7.0f1`, Universal Render Pipeline, 대상 기기 Mac, 조작은 키보드와 마우스.
- 성능 기준: 기준 장비(Apple M5 MacBook Air)에서 1920×1080, 적 20마리가 동시에 있어도 초당 60장(측정값 59 이상).
- 게임 속 글자는 한국어.
- 다른 영화나 게임의 이름, 괴물, 부대, 회사, 맵, 생김새를 쓰지 않는다.
- 외부 자원은 무료만 쓴다. 저장소가 공개이므로 저장소에 넣는 외부 파일은 CC0 또는 CC-BY(출처 표시)만.
- 2단계는 회색 상자. 적과 무기의 3D 그림은 4단계에서 입힌다.
- 작업 하나가 끝나면 플레이할 수 있어야 한다.
- 작업 하나를 마쳐 커밋하면 바로 `git push`한다(작업 갈래 포함). main에 합치기, 강제 push, PR은 Jay가 요청할 때만.
- Jay에게 Unity 화면 작업을 시키지 않는다. 확인은 자동 검사, 재생 상태 확인 스크립트, 캡처로 하고, Jay는 플레이만 한다.
- 커밋 끝줄: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`

## Review Focus

설계가 말하지 않았지만 플레이하는 사람이 부딪히기 쉬운 상황이다. 각 줄의 검사는 표의 Task에 들어 있다.

| 상황 | 기대하는 동작 | 검사가 있는 곳 |
|---|---|---|
| 적 하나가 길 찾기 지도 밖에 끼거나 바닥 아래로 떨어짐 | 구역이 영원히 안 끝나는 일이 없다. 2초 안에 지도 위로 옮기고, 못 옮기면 처치된 것으로 친다 | Task 7 `Stuck_enemy_is_moved_back_or_removed_so_the_zone_can_clear` |
| 마지막 적이 죽는 순간 플레이어도 죽음 | 보급품 화면이 뜨지 않고 다시 시작만 한 번 일어난다 | Task 9 `Zone_cleared_after_death_does_not_open_supplies` |
| 유탄이 벽 바로 너머에서 터짐 | 벽 뒤의 적은 맞지 않고, 플레이어 자신도 피해를 받지 않는다 | Task 4 `Explosion_does_not_hit_through_walls_or_hurt_the_shooter` |
| 재장전 중 무기 바꾸기, 없는 무기의 숫자 키 | 재장전이 취소되고 새 무기가 바로 준비된다. 없는 무기 키는 아무 일도 하지 않는다 | Task 2 `Switching_cancels_reload_and_missing_slot_is_ignored` |
| 문 앞에서 서성이기 | 입구 문은 플레이어가 구역 안쪽 3m를 넘은 뒤에만 닫혀 문에 끼지 않는다. 열린 출구로 되돌아가도 다음 구역은 시작되지 않는다 | Task 7 `Entry_door_closes_only_after_the_player_is_inside` |

## 이 계획을 쓰기 전에 확인한 것

- `NavMeshSurface`는 굽힌 지도를 자기 위치·회전에 맞춰 올린다: `Library/PackageCache/com.unity.ai.navigation@*/Runtime/NavMeshSurface.cs` 221행 `NavMesh.AddNavMeshData(m_NavMeshData, transform.position, transform.rotation)`. 그래서 지도를 품은 구역 프리팹을 어디에 놓아도 된다.
- 1단계 구조: `Colony/Assets/Game/{Core,Runtime/{Combat,Enemies,Feel,Flow,Player,Tuning,Ui,Waves},Bench,Prefabs,Tuning,Scenes,Materials,Fonts}`, 검사 `Colony/Assets/Tests/{EditMode,PlayMode}`, 도구 `Colony/AgentScripts/`(ArenaBuilder.cs, run-tests.sh, recompile.sh, playcheck.sh, bench.sh, BenchBuild.cs, checks/).
- `EnemyCharger`를 직접 참조하는 곳: `WaveSpawner.cs`, `Knockback.cs`, 검사 4개(`WaveSpawnerTests`, `EnemyFeelTests`, `HudRadarTests`, `EnemyChargerTests`), `ArenaBuilder.cs`, `checks/` 7개.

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

## 모든 Task의 마지막에 하는 일

1. `bash AgentScripts/run-tests.sh all` → 실패 0.
2. `unity command console status --project-path $PROJECT` → `consoleErrors: 0`.
3. 검사·빌드가 바꾼 글꼴 파일(`NotoSansKR-Bold SDF.asset`, `LiberationSans SDF.asset`)은 새 글자를 위해 바꾼 게 아니면 `git checkout --`으로 되돌린다.
4. 커밋하고 `git push`.

## 쓰는 스킬

| Task | 스킬 |
|---|---|
| 전부 | `superpowers:test-driven-development`, `unity-cli`(`references/playmode-verification-loop.md`) |
| 5, 6 (적의 판단) | `craft-game-floors`(`references/game-feel.md`의 예고 동작) |
| 7, 8, 11 (구역, 길 찾기) | `initialize-ai-navigation` |
| 4 (유탄 충돌) | `fix-3d-physics-collisions` |
| 8, 9 (화면) | `create-ui`(uGUI, 코드로 만듦) |
| 14 | `code-review`, `superpowers:verification-before-completion` |

## File Structure

```
Colony/Assets/Game/
  Core/                         엔진을 모르는 규칙 (EditMode 검사)
    RunPlan.cs                  구역 순서 9개 뽑기, 무기 상자 구역 정하기 (시드)
    EncounterPlan.cs            구역 깊이 → 웨이브별 적 구성 (WaveSpec)
    SpitterBrain.cs             점액 생물의 판단: 다가가기/물러서기/뱉기 준비/뱉기
    BruteBrain.cs               큰 생물의 판단: 다가가기/내리찍기 준비/내리찍기/돌진 준비/돌진/숨 고르기
    Upgrades.cs                 UpgradeId, UpgradeGroup, UpgradeDef, UpgradeCatalog(15종)
    UpgradeDeck.cs              겹치지 않게 3장 뽑기 (시드, 최대 중첩 제외)
    PlayerStats.cs              고른 강화를 모은 배율·보너스
    (기존) Health, WeaponAmmo, DashCharges, Cooldown 에 크기 바꾸기 함수 추가
  Runtime/
    Enemies/Enemy.cs            적 공통 바탕(추격, 죽음 알림, 속도, 끼임 복구)
    Enemies/EnemyCharger.cs     (기존) Enemy를 물려받게 고침
    Enemies/EnemySpitter.cs     SpitterBrain을 몸에 연결, 점액 발사
    Enemies/EnemyBrute.cs       BruteBrain을 몸에 연결, 돌진과 내리찍기
    Combat/AcidGlob.cs          점액 탄 (곧게 날아가 플레이어에게 피해)
    Combat/Grenade.cs           유탄 (포물선, 닿거나 2.5초 뒤 폭발)
    Combat/Explosion.cs         폭발 피해 계산(반경, 거리 감쇠, 벽 가림, 쏜 사람 제외)
    Combat/WeaponCache.cs       쓰러진 대원 자리의 무기 상자
    Player/PlayerWeapon.cs      (기존) 무기 여러 개, 숫자 키 바꾸기, 산탄·유탄 발사
    Player/WeaponSlot.cs        무기 하나의 수치와 탄약
    Tuning/SpitterTuning.cs, BruteTuning.cs (EnemyTuning을 물려받음), EncounterTuning.cs, EnemyRoster.cs
    Zones/ZoneLayout.cs         구역 프리팹의 뿌리: 입구·출구 기준점, 문, 시작 감지, 출현 지점, 무기 자리
    Zones/Door.cs               열고 닫히는 문
    Zones/ZoneTrigger.cs        플레이어가 들어오면 한 번 알림
    Zones/ZoneEncounter.cs      구역 전투(웨이브, 섞인 적, 탄약 떨어뜨리기). 1단계 WaveSpawner를 대신한다
    Flow/RunDirector.cs         한 판의 흐름: 구역 붙이기, 전투 시작, 보급품, 다음 구역
    Ui/Hud.cs                   (기존) 구역 표시, 무기 칸, 판 완료 패널
    Ui/SupplyScreen.cs          "보급품 도착" 카드 3장
  Zones/Zone01..Zone12.prefab (+ ZoneNN-NavMesh.asset)
  Scenes/Run.unity              한 판 장면 (Arena.unity를 대신한다)
Colony/AgentScripts/
  ArenaBuilder.cs               부품(플레이어, 적·탄약 프리팹, 글꼴, 재질)만 남긴다
  ZoneBuilder.cs                구역 12종 프리팹과 지도 굽기
  RunBuilder.cs                 Run 장면 조립
```

`Runtime/Waves/WaveSpawner.cs`와 `Scenes/Arena.unity`(+ `Arena-NavMesh.asset`)는 Task 7에서 지운다. 같은 일을 두 곳에서 하지 않기 위해서다. 1단계 방 모양은 `Zone01`(격납고)로 옮긴다.

## 시작 수치 (모두 수치 자산에 넣어 플레이 의견으로 고친다)

| 대상 | 값 |
|---|---|
| 산탄총 | 알갱이 8개 × 12, 퍼짐 6°, 초당 1.25발, 탄창 6, 시작 예비 18, 예비 최대 36, 재장전 1.6초, 줍기당 2 |
| 유탄 발사기 | 초속 22m, 중력 -12, 폭발 반경 3.5m, 중심 피해 90(가장자리 30%), 초당 1발, 탄창 4, 시작 예비 6, 예비 최대 12, 재장전 2.0초, 줍기당 1 |
| 소총 | 1단계 값 그대로, 줍기당 8 |
| 무기 바꾸기 | 0.25초 동안 못 쏨 |
| 근접 타격 | 피해 40, 거리 2.2m, 간격 0.6초 (소총 수치에서 플레이어 수치로 옮김) |
| 점액 생물 | 체력 60, 속도 3.5, 선호 거리 10m, 뱉는 거리 16m, 준비 0.5초, 간격 2.2초, 탄속 14, 탄 피해 12, 너무 가까우면(6m 안) 물러남 |
| 큰 생물 | 체력 400, 속도 2.6, 내리찍기 거리 2.8m·준비 0.7초·피해 30·반경 3m, 돌진 거리 9m·준비 0.8초·속도 14·0.6초·피해 25·간격 5초, 숨 고르기 1초, 밀려남 0.2배 |
| 떼 생물 | 1단계 값 그대로(체력 50, 속도 4→6) |
| 구역 전투 | 깊이 1~3은 웨이브 2개, 4~9는 3개. 웨이브마다 떼 `5 + 깊이`, 점액 `깊이 ≥ 2 ? 1 + (깊이 - 2) / 3 : 0`, 큰 것은 깊이 ≥ 4일 때 마지막 웨이브에만 `1 + (깊이 - 4) / 3`. 동시에 살아 있는 적 최대 20, 웨이브 사이 3초 |
| 무기 상자 | 산탄총은 구역 2~4 중 하나, 유탄 발사기는 구역 5~7 중 하나 (이미 들고 있으면 놓지 않음) |

---

### Task 1: 적 공통 바탕

**이 Task가 끝나면:** 떼 생물이 `Enemy`를 물려받고, 적을 다루는 코드(탄약 떨어뜨리기, 레이더, 밀려남)가 적의 종류를 가리지 않는다. 플레이는 1단계와 같다.

**Files:**
- Create: `Runtime/Enemies/Enemy.cs`
- Modify: `Runtime/Enemies/EnemyCharger.cs`, `Runtime/Waves/WaveSpawner.cs`, `Runtime/Feel/Knockback.cs`, `Runtime/Ui/Hud.cs`, `Runtime/Tuning/EnemyTuning.cs`, 검사 4개, `AgentScripts/checks/*.cs`

**Interfaces:**
- Produces:
  - `public abstract class Enemy : MonoBehaviour` (`[RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]`)
    - `public Damageable Target { get; }`, `public float MoveSpeed { get; }`, `public bool IsDead { get; }`
    - `public event Action<Enemy> Died` (한 번, 그 뒤 Destroy)
    - `public virtual void Init(EnemyTuning tuning, Damageable target)` — 1단계 EnemyCharger.Init이 하던 일(속도·가속·회전·정지 거리, 체력, 죽음 연결)
    - `public void SetMoveSpeed(float speed)`
    - `protected abstract void Think(float dt)` — 살아 있고 표적이 살아 있을 때 매 프레임
    - `protected void Chase(float dt)` — 0.2초마다 표적 위치로 길 다시 찾기
    - `protected EnemyTuning Tuning`, `protected NavMeshAgent Agent`, `protected Vector3 ToTarget` (높이 뺀 방향)
  - `EnemyTuning.knockbackScale` (float, 기본 1)
  - `WaveSpawner.Enemies : IReadOnlyList<Enemy>`, `Knockback`은 `Enemy`를 읽고 `knockbackScale`을 곱한다.

- [x] **Step 1: 검사 고치기.** `EnemyChargerTests`, `EnemyFeelTests`, `WaveSpawnerTests`, `HudRadarTests`에서 `EnemyCharger`를 `Enemy`로 받는 곳을 바꾸고, 새 검사 하나를 더한다:

```csharp
[UnityTest] public IEnumerator Knockback_is_scaled_by_the_enemy_tuning()
// knockbackScale 0.2인 적을 맞히면 밀려난 거리가 knockbackDistance × 0.2 (±0.02)
```

- [x] **Step 2: 실행해서 실패 확인.** `run-tests.sh playmode` → 컴파일은 되고(검사는 `Enemy`가 없으니 먼저 빈 `Enemy` 껍데기를 만들어 둔다) 새 검사가 실패한다.
- [x] **Step 3: `Enemy`를 만들고 `EnemyCharger : Enemy`로 옮긴다.** EnemyCharger에는 "가까우면 때린다"만 남긴다(`Think`). `Knockback`은 `GetComponent<Enemy>()`와 `knockbackScale`을 쓴다.
- [x] **Step 4: 전체 검사 통과, `checks/`의 `EnemyCharger` 참조를 `Enemy`로 바꾸고 `playcheck.sh checks/enemy.cs`로 확인.**
- [x] **Step 5: 커밋 "적 공통 바탕(Enemy)" 후 push.**

---

### Task 2: 무기 여러 개와 숫자 키

**이 Task가 끝나면:** 플레이어가 무기 칸을 여러 개 가질 수 있고 1/2/3 키로 바꾼다. 화면 오른쪽 아래에 지금 무기의 이름과 탄약, 그 위에 가진 무기 칸이 보인다. 탄약 상자는 가진 무기마다 정해진 양을 채운다. 지금은 소총 하나뿐이라 플레이는 1단계와 같다.

**Files:**
- Create: `Runtime/Player/WeaponSlot.cs`, `Tests/PlayMode/WeaponSlotsTests.cs`
- Modify: `Runtime/Player/PlayerWeapon.cs`, `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Tuning/WeaponTuning.cs`, `Runtime/Tuning/PlayerTuning.cs`, `Runtime/Combat/AmmoPickup.cs`, `Runtime/Waves/WaveSpawner.cs`, `Runtime/Ui/Hud.cs`, `Core/WeaponAmmo.cs`, `Tuning/Rifle.asset`, `Tuning/Player.asset`, `Tests/PlayMode/TestRig.cs`

**Interfaces:**
- Consumes: Task 1 `Enemy`.
- Produces:
  - `WeaponTuning`: `string displayName`, `WeaponKind kind` (`Hitscan`, `Pellets`, `Grenade`), `int pelletCount`, `float spreadDegrees`, `float projectileSpeed`, `float projectileGravity`, `float explosionRadius`, `int explosionDamage`, `int pickupAmount`. 근접 수치(`meleeDamage`, `meleeRange`, `meleeCooldown`)는 `PlayerTuning`으로 옮긴다.
  - `public sealed class WeaponSlot { public WeaponTuning Tuning; public WeaponAmmo Ammo; }`
  - `PlayerWeapon.Init(PlayerTuning player, WeaponTuning startWeapon, Camera aimCamera)`
  - `PlayerWeapon.Slots : IReadOnlyList<WeaponSlot>`, `Current : WeaponSlot`, `CurrentIndex : int`, `Ammo => Current.Ammo`(1단계 호출부 유지)
  - `bool PlayerWeapon.Give(WeaponTuning weapon)` — 없던 무기면 칸을 더하고 그 무기로 바꾼 뒤 true, 이미 있으면 예비 탄약에 `pickupAmount × 3`을 더하고 false
  - `void PlayerWeapon.Equip(int index)` — 없는 칸이면 무시, 재장전 취소, 0.25초 동안 못 쏨
  - `int PlayerWeapon.AddPickupAmmo()` — 칸마다 `pickupAmount`를 예비에 더하고 실제로 더한 합을 돌려준다
  - `event Action<WeaponSlot> PlayerWeapon.Equipped`
  - `AmmoPickup.Init(PlayerWeapon weapon)`(양은 무기마다), `PlayerControls.WeaponKeyPressed : int`(1~3, 없으면 0)
  - `Hud`: `WeaponNameText`(지금 무기), `WeaponSlotsText`(예: "1 소총   2 산탄총"), 지금 무기 칸 강조

- [x] **Step 1: 실패하는 검사 쓰기** (`WeaponSlotsTests`, TestRig 플레이어에 산탄총 수치를 하나 더 만들어 쓴다)

```csharp
[UnityTest] public IEnumerator Giving_a_new_weapon_adds_a_slot_and_equips_it()
// Give(shotgun) == true, Slots.Count == 2, CurrentIndex == 1, Current.Tuning == shotgun
[UnityTest] public IEnumerator Giving_an_owned_weapon_adds_reserve_instead()
// 두 번째 Give(shotgun) == false, Slots.Count == 2, 산탄총 예비 += pickupAmount*3
[UnityTest] public IEnumerator Switching_cancels_reload_and_missing_slot_is_ignored()
// 소총 재장전 중 Equip(1) → IsReloading == false, CurrentIndex == 1; Equip(5) → CurrentIndex 그대로
[UnityTest] public IEnumerator Cannot_fire_right_after_switching()
// Equip 직후 0.2초 동안 사격 0발, 0.3초 뒤 사격됨
[UnityTest] public IEnumerator Ammo_pickup_fills_every_carried_weapon_by_its_amount()
// 소총 예비 -8, 산탄총 예비 -2 인 상태에서 AddPickupAmmo() → 각각 +8, +2, 반환값 10
```

`HudTests`에 `Weapon_slots_show_owned_weapons_and_the_current_one`(Give 뒤 WeaponSlotsText == "1 소총   2 산탄총", WeaponNameText == "산탄총") 추가.

- [x] **Step 2: 실행해서 실패 확인.** 새 멤버가 없어 컴파일이 깨지지 않도록 빈 멤버부터 만들고 실행 → 새 검사 6개 실패.
- [x] **Step 3: 구현.** `PlayerWeapon`은 칸 목록과 지금 칸을 갖고, 사격·재장전은 지금 칸의 수치와 탄약으로 한다(이 Task에서 `kind`는 `Hitscan`만 처리). 근접은 `PlayerTuning` 값을 쓴다. `Player.Update`에서 `WeaponKeyPressed`가 0이 아니면 `Equip(key - 1)`. 수치 자산: `Rifle.asset`에 `displayName "소총"`, `kind Hitscan`, `pickupAmount 8`; `Player.asset`에 근접 값(40, 2.2, 0.6). `EnemyTuning.ammoDropAmount`는 지운다(양은 무기마다).
- [x] **Step 4: 전체 검사 통과, 재생 캡처로 무기 칸 표시 확인.**
- [x] **Step 5: 커밋 "무기 여러 개, 숫자 키, 무기마다 탄약 줍기" 후 push.**

---

### Task 3: 산탄총

**이 Task가 끝나면:** 산탄총 수치 자산이 있고, 쏘면 알갱이 8개가 퍼져 가까운 적을 한 번에 쓰러뜨린다. 이 Task에서는 확인을 위해 재생 중 스크립트로 쥐여 준다(구역 안 무기 상자는 Task 10).

**Files:**
- Create: `Tuning/Shotgun.asset`, `AgentScripts/checks/shotgun.cs`
- Modify: `Runtime/Player/PlayerWeapon.cs`, `Tests/PlayMode/PlayerWeaponTests.cs`

**Interfaces:**
- Consumes: Task 2 `WeaponTuning.kind/pelletCount/spreadDegrees`, `Give`.
- Produces: `PlayerWeapon`이 `Pellets`를 쏜다. 한 번 쏠 때 `Fired`는 한 번, 맞은 대상마다 `HitTarget`.

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Shotgun_fires_all_pellets_in_one_shot()
// 5m 앞 넓은 표적(4×4m), pelletCount 8, damage 12 → 한 발에 체력 -96, Fired 1번, 탄창 -1
[UnityTest] public IEnumerator Pellets_spread_within_the_cone()
// spreadDegrees 6, 20m 앞 1m 표적 → 8개 중 일부만 맞는다(0 < 맞은 수 < 8). 퍼짐 0이면 8개 모두
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 알갱이마다 조준 방향을 원뿔 안에서 고르게 흩뜨려(`Random.insideUnitCircle * tan(spread)`) 쏜다. 같은 대상을 여러 알갱이가 맞히면 피해를 더해 한 번에 준다(죽음이 한 번만 보고되게).
- [x] **Step 4: `Shotgun.asset`을 시작 수치대로 만들고(`ArenaBuilder`에 `BuildWeaponTunings` 추가), `checks/shotgun.cs`로 재생 중 쥐여 주고 쏘아 적 처치 확인, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "산탄총" 후 push.**

---

### Task 4: 유탄 발사기와 폭발

**이 Task가 끝나면:** 유탄이 포물선으로 날아가 닿으면 터지고, 반경 안의 적이 거리만큼 줄어든 피해를 받는다. 벽 뒤의 적과 쏜 사람은 맞지 않는다.

**Files:**
- Create: `Runtime/Combat/Grenade.cs`, `Runtime/Combat/Explosion.cs`, `Tuning/Launcher.asset`, `Prefabs/Grenade.prefab`, `Tests/PlayMode/ExplosionTests.cs`
- Modify: `Runtime/Player/PlayerWeapon.cs`, `AgentScripts/ArenaBuilder.cs`

**Interfaces:**
- Produces:
  - `public static int Explosion.Detonate(Vector3 center, float radius, int damage, LayerMask blockers, Damageable ignore, Action<Damageable, bool> onHit)` — 맞힌 수를 돌려준다. 피해 = `damage × lerp(1, 0.3, 거리/반경)`. 중심에서 대상 가장 가까운 점까지 `blockers`(환경 레이어)에 막히면 제외.
  - `Grenade.Launch(Vector3 position, Vector3 velocity, float gravity, WeaponTuning tuning, LayerMask blockers, Damageable owner, Action<Damageable, bool> onHit)` — 매 프레임 이전 위치에서 새 위치로 Raycast해서 뚫고 지나가지 않는다. 닿거나 2.5초 뒤 폭발.
  - `WeaponTuning.grenadePrefab` (Grenade)

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Explosion_damage_falls_off_with_distance()
// 반경 4, 피해 100: 중심 0m 대상 -100, 반경 끝 근처(3.9m) 대상 -30±3
[UnityTest] public IEnumerator Explosion_does_not_hit_through_walls_or_hurt_the_shooter()
// 벽(blockers 레이어) 너머 2m 대상 체력 그대로, ignore로 넘긴 쏜 사람 체력 그대로
[UnityTest] public IEnumerator Grenade_explodes_on_contact_with_the_floor()
// 바닥으로 쏜 유탄이 0.5초 안에 터지고 근처 대상이 피해를 받는다
[UnityTest] public IEnumerator Fast_grenade_does_not_pass_through_a_thin_wall()
// 초속 60으로 0.1m 벽을 향해 쏘면 벽 앞에서 터진다(벽 뒤 대상은 무사)
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** `PlayerWeapon`의 `Grenade` 종류는 총구 앞 0.5m에서 조준 방향 × `projectileSpeed`로 유탄을 만든다. 폭발이 맞힌 대상은 `HitTarget`으로 알린다(명중 표시·처치 체력 회복이 그대로 동작). 폭발 그림은 1단계 `DebrisBurst`를 주황 재질로 재사용하고, 화면 흔들림은 `ViewKick.Shake`.
- [x] **Step 4: `Launcher.asset`과 `Grenade.prefab`을 빌더로 만들고, 재생 중 쥐여 주어 적 무리에 쏘는 확인 스크립트(`checks/launcher.cs`), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "유탄 발사기와 폭발" 후 push.**

---

### Task 5: 점액 생물

**이 Task가 끝나면:** 거리를 두고 몸을 젖혔다가(0.5초 예고) 점액을 뱉는 적이 있다. 점액은 곧게 날아오므로 옆으로 움직이거나 대시하면 피할 수 있다. 너무 가까이 가면 물러난다.

**Files:**
- Create: `Core/SpitterBrain.cs`, `Runtime/Enemies/EnemySpitter.cs`, `Runtime/Combat/AcidGlob.cs`, `Runtime/Tuning/SpitterTuning.cs`, `Tuning/Spitter.asset`, `Prefabs/Spitter.prefab`, `Prefabs/AcidGlob.prefab`, `Tests/EditMode/SpitterBrainTests.cs`, `Tests/PlayMode/EnemySpitterTests.cs`
- Modify: `AgentScripts/ArenaBuilder.cs`

**Interfaces:**
- Produces:
  - `public enum SpitterAction { Approach, Retreat, Hold, WindUp, Spit }`
  - `public sealed class SpitterBrain { public SpitterBrain(float preferred, float range, float tooClose, float windUp, float interval); public SpitterAction Tick(float dt, float distance, bool canSee); public bool IsWindingUp { get; } }` — `Spit`은 준비가 끝난 그 프레임에 한 번만
  - `SpitterTuning : EnemyTuning` (`preferredDistance 10`, `spitRange 16`, `tooCloseDistance 6`, `spitWindup 0.5`, `spitInterval 2.2`, `projectileSpeed 14`, `projectileDamage 12`, `AcidGlob glob`)
  - `EnemySpitter : Enemy`, `public bool IsWindingUp`
  - `AcidGlob.Launch(Vector3 from, Vector3 velocity, int damage, Damageable target)` — 환경이나 플레이어에 닿으면 사라지고, 플레이어면 피해

- [x] **Step 1: 실패하는 검사**

```csharp
// SpitterBrainTests (EditMode)
[Test] public void Approaches_when_out_of_range_or_blind()      // (dist 20, see) → Approach; (dist 8, !see) → Approach
[Test] public void Retreats_when_too_close()                     // dist 4 → Retreat
[Test] public void Winds_up_then_spits_once()                    // dist 10, see: Tick(0.1) → WindUp ... 0.5초 누적 → Spit 한 번, 바로 다음 Tick은 Hold
[Test] public void Waits_the_interval_between_spits()            // Spit 뒤 2.2초 전에는 WindUp이 시작되지 않는다
[Test] public void Losing_sight_cancels_the_wind_up()            // 준비 중 canSee=false → Approach, 다시 보이면 준비를 처음부터
// EnemySpitterTests (PlayMode)
[UnityTest] public IEnumerator Spitter_keeps_its_distance_and_hits_a_still_player()
// 길 찾기 바닥 위, 가만히 선 플레이어 15m 앞: 6초 안에 플레이어 체력 감소, 그동안 거리 6m 이상 유지
[UnityTest] public IEnumerator Glob_misses_a_player_who_sidesteps()
// 준비가 시작되면 플레이어를 옆으로 3m 옮김 → 그 점액은 맞지 않는다
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** `EnemySpitter.Think`는 `canSee`를 눈높이 Raycast(환경 레이어)로 구하고 행동에 따라 `Chase`/물러날 지점으로 이동/멈춤/점액 발사. 준비 중에는 몸을 위로 1.2배 늘려 예고한다(회색 단계의 표시). 겉모습: 보라색 캡슐에 납작한 머리(4단계에서 교체).
- [x] **Step 4: 프리팹·수치 자산을 빌더로 만들고, 재생 중 적 하나를 꺼내 보는 확인(`checks/spitter.cs`), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "점액 생물" 후 push.**

---

### Task 6: 큰 생물

**이 Task가 끝나면:** 느리고 단단한 큰 적이 있다. 가까우면 0.7초 예고 뒤 앞을 내리찍고, 9m 안에서 보이면 0.8초 예고 뒤 곧게 돌진한다. 공격 뒤 1초 동안 숨을 고르는 틈이 있다. 잘 밀려나지 않는다.

**Files:**
- Create: `Core/BruteBrain.cs`, `Runtime/Enemies/EnemyBrute.cs`, `Runtime/Tuning/BruteTuning.cs`, `Tuning/Brute.asset`, `Prefabs/Brute.prefab`, `Tests/EditMode/BruteBrainTests.cs`, `Tests/PlayMode/EnemyBruteTests.cs`
- Modify: `AgentScripts/ArenaBuilder.cs`

**Interfaces:**
- Produces:
  - `public enum BruteAction { Approach, SlamWindUp, Slam, ChargeWindUp, Charge, Recover }`
  - `public sealed class BruteBrain { public BruteBrain(BruteTimings t); public BruteAction Tick(float dt, float distance, bool canSee); }` — `BruteTimings`는 Global의 시작 수치를 담는 struct
  - `BruteTuning : EnemyTuning`, `EnemyBrute : Enemy`, `public BruteAction Action`

- [x] **Step 1: 실패하는 검사**

```csharp
// BruteBrainTests (EditMode)
[Test] public void Slams_when_close_after_the_wind_up()           // dist 2: SlamWindUp 0.7초 → Slam 한 번 → Recover 1초 → Approach
[Test] public void Charges_from_mid_range_when_it_can_see()        // dist 7, see: ChargeWindUp 0.8초 → Charge 0.6초 → Recover
[Test] public void Does_not_charge_again_before_the_cooldown()     // 돌진 뒤 5초 안에는 dist 7에서도 Approach
[Test] public void Does_not_charge_without_sight()                 // dist 7, !see → Approach
// EnemyBruteTests (PlayMode)
[UnityTest] public IEnumerator Slam_hurts_a_player_in_front_but_not_behind()
[UnityTest] public IEnumerator Charge_hits_once_and_stops_at_walls()
// 돌진 경로의 플레이어 체력 -25 한 번, 벽에 닿으면 멈춤(벽을 지나지 않음)
[UnityTest] public IEnumerator Brute_barely_moves_when_shot()     // knockbackScale 0.2
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 돌진은 `Agent.Move`로 방향 고정 이동(지도 밖으로 나가지 않는다). 내리찍기는 앞 반원 반경 3m 안의 플레이어에게 한 번. 예고는 몸을 낮추고(0.85배) 붉게 바꾼다. 겉모습: 큰 회갈색 캡슐 2.4m(4단계에서 교체).
- [x] **Step 4: 빌더로 프리팹·수치 자산, 확인 스크립트(`checks/brute.cs`), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "큰 생물" 후 push.**

---

### Task 7: 구역 하나 — 문, 시작 감지, 섞인 적의 구역 전투

**이 Task가 끝나면:** `Run` 장면에서 격납고 구역(Zone01, 1단계 방)에 들어가면 입구 문이 닫히고, 깊이에 맞는 웨이브(떼·점액·큰 것 섞임)가 나온다. 다 처치하면 출구 문이 열린다. 1단계 `Arena` 장면과 `WaveSpawner`는 지운다.

**Files:**
- Create: `Core/EncounterPlan.cs`, `Runtime/Zones/{ZoneLayout,Door,ZoneTrigger,ZoneEncounter}.cs`, `Runtime/Tuning/{EncounterTuning,EnemyRoster}.cs`, `Tuning/{Encounter,Roster}.asset`, `Zones/Zone01.prefab`, `Zones/Zone01-NavMesh.asset`, `Scenes/Run.unity`, `AgentScripts/{ZoneBuilder,RunBuilder}.cs`, `Tests/EditMode/EncounterPlanTests.cs`, `Tests/PlayMode/{DoorTests,ZoneEncounterTests}.cs`
- Delete: `Runtime/Waves/WaveSpawner.cs`, `Scenes/Arena.unity`, `Scenes/Arena-NavMesh.asset`, `Tests/PlayMode/WaveSpawnerTests.cs`(검사 내용은 `ZoneEncounterTests`로 옮긴다), `ArenaBuilder`의 방·게임 조립 부분(`BuildRoom`, `BakeNavMesh`, `BuildGame`, `BuildTargets`, `RemoveTargets`)
- Modify: `Runtime/Flow/GameLoop.cs`(`Begin(Player, Hud)`), `Runtime/Ui/Hud.cs`(`SetEncounter(ZoneEncounter)`), `Tests/PlayMode/{HudTests,HudRadarTests,GameLoopTests}.cs`, `Bench/PerfBench.cs`, `AgentScripts/BenchBuild.cs`, `AgentScripts/checks/*`, `ProjectSettings/EditorBuildSettings.asset`

**Interfaces:**
- Consumes: Task 1 `Enemy`, Task 5·6 적 프리팹과 수치.
- Produces:
  - `public struct WaveSpec { public int Swarmers, Spitters, Brutes; }`
  - `public static IReadOnlyList<WaveSpec> EncounterPlan.Waves(int depth, EncounterRules rules)` — `EncounterRules`는 시작 수치 표의 구역 전투 값을 담는 struct
  - `Door`: `bool IsOpen`, `void Open()`, `void Close()`(0.4초 미닫이, 닫히면 길도 막음: `NavMeshObstacle` carve)
  - `ZoneTrigger`: `event Action PlayerEntered`(한 번)
  - `ZoneLayout`: `Transform Entry`, `Transform Exit`, `Door EntryDoor`, `Door ExitDoor`, `ZoneTrigger StartTrigger`, `Transform[] SpawnPoints`, `Transform[] WeaponSpots`, `Transform PlayerStart`, `ZoneEncounter Encounter`, `void PlaceAfter(ZoneLayout previous)`(내 입구를 앞 구역 출구에 맞춤, 회전 없음)
  - `ZoneEncounter`: `Configure(EncounterTuning, EnemyRoster, AmmoPickup, Transform[] spawnPoints)`, `Begin(Damageable target, PlayerWeapon weapon, PlayerStats stats, int depth)`, `int Wave`, `int WaveCount`, `int Alive`, `IReadOnlyList<Enemy> Enemies`, `bool IsCleared`, `event Action ZoneCleared`(한 번), `event Action<Enemy> EnemyKilled`. 1단계 규칙 유지: 8m 안 출현 금지, 출현 간격, 동시 20, 떼 생물 속도는 깊이로 4→6, 죽으면 탄약 떨어뜨리기(확률은 `EnemyTuning.ammoDropChance + stats.AmmoDropBonus`).
  - `PlayerStats`는 Task 9에서 채운다. 이 Task에서는 빈 클래스(`AmmoDropBonus => 0`)를 Core에 만든다.
  - `GameLoop.Begin(Player player, Hud hud = null)`(웨이브 인자 삭제), `Hud.Bind(Player player, GameLoop loop)`, `Hud.SetEncounter(ZoneEncounter encounter)`(레이더 점과 적 목록의 출처. null이면 점 없음)

- [x] **Step 1: 실패하는 검사**

```csharp
// EncounterPlanTests (EditMode)
[TestCase(1, 2, 6, 0, 0)] [TestCase(2, 2, 7, 1, 0)] [TestCase(5, 3, 10, 2, 0)]
public void Waves_follow_the_depth_rules(int depth, int waves, int swarmers, int spitters, int brutesFirstWave)
[Test] public void Brutes_appear_only_in_the_last_wave_from_depth_four()   // 깊이 4: 마지막 웨이브 1, 깊이 7: 2
// DoorTests
[UnityTest] public IEnumerator Closed_door_blocks_and_open_door_does_not()  // 닫힘: Raycast가 문에 맞음 / Open 0.5초 뒤 지나감
// ZoneEncounterTests (1단계 WaveSpawnerTests의 6개를 옮기고 아래를 더한다)
[UnityTest] public IEnumerator Clears_once_after_every_wave_is_dead()        // ZoneCleared 1번, IsCleared
[UnityTest] public IEnumerator Mixed_wave_spawns_each_kind()                 // WaveSpec(2,1,1) → 종류별 수
[UnityTest] public IEnumerator Stuck_enemy_is_moved_back_or_removed_so_the_zone_can_clear()
// 지도 밖 공중(지도에서 30m)에 둔 적 → 2초 안에 지도 위로 옮겨지거나 처치됨, 결국 ZoneCleared
[UnityTest] public IEnumerator Entry_door_closes_only_after_the_player_is_inside()
// 플레이어가 입구 문 앞 1m: 문 열림 / StartTrigger(안쪽 3m) 통과 뒤: 닫힘, 전투 시작
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 끼임 복구는 `Enemy`에 둔다: 2초 넘게 `!Agent.isOnNavMesh`이거나 높이가 구역 바닥 - 5m 아래면 `NavMesh.SamplePosition`(반경 6m)으로 옮기고, 못 찾으면 죽음 처리. `ZoneBuilder.BuildZone01()`은 1단계 방(30×20, 기둥 4, 상자 2)을 남쪽 입구·북쪽 출구·출구 뒤 6m 통로가 있는 구역 프리팹으로 만들고 `NavMeshSurface`를 구워 `Zone01-NavMesh.asset`으로 저장한다. `RunBuilder.BuildRunScene()`은 플레이어·화면 표시·GameLoop·조명과 구역 하나를 놓은 `Run.unity`를 만들고 빌드 목록을 `Run.unity` 하나로 바꾼다. 이 Task의 임시 흐름: 장면의 구역 하나가 깊이 1로 시작한다(Task 8에서 RunDirector로 바뀐다).
- [x] **Step 4: 측정 도구를 `Run` 장면에 맞추고(적 20마리: 떼 14·점액 4·큰 것 2) `bench.sh`로 59장 이상 확인. 재생 캡처, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "구역 하나: 문, 시작 감지, 섞인 적" 후 push.**

---

### Task 8: 한 판의 흐름 — 구역 9개 잇기

**이 Task가 끝나면:** 판을 시작할 때마다 구역 순서가 달라지고, 구역을 정리하면 출구가 열리고 통로 끝에 다음 구역이 붙는다. 들어가면 뒤 문이 잠기고 앞 구역은 사라진다. 화면 위에 "구역 3 / 9"와 9칸 진행 표시가 있다. 9번째 구역을 정리하면 "구역 9개 정리 — 걸린 시간 12:34"가 뜨고, 클릭하면 새 판이 시작된다. 전사하면 새 판(새 순서). 이 Task에서는 구역 모양이 아직 Zone01과 그 변형 2개(ZoneBuilder가 기둥 배치만 바꾼 Zone02·03, Task 11에서 진짜 모양으로 바꿈)뿐이다.

**Files:**
- Create: `Core/RunPlan.cs`, `Runtime/Flow/RunDirector.cs`, `Tests/EditMode/RunPlanTests.cs`, `Tests/PlayMode/RunDirectorTests.cs`
- Modify: `Runtime/Ui/Hud.cs`, `AgentScripts/{ZoneBuilder,RunBuilder}.cs`, `Tests/PlayMode/HudTests.cs`

**Interfaces:**
- Produces:
  - `RunPlan.Create(int seed, int shapeCount, int zonesPerRun = 9)` → `int Seed`, `IReadOnlyList<int> ZoneOrder`(서로 다른 모양 번호 `min(9, shapeCount)`개, 모양이 9개보다 적으면 겹치지 않는 묶음을 이어 붙여 9개), `int ShotgunDepth`(2~4), `int LauncherDepth`(5~7), `int WeaponSpotPick(int depth, int spotCount)`
  - `RunDirector`: `Begin(int seed)`(Start에서 `Environment.TickCount`로 부름, 검사는 `autoStart = false` 뒤 직접), `int Depth`(1~9), `ZoneLayout CurrentZone`, `RunPlan Plan`, `float Elapsed`(멈춘 시간 제외), `bool IsComplete`, `event Action<int> ZoneStarted`, `event Action<int> ZoneCleared`, `event Action RunCompleted`
  - `Hud.SetZone(int depth, int total, int cleared)`, `ZoneText`("구역 3 / 9"), `ZonePipsLit`, `RunCompleteVisible`, `RunCompleteText`("구역 9개 정리 — 걸린 시간 12:34")

- [x] **Step 1: 실패하는 검사**

```csharp
// RunPlanTests (EditMode)
[Test] public void Picks_nine_distinct_shapes_out_of_twelve()
[Test] public void Same_seed_gives_the_same_run()
[Test] public void Different_seeds_give_different_orders()              // 시드 1과 2의 ZoneOrder가 다름(확인된 시드로 고정)
[Test] public void Weapon_depths_stay_in_their_ranges()                 // 시드 1~200 모두 2..4, 5..7
[Test] public void Fewer_shapes_than_zones_still_fill_nine_without_back_to_back_repeats()
// RunDirectorTests (PlayMode, 구역 3종으로 짧은 판: zonesPerRun 3, 적 1마리씩)
[UnityTest] public IEnumerator Clearing_a_zone_opens_the_exit_and_attaches_the_next_zone()
[UnityTest] public IEnumerator Entering_the_next_zone_locks_behind_and_removes_the_previous()
[UnityTest] public IEnumerator Last_zone_completes_the_run_and_shows_the_time()
[UnityTest] public IEnumerator Death_restarts_with_a_new_order()          // RestartAction이 한 번 불림
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 이 Task에서 보급품 단계는 없다: 정리 → 바로 출구 열림(Task 9에서 그 사이에 보급품이 들어간다). `RunDirector`가 `Hud.SetEncounter`, `Hud.SetZone`을 부른다. `GameLoop`의 다시 시작은 그대로 장면 다시 불러오기.
- [x] **Step 4: 짧은 판(구역 3개, 적 적게)으로 끝까지 가는 확인 스크립트(`checks/run3.cs`, 적을 스크립트로 처치하며 문 통과), 1920×1080 캡처로 "구역 n / 9" 확인, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "한 판의 흐름: 구역 9개 잇기" 후 push.**

---

### Task 9: 보급품 카드와 강화(첫 8종)

**이 Task가 끝나면:** 구역을 정리하면 게임이 멈추고 "보급품 도착" 아래 카드 3장이 뜬다. 클릭하거나 1/2/3 키로 고르면 강화가 적용되고 출구가 열린다. 첫 8종: 고속탄, 빠른 노리쇠, 확장 탄창, 가벼운 장비, 추가 추진기, 강화 외골격, 흡혈, 응급 처치.

**Files:**
- Create: `Core/Upgrades.cs`, `Core/UpgradeDeck.cs`, `Runtime/Ui/SupplyScreen.cs`, `Tests/EditMode/{UpgradeDeckTests,PlayerStatsTests}.cs`, `Tests/PlayMode/{SupplyScreenTests,UpgradeEffectTests}.cs`
- Modify: `Core/PlayerStats.cs`, `Core/{Health,WeaponAmmo,DashCharges}.cs`, `Runtime/Player/{Player,PlayerMotor,PlayerWeapon}.cs`, `Runtime/Combat/Damageable.cs`, `Runtime/Flow/RunDirector.cs`, `AgentScripts/RunBuilder.cs`

**Interfaces:**
- Produces:
  - `public enum UpgradeGroup { Firepower, Movement, Survival }`, `public enum UpgradeId { ... 15개 ... }`
  - `public sealed class UpgradeDef { public UpgradeId Id; public UpgradeGroup Group; public string Title; public string Description; public int MaxStacks; }`
  - `UpgradeCatalog.All : IReadOnlyList<UpgradeDef>` (15종, 아래 표. 이 Task에서 효과를 연결하는 것은 8종이고, 나머지 7종은 `UpgradeCatalog.Available`에서 빠진다)
  - `UpgradeDeck(IReadOnlyList<UpgradeDef> pool, int seed)`, `IReadOnlyList<UpgradeDef> Draw(int count, IReadOnlyDictionary<UpgradeId, int> owned)` — 서로 다른 것, 최대 중첩에 닿은 것 제외, 남은 게 적으면 남은 만큼
  - `PlayerStats`: `void Apply(UpgradeId)`, `int Count(UpgradeId)`, `IReadOnlyDictionary<UpgradeId,int> Owned`, `event Action Changed`, 그리고 `DamageMultiplier`, `FireRateMultiplier`, `MagazineMultiplier`, `ReloadTimeMultiplier`, `MoveSpeedMultiplier`, `ExtraDashCharges`, `DashRechargeMultiplier`, `MaxHealthBonus`, `DamageTakenMultiplier`, `HealOnKill`, `HealOnClearFraction`, `AmmoDropBonus`, `MeleeDamageMultiplier`, `MeleeRangeMultiplier`, `KillBlast`(bool), `DashInvulnerable`(bool)
  - Core 크기 바꾸기: `Health.SetMax(int max, int healBy)`, `WeaponAmmo.SetMagazineSize(int size)`(줄면 넘친 것은 예비로), `DashCharges.SetMax(int max)`, `DashCharges.SetRechargeSeconds(float s)`
  - `SupplyScreen`: `void Show(IReadOnlyList<UpgradeDef> options, Action<UpgradeDef> onChosen)`, `bool IsOpen`, `void Choose(int index)`, `string OptionTitle(int i)`. 열려 있는 동안 `Time.timeScale = 0`, 마우스 풀림, 플레이어 조작 꺼짐(`Player.SetMenuOpen(bool)`: 조작을 끄고 클릭이 마우스를 다시 잠그지 않게)
  - `Player.Stats : PlayerStats` (Awake에서 만든다). 부품에 넘기는 함수: `PlayerWeapon.UseStats(PlayerStats)`, `PlayerMotor.UseStats(PlayerStats)`, `Damageable.DamageTakenMultiplier`(float, 기본 1)와 `Damageable.Invulnerable`(bool) — 플레이어 몸에만 쓴다

강화 15종 (제목 — 설명 — 최대 중첩, 이 Task에서 연결하는 것은 ●):

| 갈래 | 강화 |
|---|---|
| 화력 | ● 고속탄 — 모든 무기 피해 +15% — 3 / ● 빠른 노리쇠 — 연사 속도 +15% — 3 / ● 확장 탄창 — 탄창 +30% — 2 / 손에 익은 장전 — 재장전 시간 -25% — 2 / 처치 폭발 — 적이 죽은 자리에서 작은 폭발(반경 2.5m, 피해 20) — 1 |
| 움직임 | ● 가벼운 장비 — 이동 속도 +10% — 3 / ● 추가 추진기 — 대시 +1회 — 2 / 빠른 충전 — 대시 충전 시간 -25% — 2 / 회피 기동 — 대시 중 피해를 받지 않음 — 1 / 근접 강화 — 근접 피해 +60%, 거리 +30% — 2 |
| 생존 | ● 강화 외골격 — 최대 체력 +25, 바로 25 회복 — 3 / ● 흡혈 — 처치마다 체력 +2 — 3 / ● 응급 처치 — 구역을 정리할 때마다 최대 체력의 30% 회복 — 2 / 방탄판 — 받는 피해 -15% — 2 / 청소부 — 탄약이 떨어질 확률 +20%p — 2 |

- [x] **Step 1: 실패하는 검사**

```csharp
// UpgradeDeckTests
[Test] public void Draws_three_distinct_upgrades()
[Test] public void Skips_upgrades_at_their_max_stacks()
[Test] public void Returns_fewer_when_the_pool_runs_out()
[Test] public void Different_seeds_offer_different_cards()             // 시드 1과 2의 첫 3장이 다름(확인된 시드)
// PlayerStatsTests
[Test] public void Stacks_multiply_damage()                            // 고속탄 2번 → 1.15² (±0.001)
[Test] public void Exoskeleton_adds_max_health()                       // MaxHealthBonus 50 after 2
// Core 크기 바꾸기 (각 클래스 검사 파일에)
[Test] public void SetMagazineSize_moves_overflow_to_reserve()
[Test] public void SetMax_adds_a_dash_charge_ready_to_use()
// SupplyScreenTests
[UnityTest] public IEnumerator Shows_three_cards_and_pauses_the_game()  // IsOpen, timeScale 0, 제목 3개
[UnityTest] public IEnumerator Choosing_closes_and_reports_once()       // Choose(1) → 콜백 1번(두 번째 Choose 무시), timeScale 1
[UnityTest] public IEnumerator Number_key_picks_a_card()                // 입력 흉내: 키 2 → 두 번째 카드
// UpgradeEffectTests (플레이어에 직접 Apply)
[UnityTest] public IEnumerator Damage_upgrade_raises_rifle_damage()     // 25 → 29 (반올림)
[UnityTest] public IEnumerator Thrusters_add_a_dash_pip_on_the_hud()
[UnityTest] public IEnumerator Leech_heals_on_kill()
[UnityTest] public IEnumerator First_aid_heals_when_the_zone_is_cleared()
[UnityTest] public IEnumerator Zone_cleared_after_death_does_not_open_supplies()
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 흡혈(과 Task 12의 처치 폭발)은 `PlayerWeapon.HitTarget`의 `killed`로 안다(사격·근접·폭발이 모두 이 알림을 낸다). 응급 처치는 `RunDirector`가 `ZoneCleared`에서 부른다. 무기·이동·체력 부품은 `PlayerStats.Changed`에 맞춰 값을 다시 계산한다(체력 최대치, 탄창 크기, 대시 횟수는 Core 크기 바꾸기 함수로). 카드 화면은 Hud처럼 코드로 만든 uGUI: 어두운 바탕, "보급품 도착" 제목, 카드 3장(갈래 색 띠, 제목, 설명, "1"·"2"·"3" 키 표시). 시간은 멈춰 있으므로 카드 화면 안의 움직임은 `unscaledDeltaTime`.
- [x] **Step 4: 재생 확인 스크립트(`checks/supply.cs`: 구역 정리 → 카드 → 키 2 → 강화 적용·출구 열림), 1920×1080 캡처로 카드 화면 확인, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "보급품 카드와 강화 8종" 후 push.**

---

### Task 10: 쓰러진 대원 자리의 무기 상자

**이 Task가 끝나면:** 판마다 구역 2~4 중 한 곳에 산탄총, 5~7 중 한 곳에 유탄 발사기가 쓰러진 대원과 함께 놓인다. 위로 솟은 빛기둥이 멀리서 보이고, 레이더에 노란 점으로 표시된다. 닿으면 줍고, 처음 얻은 무기로 바로 바뀌며 화면에 "산탄총 획득"이 잠깐 뜬다.

**Files:**
- Create: `Runtime/Combat/WeaponCache.cs`, `Prefabs/WeaponCache.prefab`, `Tests/PlayMode/WeaponCacheTests.cs`
- Modify: `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `AgentScripts/ArenaBuilder.cs`

**Interfaces:**
- Produces: `WeaponCache.Init(WeaponTuning weapon, PlayerWeapon player)`, `event Action<WeaponTuning> Taken`; `Hud.ShowNotice(string text)`(1.5초), `Hud.SetMarkers(IReadOnlyList<Transform>)`(레이더 노란 점)

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Touching_the_cache_gives_the_weapon_once()
[UnityTest] public IEnumerator Cache_is_placed_in_the_planned_zone_only()   // RunDirector: ShotgunDepth 구역에만, 이미 가졌으면 없음
[UnityTest] public IEnumerator Radar_shows_the_cache_as_a_marker()
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 겉모습(회색 단계): 바닥에 누운 회색 캡슐(대원), 옆에 무기 상자, 위로 8m 가는 빛기둥(밝은 노란 재질). 구역의 `WeaponSpots` 중 `RunPlan.WeaponSpotPick`이 고른 자리.
- [x] **Step 4: 재생 확인(`checks/cache.cs`), 캡처, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "쓰러진 대원 자리의 무기 상자" 후 push.**

---

### Task 11: 구역 모양 12종

**이 Task가 끝나면:** 구역 모양이 12종이고, 판마다 그중 9개가 다른 순서로 나온다. 모든 구역은 남쪽 입구, 북쪽 출구, 출구 뒤 6m 통로, 출현 지점 6~8곳, 무기 자리 2곳, 구운 길 찾기 지도를 가진다.

**Files:**
- Modify: `AgentScripts/ZoneBuilder.cs`
- Create: `Zones/Zone02..Zone12.prefab` (+ `-NavMesh.asset`), `AgentScripts/checks/zones.cs`

| 번호 | 이름 | 모양 |
|---|---|---|
| 01 | 격납고 | 30×20, 기둥 4, 상자 2 (1단계 방) |
| 02 | 긴 복도 | 12×44, 양옆 움푹한 곳 6 |
| 03 | 기둥 숲 | 28×28, 기둥 12개 격자 |
| 04 | L자 정비소 | ㄴ자, 안쪽 모서리 벽 |
| 05 | 두 층 저장고 | 26×26, 높이 2m 단과 경사로 2 |
| 06 | 고리 통로 | 가운데 막힌 덩어리를 도는 사각 고리 |
| 07 | 구덩이 | 가운데 1.5m 꺼진 바닥과 경사로, 둘레 길 |
| 08 | 컨테이너 마당 | 흩어진 컨테이너 덩어리 |
| 09 | 십자 교차로 | 십자 모양 |
| 10 | 넓은 광장 | 36×30, 낮은 엄폐물 |
| 11 | 다리 | 아래층 위를 지나는 좁은 다리, 양끝 경사로로 내려갈 수 있음 |
| 12 | 둥지 입구 | 비스듬한 벽 조각으로 둥글게 만든 방, 굵은 기둥 |

- [x] **Step 1: 실패하는 확인(`checks/zones.cs`): 12개 프리팹 각각 — 출현 지점마다 `NavMesh.SamplePosition` 1m 안에 지도가 있음, 입구에서 출구까지 길이 이어짐(`NavMesh.CalculatePath` 완전), 출현 지점이 입구에서 8m 넘게 떨어진 곳이 3곳 이상, 무기 자리 2곳이 지도 위.** 지금은 Zone02~12가 없어 실패한다.
- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: `ZoneBuilder`에 모양마다 `BuildZoneNN()`과 `BuildAllZones()`.** 공통 부품(바닥, 벽, 문 틀, 통로, 지도 굽기)은 함수 하나씩. `RunBuilder`가 `RunDirector.shapes`에 12개를 넣는다.
- [x] **Step 4: `checks/zones.cs` 통과, 구역마다 위에서 내려다본 캡처 12장으로 모양 확인, 짧은 판 확인 스크립트로 서로 다른 모양 3개 이어서 통과, 콘솔 오류 0.**
- [x] **Step 5: 커밋 "구역 모양 12종" 후 push.**

---

### Task 12: 나머지 강화 7종

**이 Task가 끝나면:** 강화 15종이 모두 카드에 나온다.

**Files:**
- Modify: `Core/Upgrades.cs`(Available = All), `Runtime/Player/{PlayerWeapon,PlayerMotor}.cs`, `Runtime/Combat/Damageable.cs`, `Runtime/Zones/ZoneEncounter.cs`, `Tests/PlayMode/UpgradeEffectTests.cs`

- [x] **Step 1: 실패하는 검사 7개** — `Reload_upgrade_shortens_reload`(1.2 → 0.9초), `Kill_blast_damages_nearby_enemies`, `Fast_recharge_shortens_dash_recharge`(1.5 → 1.125초), `Evasive_dash_ignores_damage_while_dashing`, `Melee_upgrade_hits_harder_and_further`, `Armor_plate_reduces_damage_taken`(10 → 8.5 → 반올림 9), `Scavenger_raises_ammo_drop_chance`(0.4 → 0.6, 많은 처치로 비율 확인 ±0.07).
- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 처치 폭발은 Task 4의 `Explosion.Detonate`를 쓴다(쏜 사람 제외).
- [x] **Step 4: 전체 검사 통과.**
- [x] **Step 5: 커밋 "나머지 강화 7종" 후 push.**

---

### Task 13: 한 판의 길이 맞추기와 Jay의 플레이

**이 Task가 끝나면:** 구역 9개를 도는 데 15~20분이 걸리는 수치로 맞춰져 있다.

**Files:**
- Modify: `Tuning/*.asset`, `Runtime/Flow/RunDirector.cs`(구역마다 걸린 시간을 기록해 판 완료 화면에 보임)

- [x] **Step 1: 자동 조작(`checks/run-bot.cs`, 1단계 soak-bot을 넓힘)으로 9구역을 돌려 구역마다 걸린 시간과 남은 체력·탄약을 기록한다.** 사람은 봇보다 느리므로 봇 기준 9~13분이면 사람 기준 15~20분 근처로 본다(Ruling으로 기록).
- [x] **Step 2: 수치를 고친다.** 웨이브 크기, 출현 간격, 탄약 확률 순으로 하나씩.
- [x] **Step 3: 측정 도구로 섞인 적 20마리 성능(59장 이상).**
- [x] **Step 4: Jay에게 한 판 플레이를 부탁한다.** 판 완료 화면의 걸린 시간과 의견을 받는다. 의견대로 고치고 다시 플레이. 15~20분과 "재밌다"에 닿을 때까지.
- [x] **Step 5: 고칠 때마다 커밋 후 push.**

---

### Task 14: 2단계 마무리 확인

| 기준 | 확인 방법 |
|---|---|
| 첫 구역부터 아홉 번째 구역까지 끊김 없이 플레이 | Jay의 플레이 + `checks/run-bot.cs` 완주 |
| 연달아 시작한 두 판의 구역 순서와 보급품이 다름 | `RunPlanTests`, `UpgradeDeckTests` + 재생 중 두 판 연속 시작해 순서·첫 카드 기록 비교 |
| 구역 9개에 15~20분 | Jay의 판 완료 화면 시간 |
| 적 20마리(섞임) 1920×1080에서 초당 60장 | `bench.sh` 59 이상 |
| 자동 검사 전부 통과, 콘솔 오류 0 | `run-tests.sh all`, `console status` |
| 코드 검토 결함 정리 | 내장 `code-review` high + 새 문맥 검토자 1명, 고친 것은 검사 먼저 |

- [x] **Step 1~6: 위 표를 차례로 확인한다.** 못 미치면 원인을 찾아 고친 뒤 다시.
- [x] **Step 7: 계획 끝에 "2단계를 마치며"(정한 것, 미룬 작은 문제)를 적고 커밋 "2단계 완료" 후 push. main에 합칠지와 3단계를 시작할지 Jay에게 묻는다.**

## 2단계를 마치며 (2026-12-14)

### 완료 기준 확인

| 기준 | 결과 |
|---|---|
| 첫 구역부터 아홉 번째 구역까지 끊김 없이 플레이 | 자동 조작(checks/run-bot.cs)이 실제 적·실제 무기로 9구역을 끝까지 마침(콘솔 오류 0). 최종 고침 뒤 9구역 확인(checks/run.cs)도 결과 화면까지 이어짐. Jay는 여러 판을 플레이했고 아직 9구역까지 간 판은 없다("유탄 발사기까지 못 가겠다" → 적 출현 간격을 늘려 쉽게 한 뒤 "지금 재밌고 좋다") |
| 연달아 시작한 두 판의 구역 순서와 보급품이 다름 | RunPlanTests·UpgradeDeckTests 통과. 재생 중 두 판 연속(checks/two-runs.cs): 판 1(시드 520080873)은 모양 순서 [1,4,9,10,3,8,5,7,11]·첫 카드 가벼운 장비/근접 강화/고속탄, 판 2(시드 520094920)는 [11,0,6,5,3,1,10,9,4]·회피 기동/가벼운 장비/응급 처치로 순서와 첫 카드가 모두 달랐다. 콘솔 오류 0 |
| 구역 9개에 15~20분 | **미충족, Jay의 결정으로 뒤로 미룸.** 정확한 자동 조작은 4.1분(걸어서 이동한 시간 포함), 사람처럼 조준하는 자동 조작은 4구역에서 전사. 사람의 시간은 Jay가 끝까지 한 판 한 결과 화면의 구역별 시간으로 맞춘다 |
| 적 20마리(섞임) 1920×1080에서 초당 60장 | Mac 실행 파일에서 평균 59.0장/초(화면 주사율 맞춤 켬), 맞춤을 끄면 311.9장/초, 가장 긴 프레임 14.5ms |
| 자동 검사 전부 통과, 콘솔 오류 0 | 212개 통과(최종 고침 뒤). 두 판 연속 확인과 9구역 확인(checks/run.cs, 고침 뒤 다시 돌림)에서 콘솔 오류 0, 오류 0 |
| 코드 검토 결함 정리 | 두 갈래 검토(내장 code-review high + 처음 보는 검토자 1명). 고칠 것 4개를 각각 재현 검사를 먼저 쓰고 고쳤다(아래). 미룬 작은 문제는 맨 아래에 있다 |

검토에서 나와 고친 것:

- 보급품 카드 화면이 뜨자마자 입력을 받아, 쏘던 클릭이나 무기를 바꾸려던 숫자 키가 원치 않는 카드를 골랐다 → 뜬 뒤 0.4초(실제 시간) 동안 키·클릭을 무시한다. 검사 Input_right_after_opening_is_ignored
- 판을 끝낸 뒤 날아온 점액에 죽으면 결과 화면이 사라지고 판이 다시 시작됐다 → 판을 끝내면 플레이어가 피해를 받지 않는다(Player.Invulnerable). 검사 Damage_after_the_run_is_complete_does_not_end_it
- 무기를 바꿨다가 바로 돌아오면 연사 간격이 처음부터 다시 시작돼, 산탄총·유탄 발사기를 3~4배 빨리 쏠 수 있었다 → 연사 간격을 무기마다 따로 둔다(WeaponSlot.FireGap, 연사 강화는 Cooldown.SetDuration으로 남은 시간을 지킨 채 길이만 바꾼다). 검사 Switching_back_does_not_skip_the_fire_gap, SetDuration_keeps_the_time_left
- 큰 생물의 내리찍기가 벽 너머와 2m 위 단의 플레이어도 맞혔다(30 피해) → 벽에 가리지 않고 높이 차가 1.5m 이하일 때만 예고하고, 맞히는 순간에도 다시 확인한다(돌진도 같다). 검사 Slam_needs_sight_too, Slam_does_not_hit_through_a_wall, Slam_does_not_hit_a_player_on_a_ledge_above

### 실행하며 도우미가 정한 것

각 줄은 "어디서 — 무엇을 정했는가 — 왜 — 틀렸다면 무슨 손해인가"다.

- Task 1 — 적(Enemy)에 밀려나는 정도(KnockbackScale)를 읽는 속성을 더했다(계획에 없음) — 밀려남 효과가 적의 수치 자산을 직접 보지 않게 — 틀렸다면 공개 속성 하나가 더 있을 뿐이다.
- Task 1 — 확인 스크립트의 떼 생물(EnemyCharger) 참조를 Enemy로 바꾸지 않고 두었다 — 그대로 동작하고, 그 스크립트들은 Task 7에서 웨이브 생성기를 없앨 때 함께 다시 썼다 — 틀렸다면 없다.
- Task 2 — 적마다 정하던 탄약 상자의 양을 무기마다(WeaponTuning.pickupAmount, 소총 8)로 옮겼다 — 무기가 셋이 되면 상자 하나가 무기마다 다른 양을 채워야 한다 — 틀렸다면 탄약 수지가 1단계와 달라질 수 있다(소총만 들었을 때는 같다).
- Task 4 — 유탄 발사 함수(Grenade.Launch)는 중력을 따로 받지 않고 무기 수치에서 읽으며, 플레이어 자신의 충돌체에 닿지 않도록 맞힐 대상 층(hitMask)을 받는다 — 틀렸다면 인자 순서만 다르다.
- Task 4 — 폭발 그림은 1단계의 파편 대신 반경만큼 부푸는 주황 공(ExplosionFlash)으로 했다 — 폭발 범위가 한눈에 보인다 — 틀렸다면 4단계 효과 작업에서 바꾼다.
- Task 5 — 모든 적의 길 찾기 반지름을 0.4로 같게 했다 — 구역마다 길 찾기 지도를 한 가지 크기로만 굽기 위해서 — 틀렸다면 큰 몸이 벽 모서리에 조금 파고들어 보인다.
- Task 5 — 점액 생물의 시간 비교에 0.0001초 여유를 두었다 — 0.1초씩 더할 때의 소수 오차로 한 프레임 늦거나 이르게 뱉는 것을 막는다 — 틀렸다면 0.0001초 차이.
- Task 5 — 적 프리팹을 만드는 빌더의 공통 부분을 함수 넷으로 묶었다 — 적 3종이 같은 40줄을 되풀이하지 않게 — 틀렸다면 없다(떼 생물 프리팹을 다시 만들어도 파일이 바뀌지 않음을 확인).
- Task 6 — 큰 생물은 예고를 시작한 순간의 방향으로 공격한다 — 예고 중에 옆이나 뒤로 돌아 피하는 틈을 주려고 — 틀렸다면 큰 생물이 너무 쉬워진다(그때는 예고 시간을 줄인다).
- Task 6 — 큰 생물은 체력 400·속도 2.6·밀려남 0.2, 탄약 상자 확률 0.8 — 단단한 적을 잡은 보상 — 틀렸다면 수치 하나.
- Task 7 — 계획의 "임시 흐름" 대신 판 진행(RunDirector)을 이 작업에서 한 구역짜리로 만들었다 — 버릴 임시 코드를 만들지 않으려고 — 틀렸다면 Task 8에서 고칠 곳이 조금 늘 뿐.
- Task 7 — 구역은 장면에 두지 않고 판을 시작할 때 프리팹에서 제자리에 만든다 — 길 찾기 지도는 켜지는 순간의 위치에 놓이므로 만든 뒤 옮기면 안 된다 — 틀렸다면 장면 편집 화면에서 구역을 볼 수 없다(빌더가 만든다).
- Task 7 — 문에 길 찾기 장애물을 쓰지 않고 길 찾기 지도를 문이 닫힌 모양으로 굽는다 — 적은 구역 밖으로 나갈 일이 없고, 문짝 충돌체가 플레이어를 막는다 — 틀렸다면 문이 열려도 적은 문틀을 지나지 못한다(지금 설계에서는 그래야 한다).
- Task 7 — 구역 시작 감지는 물리 트리거 대신 매 프레임 상자 안에 몸 가운데가 있는지 본다 — 순간 이동이나 대시에도 놓치지 않는다 — 틀렸다면 감지 상자 하나당 매 프레임 비교 한 번의 비용.
- Task 7 — 통로 끝을 막는 판(corridorCap)을 더했다(계획에 없음) — 다음 구역이 붙기 전에 열린 출구로 나가 떨어지지 않게. 다음 구역을 붙일 때 끈다.
- Task 7 — 1단계 방에 묶인 확인 스크립트 9개를 지웠다 — 1단계 방과 웨이브 생성기가 없어졌고, 같은 동작은 자동 검사가 지킨다. 오래 버티는 자동 조작은 Task 13의 run-bot이 대신한다 — 틀렸다면 그 확인을 새 장면에 맞춰 다시 써야 한다.
- Task 7 — 웨이브 생성기만 쓰던 규칙(WaveSchedule.EnemyCount)과 그 검사를 지웠다 — 구역 전투는 EncounterPlan을 쓴다 — 틀렸다면 없다.
- Task 8 — 계획의 '기둥 배치만 바꾼 구역 02·03' 대신 Task 11 표의 진짜 모양(03 기둥 숲, 10 넓은 광장)을 그 번호로 만들었다 — Task 11에서 다시 만들 일이 없다 — 틀렸다면 Task 11에서 두 모양을 고친다.
- Task 8 — 검사 '전사하면 새 순서로 다시 시작' 대신 '결과 화면을 클릭하면 새 판'을 넣었다 — 전사 → 다시 시작은 GameLoopTests가 이미 지키고, 새 순서는 장면을 다시 불러올 때 시계 값을 시드로 만든다(시드별 순서는 RunPlanTests) — 틀렸다면 시계 시드 부분은 자동 검사 없이 남는다(two-runs.cs로 확인).
- Task 8 — 첫 구역의 입구 문은 판을 시작할 때 닫는다(계획에 없음) — 입구 밖은 허공이라 뒤로 걸으면 떨어져 전사했다 — 틀렸다면 없다.
- Task 8 — 구역을 판 진행 오브젝트 아래에 만든다 — 판이 사라지면 구역도 함께 사라지고, 검사가 실패해도 구역이 남아 다음 검사의 길 찾기 지도를 흐리지 않는다. 앞 구역은 다음 구역에 들어간 뒤 0.5초(뒤 문이 닫히는 0.4초 뒤)에 없앤다.
- Task 8 — 다시 시작을 GameLoop.Restart() 한 곳으로 모았다 — 장면 다시 불러오기를 두 곳에 두지 않으려고. 결과가 뜬 뒤 1초 안의 클릭은 무시한다(쏘던 손가락).
- Task 8 — 9구역 확인 스크립트는 run.cs 하나로 두고, 세 번째 구역 캡처는 멈출 구역(stopAtDepth)을 바꾼 사본으로 한다.
- Task 8 — 화면 배치: 위 가운데에 구역 표시(구역 n / 9와 칸), 그 아래(-124)에 웨이브 판, 더 아래(-192)에 잠깐 보이는 안내. 칸은 정리한 구역 흰색, 지금 구역 주황, 남은 구역 흐리게.
- Task 9 — 퍼센트로 오르내리는 강화는 겹칠 때마다 곱하고(탄창 1.3ⁿ, 이동 1.1ⁿ, 근접 1.6ⁿ·1.3ⁿ, 재장전·충전 0.75ⁿ, 방탄 0.85ⁿ), 정해진 양(체력 25, 대시 1, 흡혈 2, 응급 30%, 청소부 20%p)은 더한다 — 계획의 '고속탄 2번 → 1.15²' 규칙을 모든 퍼센트 강화에 맞췄다 — 틀렸다면 2·3번째 중첩의 효과가 조금 다르다.
- Task 9 — 나머지 강화 7종에만 쓰는 부품은 Task 12로 미뤘다 — 효과 검사가 그 작업에 있다 — 틀렸다면 없다.
- Task 9 — 응급 처치와 '전사 뒤에는 카드가 뜨지 않음' 검사를 판 진행 검사(RunDirectorTests)에 넣고, 계획에 없던 강화 효과·카드 흐름 검사를 더했다. 이를 위해 읽기 전용 연사 속도(ShotsPerSecond)·이동 속도(MoveSpeed)를 드러냈다 — 시간을 재는 흔들리는 검사 대신.
- Task 9 — 카드가 뜬 프레임에 날아온 점액으로 전사하면 카드 화면을 강화 없이 닫는다 — 시간이 멈춘 채면 다시 시작하지 못한다 — 틀렸다면 카드가 한 프레임 보였다 사라진다.
- Task 9 — 마지막(9번째) 구역 뒤에는 카드 없이 바로 결과 — 보스가 생기는 3단계 전까지 고른 강화를 쓸 곳이 없다 — 틀렸다면 3단계에서 보스 앞에 카드를 넣는다.
- Task 9 — 화면 부품 함수(Rect, Box, Label)를 UiParts로 옮겨 보급품 화면과 함께 쓴다. 보급품 화면은 장면에 EventSystem이 없으면 만든다. 카드 화면이 닫힌 프레임의 숫자 키는 무기 바꾸기로 읽지 않고, 고른 클릭은 뗄 때까지 사격으로 치지 않는다. 고를 강화가 남지 않으면 카드 없이 출구를 연다.
- Task 9 — 도구 스크립트(recompile, run-tests, playcheck)가 맨 앞에서 에디터 재생이 끝나기를 기다리고(wait-idle.sh), 에디터 설정을 '재생이 끝난 뒤 컴파일'로 바꿨다 — 재생 중 컴파일로 Jay의 판이 망가진 일이 다시 나지 않게.
- Task 10 — 레이더의 노란 점은 아직 줍지 않은 모든 무기 상자를 보인다(다음 구역에 붙은 상자도 가장자리에 흐리게) — 다음 구역 쪽을 가리키는 길잡이가 된다. 두고 온 구역의 상자는 그 구역을 떠날 때 목록에서 뺀다 — 틀렸다면 다음 구역의 점이 일찍 보인다.
- Task 10 — 감도 안내를 '잠깐 보이는 안내'(ShowNotice) 하나로 합쳤다 — 같은 자리·같은 1.5초의 안내를 두 벌 두지 않으려고.
- Task 10 — 무기 상자 배치 검사를 판 진행 검사에 두었다. 유탄 발사기 구역(5~7)은 3구역짜리 검사 판에 없어 같은 코드 경로(깊이 → 무기)로만 지킨다.
- Task 11 — 모든 구역은 공통 틀(남쪽 가운데 입구, 북쪽 가운데 출구, 출구 뒤 6m 통로)을 쓰고, ㄴ자·고리·십자·둥근 방은 직사각형 안을 덩어리로 막아 만든다. 구덩이와 다리는 두꺼운 바닥 판으로 높낮이를 만든다 — 다음 구역을 붙이는 규칙이 모든 모양에 같다 — 틀렸다면 출구가 옆으로 난 모양을 만들 때 틀을 넓힌다.
- Task 11 — 둥지 입구의 비스듬한 모서리 조각은 12m 대신 10m — 12m면 방 밖으로 튀어나와 붙어 있는 앞·다음 구역 안쪽까지 닿는다.
- Task 12 — 처치 폭발은 프레임 끝에 모아서 터뜨리고, 처치 폭발로 죽은 적은 다시 폭발하지 않는다(연쇄 없음, 떼 전체가 한 번에 터지는 것을 막음). 피해 20은 고속탄의 배율을 받지 않는다 — 틀렸다면 연쇄를 허용하거나 배율을 곱한다.
- Task 12 — 회피 기동은 '피해를 받지 않는 조건'(IgnoreDamageWhen)으로 했다 — 대시를 시작한 바로 그 프레임부터 끝나는 순간까지 한 프레임의 늦음 없이 맞는다. 받는 피해 배율은 반올림(8.5 → 9).
- Task 12 — 근접 타격이 자기 자신을 고르지 않게 했다(계획에 없음) — 실제 플레이어는 층 설정으로 이미 빠져 있었지만 그 설정에 기대지 않게.
- Task 13 — 계획의 '자동 조작 9~13분이면 사람 15~20분' 환산은 쓰지 않는다 — 정확한 자동 조작은 출현 속도에 묶여 4분대에서 더 빨라지지 않고, 사람처럼 조준하는 자동 조작은 움직임이 단순해 4구역에서 죽어, 둘은 사람 시간의 양 끝일 뿐이다 — 틀렸다면 자동 조작을 더 사람처럼 만들어 다시 잰다.
- Task 13 — Jay의 "유탄 발사기까지 못 가겠다"에 적 출현 간격 0.3 → 0.7초, 떼 생물이 구역마다 빨라지는 정도 0.25 → 0.15로 쉽게 했다. 적 수는 그대로(길이 목표 때문).
- Task 13 — 15~20분 길이와 난이도 맞추기는 Jay의 결정으로 뒤로 미룬다 — 사람 플레이 기록이 아직 없다. 다음에 Jay가 끝까지 한 판 하면 결과 화면의 구역별 시간으로 맞춘다 — 틀렸다면 3단계 전에 한 번 더 잡는다.
- Final — 무기 바꾸기의 연사 간격 문제와 큰 생물의 벽 너머 내리찍기를 처음 보는 검토자는 '사소'로 매겼지만 '고칠 것'으로 올렸다 — 유탄 발사기를 3~4배 빨리 쏠 수 있고, 2m 위 단·벽 너머에서 30 피해를 받는다 — 틀렸다면 고친 비용만 든다.

### 미룬 작은 문제 (3단계 이후에 다시 본다)

- 구역에 들어선 직후(약 0.13초 안) 뒤로 대시하면 닫히는 입구 문 밑으로 빠져나가, 앞 구역이 사라질 때 떨어져 전사할 수 있다
- 둥지 입구(구역 12) 기둥의 충돌체가 원기둥 대신 알약 모양이라 바닥·꼭대기 근처에서 총알이 기둥을 지난다
- 처치 폭발을 유탄 처치와 함께 확인하는 검사가 없고, 폭발 알림을 받는 쪽에서 오류가 나면 같은 폭발이 매 프레임 되풀이될 수 있다
- 실제 구역 프리팹 점검(checks/zones.cs)이 자동 검사 묶음에 없다
- 출현 지점이 없는 구역은 적 없이 바로 정리된다(지금 12종은 모두 출현 지점 7~8)
- 폭발 공의 충돌체가 만들어진 프레임 동안 살아 있어 같은 프레임의 다른 폭발이나 조준에 걸릴 수 있다
- 끼임 복구로 없앤 적도 탄약 상자를 떨어뜨려, 닿을 수 없는 곳(바닥 아래, 벽 밖)에 상자가 생길 수 있다

### 다음으로 넘긴 일

- 난이도와 한 판 길이(15~20분): Jay가 끝까지 한 판 한 결과 화면의 구역별 시간으로 맞춘다
- 적의 생김새(회색 모양 → 모델): 4단계
