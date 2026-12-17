# 6단계 2묶음: 싸움 추가 — 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 아이 의견 중 조준 모드(오른쪽 버튼), 수류탄(G), 칼(4번 키)과 눈에 보이는 주먹(F)을 넣고, 조작법 화면을 갱신하고 앱을 새로 만든다.

**Architecture:** 입력은 `PlayerControls`에 키를 더하고 `Player.Update`가 지금처럼 나눠 준다. 조준은 `Player`가 상태를 정해 시야(`ViewKick`), 감도(`PlayerLook`), 걷는 속도(`PlayerMotor`), 총 위치(`WeaponViews`), 산탄 퍼짐(`PlayerWeapon`)에 알린다. 수류탄은 `PlayerWeapon`이 개수를 세고 유탄(`Grenade`)을 던진다. 칼은 총 칸 목록(`Slots`) 밖의 다섯 번째 칸(`WeaponKind.Melee`)으로 두어 탄약·줍기 규칙을 건드리지 않는다. 주먹과 칼의 움직임은 코드로 만든다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.7, C#, Input System, uGUI + TextMesh Pro, glTFast(.glb), Unity Test Framework, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-16-stage6-kid-feedback-design.md` (항목 6, 7, 8과 "조작법 화면")

**갈래:** `stage6-kid-feedback`. 실행은 도우미가 직접(인라인).

## Global Constraints

- Unity 6000.7.0f1, URP. Jay의 Mac. 적 20마리·보스전 초당 60장.
- 화면 글자(설계에서 Jay가 정함): `수류탄 2`(탄약 옆, 0개면 흐리게), 무기 이름 `칼`, 조작법의 `조준 — 오른쪽 클릭`, `수류탄 — G`, `칼 — 4`. 그 밖의 새 이름은 후보를 보여 Jay가 고른다.
- 수치(설계): 조준 시야 80 → 50도(0.15초쯤), 감도 0.6배, 걷기 0.7배(대시 그대로), 산탄총 퍼짐 절반. 수류탄 시작 2·최대 4·구역 정리마다 1, 닿으면 터짐, 피해 90·반경 3.5m. 칼 피해 60, 0.35초마다, 눈앞 2.4m 안의 적 모두, 탄약·재장전 없음. 주먹은 지금 근접 공격(2.2m, 40, 0.6초) 그대로에 모습만.
- 재료(Jay가 고름, 2026-12-16): 칼 = 3dmodelscc0 "Combat Knife"(CC0, `scratchpad/assetresearch/dl_knifeglb/Combat_Knife.glb`), 주먹 = para "fps arms (rigged only)"(CC0, OpenGameArt)에 어두운 전투복 색. 칼 소리 = Kenney RPG Audio `knifeSlice`(CC0), 던지는 소리 = OpenGameArt "Swishes Sound Pack"(CC0). 출처는 제작진 장(`Core/Credits.cs`)에 넣는다.
- 정적 값은 SubsystemRegistration에서 되돌린다. 검사는 Jay의 저장 파일·PlayerPrefs에 쓰지 않는다. 재생 확인은 `playcheck.sh`로만.
- 고친 뒤 `recompile.sh` 먼저. 글꼴 자산 둘은 커밋에서 뺀다. Task마다 커밋·push. 커밋 끝줄 `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`.

## Review Focus

1. 보급품 카드 화면(1·2·3 키, R)·멈춤 메뉴·설정이 떠 있는 동안 G·4·오른쪽 버튼·F가 수류탄을 던지거나 무기를 바꾸면 안 된다. (Task 2 `Keys_do_nothing_while_a_menu_is_open`)
2. 조준한 채로 재장전·무기 바꾸기·칼 꺼내기·메뉴 열기를 하면 조준이 풀리고, 시야·감도·속도가 평소로 돌아온다(느린 채로 남지 않는다). (Task 1 `Aim_ends_when_reloading_or_in_a_menu`)
3. 수류탄 0개에서 G → 아무 일도 없다. 4개에서 구역을 정리해도 4개를 넘지 않는다. (Task 2 `Throw_needs_a_grenade`, `Grenades_cap_at_the_maximum`)
4. 칼을 든 채 탄약 상자를 줍거나 무기 상자를 열어도 총 칸·탄약이 꼬이지 않고, 칼은 무기 상자로 "새 무기"가 되지 않는다. (Task 3 `Knife_stays_out_of_the_gun_slots`)
5. 칼을 든 채 판이 끝나도(전사·승리·포기) 판 기록(`runs.log`)과 엔딩이 지금처럼 나온다. (Task 3 `Run_log_lists_guns_only`)

