# 6단계 1묶음: 바로 느껴지는 손질 — 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 아이 의견 중 재료 없이 바로 할 수 있는 넷 — 재장전 알림, 화면 밝기와 빛나는 눈, 소리 균형, 더블 점프 — 을 넣고 앱을 새로 만든다.

**Architecture:** 지금 구조에 작은 것을 더한다. 화면 표시는 `Hud`, 설정 값은 `GameSettings`(PlayerPrefs), 소리 크기는 `SoundBank` 자산(`AudioBuilder`가 채움), 움직임은 `PlayerMotor`. 화면 밝기는 코드로 만든 전역 Volume 하나가 밝기 보정(postExposure)만 덮어쓴다(장면의 분위기 Volume 자산은 건드리지 않는다).

**Tech Stack:** Unity 6000.7.0f1, URP 17.7, C#, uGUI + TextMesh Pro, Unity Test Framework, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-16-stage6-kid-feedback-design.md` (항목 1, 2, 5, 10)

**갈래:** `stage6-kid-feedback`(main 위). 실행은 도우미가 직접(인라인).

## Global Constraints

- Unity 6000.7.0f1, URP. Jay의 Mac(Apple M5 MacBook Air). 적 20마리·보스전 초당 60장.
- 화면 글자(설계에서 Jay가 정함): `R 재장전`, `화면 밝기`. 그 밖의 새 이름이 화면에 필요하면 후보를 보여 Jay가 고른다.
- 수치(설계): 재장전 알림은 탄창이 탄창 크기의 1/4 이하일 때. 화면 밝기 0~100%, 기본 50% = 밝기 보정 +0.8단계(0% +0.3, 100% +1.6). 소총 0.35, 산탄총 0.55, 유탄 발사기 0.5, 적이 죽는 소리 1.0·40m. 두 번째 점프 1.0m.
- 정적 값은 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`으로 재생마다 되돌린다.
- 검사는 Jay의 저장 파일·PlayerPrefs에 쓰지 않는다(검사용 접두사 `"Test."`). 재생 확인은 `AgentScripts/playcheck.sh`로만.
- 고친 뒤 `AgentScripts/recompile.sh` 먼저(Jay가 재생 중이면 `wait-idle.sh`가 기다린다). 글꼴 자산 둘은 커밋에서 뺀다.
- Task마다 커밋하고 바로 push. 커밋 끝줄 `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`. main 합치기는 Jay가 요청할 때만.
- 알려진 흔들림: 전체 검사에서 첫 입력 검사가 `ArgumentNullException(statePtr)`로 가끔 실패한다. 실패가 그것 하나면 다시 돌린다.

## Review Focus

1. 여분 탄이 0일 때(재장전할 수 없음) `R 재장전`이 뜨면 안 된다. (Task 1 `Hint_hides_without_reserve`)
2. 대시 중·대시 직후 공중에서 Space → 더블 점프가 한 번만 되고, 땅에 닿지 않은 채 다시 되면 안 된다. (Task 2 `Air_jump_works_once_until_landing`)
3. 걸어서 턱에서 떨어진 뒤(첫 점프 없이) 공중에서 Space → 한 번 뛸 수 있다(공중 점프 1번). (Task 2 `Falling_off_a_ledge_still_allows_one_air_jump`)
4. 화면 밝기를 0%로 두고 다시 켜면 0%로 남는다(없는 값으로 읽혀 50%가 되면 안 됨). (Task 4 `Zero_brightness_is_kept`)
5. 장면이 바뀌어도(수송선 ↔ 판) 화면 밝기가 유지되고, 밝기 Volume이 두 개 생기지 않는다. (Task 4 `Brightness_volume_is_single_and_survives_reapply`)

## 공통 명령

```bash
cd /Users/jay/workspace/nestfall/Colony
bash AgentScripts/recompile.sh
bash AgentScripts/run-tests.sh all        # 끝줄: tests: total=N passed=N failed=0
bash AgentScripts/playcheck.sh AgentScripts/checks/<파일>.cs [초] [캡처.png]
```

---

### Task 1: 재장전 알림

**Files:**
- Modify: `Colony/Assets/Game/Core/WeaponAmmo.cs`, `Colony/Assets/Game/Runtime/Ui/Hud.cs`
- Test: `Colony/Assets/Tests/EditMode/WeaponAmmoTests.cs`, `Colony/Assets/Tests/PlayMode/HudTests.cs`

**Interfaces:**
- Produces: `WeaponAmmo.IsLow` — `Loaded * 4 <= MagazineSize`. `Hud.ReloadHintVisible`(bool), `Hud.ReloadHintText`(= `"R 재장전"`). 알림은 `IsLow && Reserve > 0 && !IsReloading`일 때만 보이고, 탄약 숫자(오른쪽 아래) 바로 아래에 놓는다.

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// EditMode WeaponAmmoTests
[Test] public void Low_means_a_quarter_or_less() {
    var ammo = new WeaponAmmo(24, 96, 192);
    for (int i = 0; i < 17; i++) ammo.TryConsume();   // 7발 남음
    Assert.IsFalse(ammo.IsLow);
    ammo.TryConsume();                                 // 6발 = 1/4
    Assert.IsTrue(ammo.IsLow); }
// PlayMode HudTests (이 파일의 조립과 탄을 쓰는 방법을 따른다)
Hint_shows_when_the_magazine_is_low      // 탄창을 1/4 이하로 → 한 프레임 뒤 ReloadHintVisible, ReloadHintText == "R 재장전"
Hint_hides_while_reloading_and_when_full // RequestReload → 다음 프레임 !ReloadHintVisible; 재장전이 끝난 뒤에도 !ReloadHintVisible
Hint_hides_without_reserve               // 여분 0, 탄창 1/4 이하 → !ReloadHintVisible
```