---

### Task 1: 조준 모드

**Files:**
- Modify: `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Player/PlayerLook.cs`, `Runtime/Player/PlayerMotor.cs`, `Runtime/Player/PlayerWeapon.cs`, `Runtime/Feel/ViewKick.cs`, `Runtime/Art/WeaponViews.cs`, `Runtime/Tuning/FeelTuning.cs` (모두 `Colony/Assets/Game/` 아래)
- Test: `Colony/Assets/Tests/PlayMode/AimTests.cs`(새, `InputTestFixture`)

**Interfaces:**
- Produces:
  - `PlayerControls.AimHeld`(`<Mouse>/rightButton`), `BindingPaths`에 포함
  - `FeelTuning`: `aimFov = 50f`, `aimSeconds = 0.15f`, `aimSensitivityScale = 0.6f`, `aimMoveScale = 0.7f`, `aimSpreadScale = 0.5f`
  - `Player.IsAiming` — 총을 쓰고(`Armed`), 조작이 켜져 있고, 오른쪽 버튼을 누르고 있고, `Weapon.CanAim`일 때 true. 매 프레임 아래에 알린다
  - `PlayerWeapon.CanAim` — 재장전 중이 아니고 든 것이 근접 무기가 아니다. `PlayerWeapon.Aiming { get; set; }`, `PlayerWeapon.SpreadDegrees` — 지금 무기의 퍼짐(조준 중이면 `AimSpreadScale` 배, `PlayerWeapon.AimSpreadScale { get; set; } = 0.5f`)
  - `PlayerLook.SensitivityScale { get; set; } = 1f`(시선에만 곱함, 저장되는 감도는 그대로)
  - `PlayerMotor.SpeedScale { get; set; } = 1f`(걷기에만 곱함, 대시 속도는 그대로)
  - `ViewKick.SetAim(bool aiming)` — 목표 시야를 `aimFov`로(대시 시야 넓힘과 함께 동작), `aimSeconds`에 걸쳐 바뀜
  - `WeaponViews.SetAiming(bool)` — 총을 화면 가운데 아래로(부드럽게), 풀리면 제자리

- [x] **Step 1: 실패하는 검사 쓰기** — `TestRig.MakePlayer(..., withMuzzle: true, withViews: true)`와 마우스·키보드 장치

```csharp
Right_button_zooms_and_slows       // 오른쪽 버튼을 누르고 0.4초 → IsAiming, 카메라 시야 50(오차 0.5), Look.SensitivityScale 0.6, Motor.SpeedScale 0.7; 떼고 0.4초 → 시야 80, 둘 다 1
Aim_ends_when_reloading_or_in_a_menu // 조준 중 탄을 조금 쓰고 RequestReload → 다음 프레임 !IsAiming, SpeedScale 1; 재장전이 끝나면(버튼을 계속 누른 채) 다시 IsAiming; SetMenuOpen(true) → !IsAiming, SensitivityScale 1
Aiming_halves_the_shotgun_spread   // 퍼짐 6도 무기를 들고 Aiming = true → Weapon.SpreadDegrees 3; false → 6
Dash_speed_ignores_the_aim_slowdown // SpeedScale 0.7에서 대시 한 번의 이동 거리가 SpeedScale 1일 때와 같다(오차 5%)
Controls_page_keys_are_the_real_bindings(기존 검사에 "<Mouse>/rightButton" 추가)
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현**
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. 캡처 두 장(평소, 조준): `playcheck.sh AgentScripts/checks/brightness.cs`에 `PLAYCHECK_EXTRA`로 `ViewKick.SetAim(true)`와 `WeaponViews.SetAiming(true)`를 넣어 찍고, 총이 가운데 아래에 오고 적이 커 보이는지 본다.
- [x] **Step 5: 커밋·push** — `"조준 모드(오른쪽 버튼을 누르는 동안)"`

---

### Task 2: 수류탄

**Files:**
- Modify: `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Player/PlayerWeapon.cs`, `Runtime/Tuning/PlayerTuning.cs`, `Runtime/Flow/RunDirector.cs`, `Runtime/Ui/Hud.cs`, `Runtime/Audio/SoundCue.cs`, `Runtime/Audio/SoundHooks.cs`, `Colony/AgentScripts/ArenaBuilder.cs`(수류탄 수치 자산·플레이어 프리팹 연결), `Colony/AgentScripts/AudioBuilder.cs`
- Create: `Colony/Assets/Game/Tuning/HandGrenade.asset`(빌더로), `Colony/Assets/Game/Audio/Sfx/Throw/*.wav`
- Test: `Colony/Assets/Tests/PlayMode/GrenadeThrowTests.cs`(새), `HudTests.cs`, `RunDirectorTests.cs`

**Interfaces:**
- Produces:
  - `PlayerControls.GrenadePressed`(`<Keyboard>/g`)
  - `PlayerTuning`: `grenadeStart = 2`, `grenadeMax = 4`, `grenadeThrowSpeed = 14f`, `grenadeThrowLift = 3f`(위로 더하는 속도)
  - `PlayerWeapon`: 직렬화 `WeaponTuning handGrenade`(폭발 수치·유탄 프리팹; 없으면 던지지 않는다), `int Grenades`, `int GrenadeMax`, `bool ThrowGrenade()`(1개 쓰고 눈에서 `forward * speed + up * lift`로 던짐, 없으면 false), `int AddGrenades(int count)`(최대를 넘지 않게, 실제로 더한 수), `event Action GrenadeThrown`. `Init`에서 `Grenades = grenadeStart`
  - `Player.Update`: 총을 쓰고 조작이 켜져 있을 때 `GrenadePressed`면 `Weapon.ThrowGrenade()`
  - `RunDirector`: 구역을 정리할 때 `player.Weapon.AddGrenades(1)`
  - `Hud.GrenadeText` — `"수류탄 {0}"`, 0이면 흐린 색(`Hud.GrenadeDimmed`)
  - `SoundCue.Throw`(끝에 더함) — `GrenadeThrown`에 `Play2D`
  - `HandGrenade.asset`: 유탄 발사기 자산의 폭발 반경 3.5·피해 90·중력·유탄 프리팹을 그대로, `displayName "수류탄"`

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// GrenadeThrowTests (InputTestFixture)
Starts_with_two_grenades            // Init 뒤 Grenades 2, GrenadeMax 4
G_throws_one_and_it_explodes        // G → Grenades 1, GrenadeThrown 1번, 장면에 Grenade 하나; 5m 앞 벽에 닿으면 그 옆의 Damageable이 피해를 입는다
Throw_needs_a_grenade               // Grenades 0에서 G → 던진 것 없음, GrenadeThrown 0번
Grenades_cap_at_the_maximum         // AddGrenades(5) → 2를 더하고 Grenades 4
Keys_do_nothing_while_a_menu_is_open // SetMenuOpen(true) 뒤 G, 4, 오른쪽 버튼 → Grenades 그대로, !IsAiming (4는 Task 3에서 검사에 더한다)
// HudTests
Grenade_count_shows_and_dims_at_zero // "수류탄 2"; 두 번 던진 뒤 "수류탄 0", GrenadeDimmed
// RunDirectorTests
Clearing_a_zone_adds_a_grenade      // 한 개 던진 뒤 구역 정리 → Grenades 2
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — 소리 파일을 `Audio/Sfx/Throw/`에 넣고 `AudioBuilder.BuildBank`, 수류탄 자산을 만들고 플레이어 프리팹에 연결(`ArenaBuilder`의 플레이어 빌더에 더하고, 지금 프리팹에는 연결만 하는 작은 진입점 `ArenaBuilder.WireStage6`).
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/loop.cs 400` → 엔딩까지, `consoleErrors":0`.
- [x] **Step 5: 커밋·push** — `"수류탄(G 키, 시작 2·최대 4·구역마다 1)"`

---

### Task 3: 칼

**Files:**
- Modify: `Runtime/Tuning/WeaponTuning.cs`(`WeaponKind.Melee`), `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Player/PlayerWeapon.cs`, `Runtime/Art/WeaponViews.cs`, `Runtime/Ui/Hud.cs`, `Runtime/Audio/SoundCue.cs`, `Runtime/Audio/SoundHooks.cs`, `Colony/AgentScripts/ArenaBuilder.cs`, `Colony/AgentScripts/AssetImport.cs`, `Colony/AgentScripts/AudioBuilder.cs`
- Create: `Colony/Assets/Game/Art/Models/Weapons/CombatKnife/`(모델), `Colony/Assets/Game/Tuning/Knife.asset`, `Colony/Assets/Game/Prefabs/Views/KnifeView.prefab`, `Colony/Assets/Game/Audio/Sfx/KnifeSlash/*.ogg`
- Test: `Colony/Assets/Tests/PlayMode/KnifeTests.cs`(새), `HudTests.cs`, `RunDirectorTests.cs`, `WeaponViewsTests.cs`

**Interfaces:**
- Produces:
  - `WeaponKind.Melee`. `Knife.asset`: `displayName "칼"`, `kind Melee`, `damage 60`, `shotsPerSecond 1/0.35`, `range 2.4`, `viewModel KnifeView`
  - `PlayerWeapon`: 직렬화 `WeaponTuning knife`, `bool KnifeOut`, `void EquipKnife()`(이미 들었거나 `knife`가 없으면 무시, 재장전 취소, `SwitchSeconds` 동안 못 벰, `Equipped` 알림), `Equip(int)`은 칼을 넣고 그 총으로(같은 칸이어도 칼을 들고 있었으면 바꾼다), `Current`는 칼을 들면 칼 칸, `Slots`는 총만. `event Action Slashed`
  - 칼을 든 동안: 사격 버튼을 누르고 있으면 0.35초마다 벤다 — 눈앞 구(중심 `forward * range/2`, 반지름 `range/2`, 근접 거리 강화 적용) 안의 살아 있는 대상 모두에게 `damage × 근접 피해 강화`. `Fired`는 알리지 않는다(총구 불꽃·반동 없음). `RequestReload`·`CanAim`은 false/무시. F 주먹은 그대로
  - `PlayerControls.WeaponKeyPressed`가 4도 돌려준다(`<Keyboard>/4`). `Player.Update`: 4면 `Weapon.EquipKnife()`
  - `Hud`: 칼을 들면 무기 이름 `칼`, 탄창 자리 `—`, 여분·`R 재장전` 숨김. 무기 목록에 `4 칼`
  - `WeaponViews`: `Slashed`에 지금 보이는 모델을 0.2초 동안 옆으로 휘두른다(코드)
  - `SoundCue.KnifeSlash` — `Slashed`에 `Play2D`

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// KnifeTests (InputTestFixture; 눈앞 1.5m에 Damageable 둘, 5m에 하나)
Four_draws_the_knife_and_one_goes_back   // 4 → KnifeOut, Current.Tuning.kind == Melee; 1 → !KnifeOut, 소총
Slash_hits_everything_close_in_front     // 칼을 들고 0.3초 뒤 사격 버튼 → 가까운 둘은 피해 60, 먼 것은 0, Slashed 1번, Fired 0번
Holding_the_button_slashes_every_035     // 1.2초 누름 → Slashed 3~4번
Knife_ignores_reload_and_aim             // RequestReload → !IsReloading; CanAim false
Knife_stays_out_of_the_gun_slots         // 칼을 든 채 Give(산탄총) → Slots.Count 2, 산탄총을 듦, !KnifeOut; 칼을 든 채 AddPickupAmmo → 총의 여분만 늘고 예외 없음
Fist_still_works_with_the_knife_out      // 칼을 든 채 RequestMelee → MeleeSwung 1번
// HudTests
Knife_shows_its_name_and_no_ammo         // 무기 이름 "칼", MagazineText "—", !ReloadHintVisible
// RunDirectorTests
Run_log_lists_guns_only                  // 칼을 든 채 전사 → runs.log 줄의 "무기 " 칸에 칼이 없고 예외 없음
// GrenadeThrowTests.Keys_do_nothing_while_a_menu_is_open 에 4 추가 → !KnifeOut
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — 칼 모델을 넣고(`.glb`, 재질은 내장 텍스처), 손에 든 모습 프리팹을 만들고(`ArenaBuilder.BuildWeaponViews`에 칼 추가), 소리를 넣는다.
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. 캡처: 칼을 든 화면 한 장(크기·각도·밝기), 휘두르는 중 한 장.
- [x] **Step 5: 커밋·push** — `"칼(4번 키, 왼쪽 클릭으로 베기)"`

---

### Task 4: 눈에 보이는 주먹

**Files:**
- Create: `Colony/Assets/Game/Art/Models/Arms/`(para의 팔 모델), `Colony/Assets/Game/Runtime/Art/FistView.cs`, `Colony/Assets/Game/Prefabs/Views/FistView.prefab`
- Modify: `Colony/AgentScripts/ArenaBuilder.cs`(주먹 프리팹, 플레이어 프리팹의 카메라 아래에 놓기), `Runtime/Player/Player.cs`(연결)
- Test: `Colony/Assets/Tests/PlayMode/FistViewTests.cs`(새)

**Interfaces:**
- Produces: `FistView : MonoBehaviour` — `Bind(PlayerWeapon)`; `MeleeSwung`에 팔 모델을 보이고 0.25초 동안 앞으로 내질렀다 돌아온 뒤 숨긴다. `bool Showing`, `float PunchSeconds = 0.25f`. 평소에는 보이지 않는다. 모델은 오른팔 하나, 손가락을 접어 주먹 모양으로(뼈 회전을 프리팹에 구워 둔다), 재질은 어두운 전투복 색(텍스처 없이).

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
Fist_shows_on_melee_and_hides_after   // RequestMelee → Showing, 모델 활성; 0.4초 뒤 !Showing
Fist_moves_forward_then_returns       // 내지르는 중간(0.1초)의 z가 시작보다 0.15m 넘게 앞; 끝나면 제자리
Second_punch_restarts_cleanly         // 0.1초 간격으로 두 번(두 번째는 쿨다운으로 무시) → 한 번만 보이고 0.4초 뒤 숨음
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — 팔 모델 넣기, 손가락 뼈를 접은 프리팹 만들기(캡처를 보며 각도 맞춤), 플레이어 프리팹에 놓기.
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. 캡처: 내지르는 중간의 화면 한 장 — 주먹으로 보이는지, 총과 겹쳐 어색하지 않은지. **주먹 모양이 어색하면 Jay에게 캡처를 보이고 다른 방법(총으로 내려치기)을 묻는다.**
- [x] **Step 5: 커밋·push** — `"눈에 보이는 주먹(F)"`

---

### Task 5: 조작법, 안내 파일, 제작진

**Files:**
- Modify: `Colony/Assets/Game/Core/ControlsText.cs`, `Colony/Assets/Game/Core/Credits.cs`, `docs/release/열기 전에 읽어 주세요.txt`
- Test: `Colony/Assets/Tests/EditMode/ControlsTextTests.cs`, `CreditsTests.cs`

**Interfaces:**
- Produces: `ControlsText.Rows` = 이동 W A S D · 조준 오른쪽 클릭 · 사격 왼쪽 클릭 · 재장전 R · 대시 Shift · 점프 Space(공중에서 한 번 더) · 주먹 F · 칼 4 · 수류탄 G · 무기 바꾸기 1 · 2 · 3 · 사용 E · 마우스 감도 - / = · 멈춤 Esc (13줄 → 화면 7줄). "조준 — 마우스"(시선) 줄은 `시선 마우스`로 바꾼다 — **새 이름이므로 구현 전에 Jay에게 후보를 보인다(시선 / 둘러보기 / 화면 돌리기).** 답이 올 때까지 이 줄은 지금 그대로 `조준 마우스`로 두고 새 조준은 `정밀 조준 오른쪽 클릭`이 아닌 설계의 `조준 오른쪽 클릭`을 쓰되, 두 줄이 겹치면 시선 줄을 `둘러보기 마우스`로 임시 표기하고 Jay에게 묻는다.
- `Credits`: 칼(3dmodelscc0, CC0), 팔(para, CC0), 칼 소리(Kenney, CC0), 던지는 소리(artisticdude, CC0) 항목 추가. 장 수가 늘면 엔딩 장 수 검사를 맞춘다.
- 안내 파일의 조작 줄에 조준·수류탄·칼·더블 점프를 더한다.

- [x] **Step 1: 실패하는 검사 쓰기** — `Rows_match_the_design`를 새 표로, `Body_is_seven_lines`, 제작진에 새 항목 넷과 링크.
- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현**
- [x] **Step 4: 확인** — `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/menus-controls.cs 60 <스크래치>/controls.png` → 한 장에 잘림 없이.
- [x] **Step 5: 커밋·push** — `"조작법·안내 파일·제작진에 조준, 수류탄, 칼, 주먹"`

---

## 끝내기 전 전체 확인

- [x] `run-tests.sh all` → `failed=0`
- [x] `playcheck.sh`로 `menus.cs`, `ship.cs`, `loop.cs`, `boss.cs` → 기대 출력, `consoleErrors":0`
- [x] 성능: `BenchBuild.Build` 뒤 `bench.sh`, `bench.sh -bench-boss` → 초당 59 안팎
- [x] 브랜치 검토(새 리뷰어, Review Focus를 넘김). Critical·Important는 실패하는 검사부터 써서 고친다
- [x] `ReleaseBuild.Build`로 앱을 새로 만든다
- [x] 이 계획 끝에 "2묶음을 마치며"

## 2묶음을 마치며 (2026-12-17)

### 결과

- 조준 모드: 마우스 오른쪽 버튼을 누르는 동안 시야 80→50도, 마우스 0.6배, 걷기 0.7배, 총이 조준점 바로 아래 가운데로, 산탄 퍼짐 절반. 재장전·칼·메뉴·쓰러짐에서 풀린다.
- 수류탄: G 키, 시작 2·최대 4·구역마다 1, 닿으면 터짐(반경 3.5m, 피해 90), 화면에 `수류탄 N`.
- 칼: 4번 키, 피해 60·0.35초마다·눈앞 2.4m 안의 적 모두, 탄약·재장전 없음. 화면에 `4 칼`, 탄창 자리 `—`. 휘두르는 움직임은 코드.
- 주먹: F를 누르면 어두운 장갑 낀 팔이 0.25초 동안 앞으로 내질렀다 돌아온다(그동안 총은 숨김).
- 조작법(한 장, 7줄), 앱 옆 안내 파일, 엔딩의 제작진에 새 조작과 재료를 더했다.
- 확인: 자동 검사 438개 통과, 실제 장면 확인(메뉴·수송선·보스·판 전체와 엔딩) 통과, 콘솔 오류 0, 적 20마리·보스전 초당 60.0장, 새 리뷰어의 검토(큰 결함 없음)를 거쳐 보이는 문제 넷을 고쳤다. 앱을 새로 만들었다(193MB, Universal).

### 실행하며 정한 것

- 재료: 칼 = 3dmodelscc0 Combat Knife(CC0), 팔 = para "fps arms"(CC0)의 한쪽 팔에 손가락 뼈를 접어 주먹을 만들고 아주 어두운 전투복 색(눈 가까이 조명을 세게 받아 0.02로), 칼 소리 = Kenney RPG Audio(CC0), 던지는 소리 = artisticdude Swishes(CC0).
- 칼 텍스처는 .glb 안의 2048 무압축 대신 1024 압축 PNG로 꺼내 썼다(앱 254MB → 193MB, 모양은 캡처로 같음).
- 칼 베는 소리 0.45, 던지는 소리 0.5(총소리 0.35~0.55와 맞춤).
- 조준 중에 총끼리 바꾸면 조준이 이어진다(설계는 재장전·칼·메뉴에서만 푼다).
- 칼 베기 속도는 연사 강화와 상관없이 0.35초, 근접 강화는 주먹과 칼 모두에 적용.
- 조작법의 마우스 줄은 `둘러보기 — 마우스`로 임시 표기(새 `조준 — 오른쪽 클릭`과 겹쳐서). Jay에게 후보(둘러보기 / 시선 / 화면 돌리기)를 물었고 답을 기다린다.
- 지도(M)는 3묶음에서 조작법에 더한다.

### 검토에서 찾아 고친 것

- 칼을 휘두르는 중에 총으로 바꾸면 총이 옆으로 비틀린 채 나오던 것.
- 조준한 채 시간이 멈추는 화면(보급품, 멈춤 메뉴)이 열리면 확대된 시야가 그대로 남던 것.
- 대시할 때 시야가 넓어지는 속도가 두 배로 빨라졌던 것.
- 칼·던지는 소리가 기본 크기(0.8)라 총보다 크던 것.

### 미룬 작은 문제

- 칼 베기가 근접 공격과 같은 16칸 버퍼를 써서, 근접 거리 강화 두 번에 아주 큰 떼면 일부를 놓칠 수 있다.
- 주먹을 내지르는 중에 무기를 바꾸면 새 총이 주먹 옆에 보일 수 있다.
- 검사 흔들림: 기계가 오래 쉰 뒤 첫 전체 검사에서 시간에 민감한 검사 몇 개가 한 번 실패했다가 다시 돌리면 통과했다. 입력 검사의 statePtr 흔들림도 그대로다.

### Jay(와 아이)가 해 볼 것

1. 오른쪽 버튼을 누른 채 조준 — 확대되는지, 총이 가운데로 오는지.
2. G로 수류탄 — 적 무리에 던져 보기. 화면의 `수류탄 N`이 줄고, 구역을 정리하면 느는지.
3. 4로 칼 — 왼쪽 클릭을 누르고 있으면 계속 벤다. 1·2·3으로 총으로 돌아오기.
4. F로 주먹 — 주먹이 보이는지.
5. 조작법(Esc → 조작법)이 맞는지, 마우스 줄의 이름(`둘러보기`)이 괜찮은지.