- [x] **Step 2: 실패 확인** — `recompile.sh` → 컴파일 오류(없는 이름). 뼈대 뒤 위 검사 FAIL.
- [x] **Step 3: 구현** — `IsLow`, Hud에 글자 하나(재장전 중 글자와 겹치지 않는 자리).
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"탄이 적으면 'R 재장전' 알림"`

---

### Task 2: 더블 점프

**Files:**
- Modify: `Colony/Assets/Game/Runtime/Tuning/PlayerTuning.cs`, `Colony/Assets/Game/Runtime/Player/PlayerMotor.cs`, `Colony/Assets/Game/Runtime/Audio/SoundHooks.cs`
- Test: `Colony/Assets/Tests/PlayMode/PlayerMotorTests.cs`(조립은 `PlayerMotorFixture`)

**Interfaces:**
- Produces: `PlayerTuning.airJumps = 1`, `PlayerTuning.airJumpHeight = 1.0f`. `PlayerMotor.AirJumpsLeft`(int), `event Action AirJumped`. 규칙: 공중(`!isGrounded`)에서 점프를 요청하면 남은 공중 점프가 있을 때 위 속도를 `sqrt(2 · airJumpHeight · -gravity)`로 **바꾼다**(떨어지던 속도를 지움). 땅에 닿으면 `airJumps`로 다시 찬다. 대시 중의 점프 요청은 지금처럼 버려진다.
- `SoundHooks`: `AirJumped`에 발밑(플레이어 위치)에서 `Effects.Play(EffectKind.Spark, 발밑, Vector3.down)`과 `SoundBoard.Play2D(SoundCue.Dash)`.

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
Air_jump_rises_again                  // 점프 → 떨어지기 시작할 때(y 속도 < 0) RequestJump → 몇 프레임 뒤 높이가 그때보다 0.5m 넘게 오름, AirJumped 1번
Air_jump_works_once_until_landing     // 공중에서 RequestJump 두 번(사이에 0.1초) → AirJumped 1번, AirJumpsLeft 0; 땅에 닿은 뒤 AirJumpsLeft 1
Falling_off_a_ledge_still_allows_one_air_jump  // 발판 끝에서 걸어 떨어짐(점프 없이) → 공중에서 RequestJump → AirJumped 1번
Ground_jump_does_not_use_the_air_jump // 땅에서 RequestJump → 다음 프레임 AirJumpsLeft 1
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 위 검사 FAIL.
- [x] **Step 3: 구현**
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"더블 점프(공중에서 한 번 더, 1.0m)"`

---

### Task 3: 소리 균형

**Files:**
- Modify: `Colony/Assets/Game/Runtime/Audio/SoundBank.cs`, `Colony/Assets/Game/Runtime/Audio/SoundBoard.cs`, `Colony/AgentScripts/AudioBuilder.cs`, `Colony/Assets/Game/Audio/SoundBank.asset`(빌더로)
- Test: `Colony/Assets/Tests/PlayMode/SoundTests.cs`

**Interfaces:**
- Produces: `SoundEntry.maxDistance = 30f`(소리가 0이 되는 거리). `SoundBoard`가 3D 소리를 낼 때 `source.maxDistance = entry.maxDistance`. `AudioBuilder`의 표: RifleShot 0.35, ShotgunShot 0.55, LauncherShot 0.5, EnemyDie 1.0과 maxDistance 40(다른 소리는 30).

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
Far_distance_follows_the_entry   // 은행의 EnemyDie.maxDistance = 40, EnemyHurt는 기본값 → Play(EnemyDie, 위치) 뒤 그 소리를 내는 AudioSource.maxDistance 40; Play(EnemyHurt, 위치)는 30
```

- [x] **Step 2: 실패 확인** — 뼈대(필드만) 뒤 FAIL.
- [x] **Step 3: 구현** — 표를 고치고 `unity command script run --file AgentScripts/AudioBuilder.cs --entry AudioBuilder.BuildBank --project-path "$PWD"`.
- [x] **Step 4: 확인** — `grep -A8 "cue: <EnemyDie의 번호>" Assets/Game/Audio/SoundBank.asset` 대신 eval로 읽는다: `SoundBank`의 RifleShot 0.35, ShotgunShot 0.55, LauncherShot 0.5, EnemyDie 1.0/40. `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/loop.cs 400` → 소리 사건 줄이 지금과 같은 종류로 나오고 `consoleErrors":0`.
- [x] **Step 5: 커밋·push** — `"소리 균형: 총소리 줄이고 적이 죽는 소리 키움"`

---

### Task 4: 화면 밝기

**Files:**
- Create: `Colony/Assets/Game/Runtime/Art/ScreenBrightness.cs`
- Modify: `Colony/Assets/Game/Runtime/Flow/GameSettings.cs`, `Colony/Assets/Game/Runtime/Ui/SettingsScreen.cs`, `Colony/Assets/Game/Runtime/Flow/RunDirector.cs`(Start에서 `GameSettings.Default.Apply()`)
- Test: `Colony/Assets/Tests/PlayMode/GameSettingsTests.cs`, `SettingsScreenTests.cs`, `Colony/Assets/Tests/PlayMode/ScreenBrightnessTests.cs`(새)

**Interfaces:**
- Produces:
  - `ScreenBrightness.Apply(float exposure)` — 처음 부를 때 `DontDestroyOnLoad` 오브젝트에 전역 Volume(priority 10)과 코드로 만든 프로필(ColorAdjustments의 postExposure만 덮어씀)을 만들고, 그 뒤에는 값만 바꾼다. `ScreenBrightness.Exposure`(지금 값, 만든 적 없으면 null 대신 `float.NaN`), `ScreenBrightness.VolumeCount`(검사용: 만든 Volume 수), `ResetOnPlay()`(SubsystemRegistration: 만든 것을 지우고 비움).
  - `GameSettings.BrightnessPercent { get; set; }` — 0~1, 기본 0.5, 키 `prefix + "Brightness"`. set이면 저장하고 `ScreenBrightness.Apply(ExposureFor(value))`. `GameSettings.ExposureFor(float percent)` — 0 → 0.3, 0.5 → 0.8, 1 → 1.6(두 구간 직선). `Apply()`가 밝기도 넣는다. `DeleteAll()`이 이 키도 지운다.
  - `SettingsScreen`: `화면 밝기` 막대(마우스 감도 아래, 화면 위), `float BrightnessValue`, `void SetBrightness(float)`. 오른쪽에 `{0}%`.
- 장면의 분위기 Volume 자산(`RunVolume.asset`, +0.5)은 그대로 둔다 — 위 Volume이 우선순위로 덮어쓴다.

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// GameSettingsTests
Default_brightness_is_half            // new GameSettings(Prefix).BrightnessPercent == 0.5
Zero_brightness_is_kept               // 0으로 → 새 GameSettings에서 0
Exposure_follows_the_design           // ExposureFor(0) 0.3, (0.5) 0.8, (1) 1.6, (0.25) 0.55, (0.75) 1.2 (오차 0.001)
Brightness_reaches_the_screen         // BrightnessPercent = 1 → ScreenBrightness.Exposure 1.6
// ScreenBrightnessTests (TearDown: ScreenBrightness.ResetOnPlay())
Apply_makes_a_global_volume_with_the_exposure   // Apply(0.8) → 전역 Volume 하나, ColorAdjustments.postExposure.value 0.8, overrideState true
Brightness_volume_is_single_and_survives_reapply // Apply(0.8); Apply(1.2) → VolumeCount 1, Exposure 1.2
// SettingsScreenTests
Brightness_slider_saves_and_applies   // Show 뒤 BrightnessValue 0.5; SetBrightness(0.8) → settings.BrightnessPercent 0.8, ScreenBrightness.Exposure == GameSettings.ExposureFor(0.8)
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — 설정 판의 높이와 버튼 자리를 막대 한 줄만큼 늘린다.
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/menus-settings.cs 60 <스크래치>/settings.png` → 캡처에 `화면 밝기` 막대가 잘림·겹침 없이 보인다. 판 장면에서 밝기 0%·50%·100% 캡처 세 장을 찍어(확인 스크립트 `checks/brightness.cs`: 판을 시작해 첫 구역 안에서 `GameSettings`를 임시 접두사로 바꿔 값을 넣고 찍는다) 50%가 지금보다 조금 밝고 분위기가 남아 있는지 본다.
- [x] **Step 5: 커밋·push** — `"설정에 화면 밝기(기본을 조금 밝게)"`

---

### Task 5: 적의 빛나는 눈

**Files:**
- Modify: `Colony/AgentScripts/ArenaBuilder.cs`(적 4종 프리팹 빌더), 프리팹 `Colony/Assets/Game/Prefabs/`의 적 넷(빌더로)
- Create: `Colony/AgentScripts/checks/eyes.cs`
- Test: `Colony/AgentScripts/checks/zones.cs`의 기존 출력(조명 수가 늘지 않음)

**Interfaces:**
- Produces: `ArenaBuilder`의 도우미 `Eyes(Transform root, Vector3 center, float spacing, float size, Color color)` — 머리 앞쪽(+Z)에 작은 구 둘. 충돌체 없음, 그림자 없음, 조명 없음, 빛나는 Unlit 재질(HDR 색 — 빛 번짐에 걸리게). 맞았을 때 번쩍이는 대상(HitFlash)에는 넣지 않는다.
- 색(방의 붉은 비상등·청록·보라 둥지 빛과 구별): 떼 생물 밝은 노랑 `(1, 0.9, 0.3)`, 점액 생물 연두 `(0.6, 1, 0.2)`, 큰 것 주황 `(1, 0.6, 0.1)`, 보스 흰색 `(1, 1, 1)`. 세기는 캡처를 보고 맞춘다.

- [x] **Step 1: 확인 스크립트 쓰기** — `checks/eyes.cs`: 판 장면에서 적 프리팹 넷(명단과 보스 프리팹)의 자식 중 이름이 `Eye`로 시작하는 것의 수와 충돌체·조명 수를 출력(`charger eyes 2, colliders 0, lights 0` …).
- [x] **Step 2: 실패 확인** — 지금은 `eyes 0`.
- [x] **Step 3: 구현과 프리팹 갱신** — 적 프리팹 빌더 넷을 다시 돌린다(`BuildChargerPrefab`, `BuildSpitterPrefab`, `BuildBrutePrefab`, `BuildBossPrefab`). 다시 만든 프리팹의 수치 연결(명단, 소리, 체력 막대)이 그대로인지 `git diff --stat`과 검사로 본다.
- [x] **Step 4: 확인** — `eyes.cs` → 넷 모두 `eyes 2, colliders 0, lights 0`. 어두운 구역(둥지 분위기)에서 10~20m 거리의 적이 눈으로 보이는 캡처 한 장(`checks/brightness.cs`를 써서 적이 있는 장면). `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/zones.cs`의 구역당 조명 수가 전과 같다.
- [x] **Step 5: 커밋·push** — `"적에게 빛나는 눈"`

---

## 끝내기 전 전체 확인

- [x] `run-tests.sh all` → `failed=0`
- [x] `playcheck.sh`로 `menus.cs`, `ship.cs`, `loop.cs`, `boss.cs` → 기대 출력, `consoleErrors":0`
- [x] 성능: `BenchBuild.Build` 뒤 `bench.sh`와 `bench.sh -bench-boss` → 둘 다 초당 59 안팎(vSync, 세 번 중 둘 이상 59.0 이상)
- [x] 브랜치 검토(새 리뷰어, 위 Review Focus를 넘김). Critical·Important는 실패하는 검사부터 써서 고친다
- [x] `ReleaseBuild.Build`로 앱을 새로 만든다(`lipo -archs` → `x86_64 arm64`)
- [x] 이 계획 끝에 "1묶음을 마치며": 정한 것, 미룬 작은 문제, Jay(와 아이)가 해 볼 것

## 1묶음을 마치며 (2026-12-16)

### 결과

- 탄창이 1/4 이하로 남고 여분 탄이 있으면 탄약 숫자 아래에 `R 재장전`이 뜬다.
- 공중에서 Space를 한 번 더 누르면 더블 점프(1.0m, 발밑 불꽃과 추진 소리). 땅에 닿으면 다시 찬다.
- 총소리를 줄이고(소총 0.35, 산탄총 0.55, 유탄 발사기 0.5) 적이 죽는 소리를 키웠다(1.0, 40m까지).
- 설정에 `화면 밝기` 막대(기본 50% = 전보다 조금 밝음). 수송선과 판 모두에 적용된다.
- 적 넷에 빛나는 눈(떼 노랑, 점액 연두, 큰 것 주황, 보스 흰색). 어두운 방 15~20m에서 몸은 묻혀도 눈은 보인다.
- 확인: 자동 검사 410개 통과, 실제 장면 확인(메뉴·수송선·보스·판 전체와 엔딩) 통과, 콘솔 오류 0, 적 20마리·보스전 초당 59.0장, 새 리뷰어의 검토를 거쳐 중요한 문제 하나를 고침. 앱을 새로 만들었다(`Colony/Builds/Nestfall/Nestfall.app`).

### 실행하며 정한 것

- 더블 점프의 소리와 불꽃은 새 재료 없이 대시 소리와 불꽃 효과를 같이 쓴다.
- 대시 중에 누른 점프는 버린다(검토에서 찾음: 대시 뒤 바닥에서 공중 점프로 쓰여 그다음 더블 점프가 안 됐다). 오르는 중에 공중 점프를 써도 속도를 깎지 않는다.
- 화면 밝기는 수송선에도 적용된다. 수송선은 전에 밝기 보정이 없었으므로 기본값에서 전보다 눈에 띄게 밝다(단말기가 보인다).
- 검사 어셈블리가 URP를 참조하지 않아, 밝기 검사는 `ScreenBrightness`가 알려 주는 값으로 보고 화면은 같은 장면을 네 값으로 찍어 확인했다. 이를 위해 `playcheck.sh`에 같은 장면을 값만 바꿔 더 찍는 기능(`PLAYCHECK_EXTRA`)을 더했다.
- 눈은 첫 캡처에서 작고 색이 하얗게 날아가, 키우고 밝기 배수를 3 → 1.8로 낮췄다.
- 안내 글 화면 검사가 처음 그리는 프레임이 길 때 가끔 실패해, 미리 한 번 띄워 준비하게 고쳤다.

### 미룬 작은 문제

- 전사 화면에서도 `R 재장전`이 남을 수 있다(탄이 적은 채로 죽었을 때).
- `ScreenBrightness`: 재생 중이 아닐 때 부르면 장면에 오브젝트가 남을 수 있다(지금은 부르는 곳이 없다). 밝기 Volume이 장면을 넘어 남는지를 검사로 못 박지 않았다(코드로는 남는다).
- 턱이나 울퉁불퉁한 곳에서 "땅에 닿음"이 한 프레임 깜빡이면 그때 누른 Space가 공중 점프로 쓰일 수 있다.
- 올라설 수 있는 높이가 2.2m로 늘어 엄폐물 위에서 땅의 적을 피할 수 있다(난이도는 판 기록을 볼 때 함께 본다).

### Jay(와 아이)가 해 볼 것

1. 앱을 켜서 탄을 쏘다 `R 재장전`이 뜨는지, R로 재장전되는지.
2. 공중에서 Space를 한 번 더 — 더블 점프.
3. 적을 잡을 때 죽는 소리가 들리는지. 총소리가 너무 작아졌으면 알려 주기.
4. 화면이 적당히 밝은지. 설정(Esc → 설정)의 `화면 밝기`로 바꿔 보기. 수송선이 너무 밝으면 알려 주기.
5. 어두운 곳에서 적의 눈이 보이는지.
