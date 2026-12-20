# 6단계 3묶음: 지도와 연출 — 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 아이 의견 중 지도(미니맵·전체 지도), 우주가 보이는 수송선(창문·엔진 소리·계기판 불빛), 인트로(이야기 장면·강하 장면)를 넣고 앱을 새로 만든다.

**Architecture:** 우주 그림(별, 행성)은 편집기 스크립트가 코드로 만든 PNG다(외부 재료 없음). 수송선 창밖에는 별 돔과 행성 구를 놓고 행성은 전용 셰이더로 스스로 빛을 계산한다(수송선 조명에 영향 없음). 인트로·강하 장면은 화면(UI) 위에 별·행성 그림을 움직여 만든다. 미니맵은 지금 레이더 자리에 구역의 상자 충돌체를 위에서 본 사각형으로 그린다. 전체 지도는 M을 누르는 동안 뜨는 화면이다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.7, C#, HLSL(URP Unlit 셰이더 하나), uGUI + TextMesh Pro, Unity Test Framework, Unity CLI.

**Spec:** `docs/superpowers/specs/2026-12-16-stage6-kid-feedback-design.md` (항목 3, 9, 11과 "조작법 화면")

**갈래:** `stage6-kid-feedback`. 실행은 도우미가 직접(인라인).

## Global Constraints

- Unity 6000.7.0f1, URP. Jay의 Mac. 적 20마리·보스전 초당 60장.
- 화면 글자(설계·Jay 결정): `인트로 다시 보기`, 조작법 `지도 — M`, `둘러보기 — 마우스`(확정). 인트로 글은 지금 출동 안내 글(`Story.Briefing`)을 장면마다 나눠 쓴다. 그 밖의 새 이름이 화면에 필요하면 후보를 보여 Jay가 고른다.
- 수치(설계): 강하 장면 3~5초, 클릭·Space·Esc로 바로 건너뜀. 인트로 4~5장, 클릭·Space로 다음, Esc로 전체 건너뛰기. 전체 지도는 M을 누르는 동안만, 게임은 멈추지 않는다. 창문은 북쪽 벽 강하정 양옆 둘.
- 재료: 엔진 소리 = gmason "underwater or space engine rumble"의 `deep_rumble.ogg`(CC0, OpenGameArt, 받아 둠). 행성 무늬는 **코드로 만든다**(Jay가 고른 Solar System Scope의 Makemake 그림은 사이트가 명령줄·자동 브라우저 내려받기를 막아 받지 못했다 — Jay가 브라우저로 한 번 받아 주면 바꿀 수 있다. 이 경로를 계획·보고에 남긴다).
- 정적 값은 SubsystemRegistration에서 되돌린다. 검사는 Jay의 저장 파일·PlayerPrefs에 쓰지 않는다. 재생 확인은 `playcheck.sh`로만 — 인트로·강하 장면을 건너뛰게 한다.
- 고친 뒤 `recompile.sh` 먼저. 글꼴 자산은 검사·확인 스크립트가 끝날 때 비우므로 git의 판과 같다(아래 "글꼴 파일 정리", 2026-12-19). Task마다 커밋·push. 커밋 끝줄 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. 보급품 카드(선발 보급 해금)가 판 시작에 바로 뜨는 판에서 강하 장면이 끝나면, 카드 화면이 열린 채 시간이 흐르거나 조작이 켜지면 안 된다(장면 전의 상태로 돌아간다). (Task 4 `Drop_restores_a_supply_screen_state`)
2. 강하 장면·인트로 중에 Esc가 멈춤 메뉴를 열면 안 되고, 끝난 뒤의 Esc는 메뉴를 연다. (Task 3 `Intro_blocks_the_pause_menu`, Task 4 `Drop_blocks_the_pause_menu`)
3. 시작 화면의 "인트로 다시 보기"를 본 뒤 시작 화면으로 돌아오고, 진행(출동 수)은 바뀌지 않는다. (Task 3 `Title_intro_returns_to_title`)
4. 미니맵은 구역이 바뀔 때마다(다음 구역에 들어감, 보스 구역) 새 구역의 벽을 그리고, 바닥·천장은 그리지 않는다. (Task 5 `Footprints_skip_floor_and_ceiling`, `Minimap_follows_the_current_zone`)
5. M을 누른 채 메뉴가 열리거나 쓰러지면 전체 지도가 닫힌다. (Task 6 `Map_hides_in_menus_and_after_death`)

---

### Task 1: 우주 그림과 엔진 소리

**Files:**
- Create: `Colony/AgentScripts/SpaceArt.cs`(편집기 스크립트), `Colony/Assets/Game/Art/Space/`(`Starfield.png`, `PlanetSurface.png`, `PlanetGlow.png`, `PlanetDisc.png`), `Colony/Assets/Game/Audio/Ambience/EngineHum.wav`
- Modify: `Colony/Assets/Game/Core/Credits.cs`, `Colony/Assets/Tests/EditMode/CreditsTests.cs`

**Interfaces:**
- Produces: `SpaceArt.MakeTextures()` — 씨앗 고정(같은 그림이 다시 나온다):
  - `Starfield.png` 2048×1024(등장방형): 짙은 남색 바탕, 별 약 2500개(밝기·크기·색 조금씩 다르게), 옅은 보라·청색 성운
  - `PlanetSurface.png` 1024×512(등장방형): 분홍빛 붉은 바위(3차원 잡음으로 이음매 없이), 어두운 분지·밝은 산등성이
  - `PlanetGlow.png` 1024×512: 초록 둥지 빛 무리(점점이 모인 곳 6~10개) — 행성 셰이더의 빛남 지도
  - `PlanetDisc.png` 1024×1024(투명 배경): 위 두 그림으로 그린 구(왼쪽 위에서 빛, 테두리 대기 빛, 어두운 쪽에도 초록 빛) — 화면(인트로·강하)에 쓴다
- `SpaceArt.MakeEngineHum()` — `deep_rumble.ogg`(84.6초)에서 20초를 잘라 끝 2초를 앞과 겹쳐(크로스페이드) 이음매 없이 도는 `EngineHum.wav`
- `Credits`: `"underwater or space engine rumble" — gmason (CC0)`, 엔진 소리

- [x] **Step 1: 실패하는 검사** — `CreditsTests.Stage6_assets_are_credited`에 `https://opengameart.org/content/underwater-or-space-engine-rumble`와 `gmason`
- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현** — 스크립트를 돌려 그림·소리를 만들고 출처를 넣는다.
- [x] **Step 4: 확인** — PNG 네 장을 `Read`로 본다(별이 고르게, 행성이 이음매 없이, 원반이 구로 보이게). `afinfo EngineHum.wav` → 20.0초. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"우주 그림(코드로 만든 별·행성)과 엔진 소리"`

---

### Task 2: 우주가 보이는 수송선

**Files:**
- Create: `Colony/Assets/Game/Art/Space/Planet.shader`, `Colony/Assets/Game/Runtime/Art/Spin.cs`, `Colony/Assets/Game/Runtime/Audio/ShipAmbience.cs`
- Modify: `Colony/AgentScripts/ShipBuilder.cs`(`AddWindows` 진입점과 `BuildShipScene`에서도 부름), 수송선 장면(빌더로; 뒤에 `DressingBuilder.DressShip`)
- Test: `Colony/Assets/Tests/PlayMode/ShipAmbienceTests.cs`(새), `SpinTests`(같은 파일)

**Interfaces:**
- `Planet.shader`("Colony/Planet", URP Unlit 한 패스): `_MainTex`(표면), `_GlowTex`(둥지 빛), `_GlowColor`, `_LightDir`(월드, 고정), `_RimColor`. 표면은 물체 공간 법선으로 등장방형 좌표를 얻고, 밝기는 월드 법선·`_LightDir`의 램버트 + 테두리 빛. 장면의 조명을 쓰지 않는다.
- `Spin : MonoBehaviour` — `degreesPerSecond`(기본 0.6) 만큼 자기 위축으로 돈다.
- `ShipAmbience : MonoBehaviour` — `AudioSource`(반복, 2D) 볼륨 = `baseVolume(0.35) × SoundBoard.SfxVolume`, 매 프레임 따라감. `Start`에서 재생.
- `ShipBuilder.AddWindows()`: 수송선 장면의 `Wall North`를 지우고 강하정 양옆(x ±1.8~±5.2, 높이 1.0~2.8m)에 창 구멍을 남긴 벽 조각(`Wall North …` — 꾸밈이 Hull 재질을 입힌다)·창틀(`Window Frame …`)·유리(옅은 청색 반투명)를 놓는다. 창밖: 별 돔(반지름 400, 안쪽 면, Unlit + `Starfield`), 행성 구(반지름 70, 북쪽 230m 앞·조금 아래·오른쪽, `Planet` 셰이더, `Spin`). 벽에 계기판 불빛 8개(작은 빛나는 판 + `Pulse`, 조명 없음). `Ship Ambience`(`ShipAmbience` + `EngineHum`).

- [x] **Step 1: 실패하는 검사**

```csharp
Ambience_volume_follows_the_effects_volume   // SfxVolume 1 → 소리 0.35; 0.4 → 0.14; 0 → 0
Ambience_loops                               // AudioSource.loop, isPlaying
Spin_turns_slowly                            // 1초 뒤 y각이 0.6도 안팎(오차 0.2)
```

- [x] **Step 2: 실패 확인** — 뼈대 뒤 FAIL.
- [x] **Step 3: 구현과 장면 갱신** — 셰이더·컴포넌트, `ShipBuilder.AddWindows` 실행, `DressingBuilder.DressShip` 실행.
- [x] **Step 4: 확인** — 캡처: 수송선에서 북쪽을 본 화면(창밖에 별과 행성), 시작 화면(배경에 우주). `playcheck.sh ship.cs`, `menus.cs` → 기대 출력. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"수송선 창문으로 보이는 우주, 엔진 소리, 계기판 불빛"`

---

### Task 3: 이야기 인트로와 "인트로 다시 보기"

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/IntroScreen.cs`
- Modify: `Colony/Assets/Game/Core/Story.cs`(`IntroPages`), `Runtime/Ship/ShipDirector.cs`, `Runtime/Ui/TitleScreen.cs`, `Colony/AgentScripts/ShipBuilder.cs`(놓기), `Colony/AgentScripts/playcheck.sh`, `Colony/AgentScripts/checks/menus.cs`
- Test: `Colony/Assets/Tests/EditMode/StoryTests.cs`, `Colony/Assets/Tests/PlayMode/IntroScreenTests.cs`(새), `ShipTests.cs`, `TitleScreenTests.cs`

**Interfaces:**
- `Story.IntroPages` — `IReadOnlyList<IntroPage>`, `IntroPage { string Text; IntroShot Shot; }`, `enum IntroShot { FarPlanet, CloseUp, Nest, Ship }`. 글 넷은 `Story.Briefing`의 네 줄 그대로(나눠 씀). 첫 장 위에 제목 `Story.BriefingTitle`.
- `IntroScreen : MonoBehaviour`(캔버스 30, 클릭 받음) — 직렬화 `Texture starfield`, `Texture planet`. `Show(Action onDone)`, `Next()`, `Skip()`, `bool IsOpen`, `int PageIndex`, `int PageCount`, `string PageText`. 클릭·Space → `Next`(장마다 0.4초 뒤부터), 마지막 장에서 `Next` → 끝, Esc → `Skip`(곧 끝). 장면: 별 배경이 천천히 흐르고, 행성 원반의 크기·자리가 장면마다 다르다(멀리 작게 → 가까이 크게 → 초록 빛이 보이게 → 어둠 속 수송선 쪽), 글은 아래쪽 판에 서서히 나타난다. 끝나면 한 번만 `onDone`.
- `ShipDirector`: 직렬화 `IntroScreen intro`(없으면 지금처럼 출동 안내 글). 처음 출동이면 인트로 → 조작법. 시작 화면 `Choice.Intro` → 인트로를 보이고 끝나면 시작 화면으로(진행을 읽지 않는다).
- `TitleScreen`: `enum Choice { Start, Settings, Quit, Intro }`(뒤에 더함), 화면 순서는 시작·설정·인트로 다시 보기·나가기, `ButtonText(Choice.Intro) == "인트로 다시 보기"`.
- `playcheck.sh`: 시작을 누른 뒤 열린 인트로가 있으면 `Skip()`.

- [x] **Step 1: 실패하는 검사**

```csharp
// StoryTests
Intro_pages_split_the_briefing         // IntroPages 4장, 글을 "\n"으로 이으면 Story.Briefing
// IntroScreenTests (InputTestFixture)
Click_moves_to_the_next_page           // Show → PageIndex 0; 0.5초 뒤 클릭 → 1
Esc_skips_the_whole_intro              // Esc → !IsOpen, onDone 1번
Last_page_click_finishes_once          // 끝까지 넘김 → onDone 1번, 다시 Next해도 그대로
Press_right_after_a_page_is_ignored    // 넘긴 직후 클릭 → 같은 장
// ShipTests
First_launch_shows_intro_then_controls // intro 연결, 출동 0 → intro.IsOpen; Skip → message "조작법"
Intro_blocks_the_pause_menu            // 인트로 중 Esc → 멈춤 메뉴 안 열림
Title_intro_returns_to_title           // Choose(Intro) → intro.IsOpen; Skip → title.IsOpen, 진행을 읽지 않음(loads 0)
// TitleScreenTests
Shows_four_choices                     // "시작", "설정", "인트로 다시 보기", "나가기"
```

- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현** — 수송선 장면에 인트로를 놓고(`ShipBuilder.AddMenus`에 더함) 연결.
- [x] **Step 4: 확인** — 캡처: 인트로 네 장(각 장면), 시작 화면(버튼 넷). `playcheck.sh menus.cs`(인트로 건너뜀 → 조작법), `ship.cs`, `loop.cs` → 엔딩까지. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"이야기 인트로(처음 출동, 시작 화면에서 다시 보기)"`

---

### Task 4: 강하 장면

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/DropSequence.cs`
- Modify: `Colony/AgentScripts/RunBuilder.cs`(놓기), `Colony/AgentScripts/playcheck.sh`
- Test: `Colony/Assets/Tests/PlayMode/DropSequenceTests.cs`(새)

**Interfaces:**
- `DropSequence : MonoBehaviour`(캔버스 70, 클릭 받지 않음) — 직렬화 `Player player`, `RunDirector run`, `Texture starfield`, `Texture planet`, `AudioClip rumble`. `static bool Disabled`(확인 스크립트가 켬; SubsystemRegistration에서 끔). `bool Playing`, `void Play()`, `void Skip()`.
- 판이 시작되면(`run.CurrentZone`이 생긴 다음 프레임) 자동으로 `Play`: 지금 `Time.timeScale`과 `player.ControlEnabled`를 기억하고 timeScale 0, 조작 끔. 실제 시간으로 3.2초 동안 둥근 창 너머 행성 원반이 작게에서 크게 다가오고 화면이 점점 흔들리며 낮은 소리(`rumble`, 시간 정지와 상관없이 재생) → 쿵(흰 번쩍임, `SoundBoard.Play2D(Explosion)`, 크게 흔들림) → 0.4초 검게 → 0.5초에 걸쳐 걷히며 구역 1. 끝나면 기억한 값으로 되돌린다. 클릭·Space·Esc → 걷히는 단계로 바로(0.3초).

- [x] **Step 1: 실패하는 검사**

```csharp
Drop_plays_then_returns_control        // Play → Playing, timeScale 0, !ControlEnabled; 실제 5초 안에 끝나고 timeScale 1, ControlEnabled
Any_key_skips_quickly                  // Play 0.3초 뒤 Space → 1초 안에 끝남
Disabled_flag_skips_the_drop           // Disabled = true → 판이 시작돼도 Playing 아님
Drop_restores_a_supply_screen_state    // Play 전 timeScale 0·SetMenuOpen(true)(카드 화면) → 끝난 뒤에도 timeScale 0·!ControlEnabled
Drop_blocks_the_pause_menu             // 장면 중 Esc → 멈춤 메뉴 안 열림
```

- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현** — 판 장면에 놓기(`RunBuilder.AddMenus`에 더함), `playcheck.sh`가 `DropSequence.Disabled = true`.
- [x] **Step 4: 확인** — 캡처 셋(다가오는 중, 쿵 직전, 걷히는 중) — `PLAYCHECK_EXTRA`로 `Disabled = false` 뒤 `Play()`. `playcheck.sh loop.cs` → 엔딩까지. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"강하 장면(판을 시작할 때마다, 아무 키로 건너뜀)"`

---

### Task 5: 미니맵

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/ZoneMap.cs`
- Modify: `Colony/Assets/Game/Runtime/Ui/Hud.cs`, `Colony/Assets/Game/Runtime/Flow/RunDirector.cs`
- Test: `Colony/Assets/Tests/PlayMode/ZoneMapTests.cs`(새), `HudTests.cs` 또는 `HudRadarTests.cs`

**Interfaces:**
- `ZoneMap.Footprints(ZoneLayout zone) → List<MapRect>`; `struct MapRect { Vector2 Center; Vector2 Size; float Yaw; }`(월드 xz, 도). 구역 아래 충돌체 중 트리거가 아닌 `BoxCollider`에서, 구역 바닥 높이(`zone.Entry.position.y`) 기준으로 윗면이 0.6m보다 높고 아랫면이 2.5m보다 낮은 것(벽·기둥·상자 — 바닥·천장은 뺀다).
- `Hud.SetMapZone(ZoneLayout zone)` — 그 구역의 사각형을 미니맵에 그린다(레이더 원 안, 둥글게 가림). 지도는 내 위치가 가운데, 내가 보는 쪽이 위(지금 레이더와 같은 축척 20m = 반지름). `Hud.MinimapWallCount`, `Hud.MinimapExitVisible`, `Hud.MinimapRotation`. 출구 문은 색 있는 표시(닫힘 주황, 열림 초록).
- `RunDirector`: 구역에 들어갈 때(`OnZoneEntered`)와 판 시작 때 `hud.SetMapZone(CurrentZone)`.

- [x] **Step 1: 실패하는 검사**

```csharp
Footprints_skip_floor_and_ceiling     // 바닥(0.2m 두께)·벽(4m)·천장(6m 높이) 상자 셋인 구역 → 벽 하나, 중심·크기 맞음
Footprints_keep_rotation              // y축 30도 돌린 상자 → Yaw 30
Minimap_draws_the_zone_walls          // SetMapZone → MinimapWallCount == 벽 수, MinimapExitVisible
Minimap_turns_with_the_player         // 플레이어가 90도 돌면 MinimapRotation 90
Minimap_follows_the_current_zone      // (RunDirectorTests) 다음 구역에 들어가면 그 구역의 벽 수로 바뀐다
```

- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현**
- [x] **Step 4: 확인** — 캡처: 구역 1·4·보스 구역의 미니맵. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"미니맵(지금 방의 벽, 출구 문, 적, 무기 상자·기록)"`

---

### Task 6: 전체 지도(M), 조작법·안내 파일

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/MapScreen.cs`
- Modify: `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Flow/RunDirector.cs`(표시 목록 공개), `Colony/AgentScripts/RunBuilder.cs`(놓기), `Core/ControlsText.cs`, `docs/release/열기 전에 읽어 주세요.txt`
- Test: `Colony/Assets/Tests/PlayMode/MapScreenTests.cs`(새), `ControlsTextTests.cs`, `PlayerControlsTests.cs`

**Interfaces:**
- `PlayerControls.MapHeld`(`<Keyboard>/m`). `Player.MapHeld` — 총을 쓰고, 조작이 켜져 있고, 화면이 없고, M을 누르는 동안.
- `MapScreen : MonoBehaviour`(캔버스 15, 클릭 받지 않음) — 직렬화 `Player player`, `RunDirector run`. `bool Showing`, `string StripText`(예: `"1✔ 2✔ 3● 4 5 6 7 8 9 둥지 중심"`), `int WallCount`. 위: 구역 9칸과 둥지 중심(지나옴 흐리게 ✔, 지금 밝게, 남음 테두리만). 아래: 지금 구역 전체(북쪽이 위, 화면에 맞춰 축척), 나(화살표, 방향), 출구 문, 적, 무기 상자·기록.
- `RunDirector.Markers`, `RunDirector.RecordMarkers`(지금 있는 표시 목록을 읽기 전용으로).
- 조작법 `("지도", "M")` → 15줄(화면 8줄), 안내 파일 조작 줄에 `지도 M`.

- [x] **Step 1: 실패하는 검사**

```csharp
// MapScreenTests (InputTestFixture)
Map_shows_only_while_m_is_held        // M 누름 → Showing; 뗌 → !Showing
Map_hides_in_menus_and_after_death    // 누른 채 SetMenuOpen(true) → !Showing; SetControlEnabled(false) → !Showing
Strip_marks_past_current_and_left     // 깊이 3 → StripText "1✔ 2✔ 3● 4 5 6 7 8 9 둥지 중심"
Map_draws_the_current_zone            // WallCount == ZoneMap.Footprints(CurrentZone).Count
// ControlsTextTests: 표에 ("지도", "M"), 8줄
// PlayerControlsTests: "<Keyboard>/m"
```

- [x] **Step 2: 실패 확인**
- [x] **Step 3: 구현** — 판 장면에 놓기.
- [x] **Step 4: 확인** — 캡처: 전체 지도(구역 1, 구역 5), 조작법 한 장. `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"전체 지도(M을 누르는 동안), 조작법·안내 파일에 지도"`

---

## 끝내기 전 전체 확인

- [x] `run-tests.sh all` → `failed=0`
- [x] `playcheck.sh`로 `menus.cs`, `ship.cs`, `loop.cs`, `boss.cs` → 기대 출력, `consoleErrors":0`
- [x] 성능: `BenchBuild.Build` 뒤 `bench.sh`, `bench.sh -bench-boss` → 초당 59 안팎(수송선은 측정 대상이 아니지만, 창밖 셰이더가 판에 없는지 확인)
- [x] 브랜치 검토(새 리뷰어, Review Focus를 넘김). Critical·Important는 실패하는 검사부터 써서 고친다
- [x] `ReleaseBuild.Build`로 앱을 새로 만든다
- [x] 이 계획 끝에 "3묶음을 마치며"

## 3묶음을 마치며 (2026-12-17)

### 결과

- 수송선 창문: 강하정 양옆에 창 둘. 창밖에 별 하늘과 천천히 도는 붉은 행성(초록 둥지 빛)이 보이고, 시작 화면 뒤에도 보인다. 벽의 계기판 불빛 8개가 깜빡이고, 엔진 소리가 효과음 크기를 따라 늘 돈다. 별·행성 그림은 코드로 만든 것이다.
- 이야기 인트로: 처음 출동할 때 장면 네 장(멀리 보이는 행성 → 가까이 → 초록 둥지 빛 → 어둠 속 수송선 쪽)에 출동 안내 글을 한 줄씩. 클릭·Space로 다음, Esc로 건너뛰기. 시작 화면에 `인트로 다시 보기`(시작 · 설정 · 인트로 다시 보기 · 나가기).
- 강하 장면: 판을 시작할 때마다 약 4초 — 강하정 창 너머로 행성이 다가오고 화면이 흔들리다 쿵, 검게, 걷히며 구역 1. 클릭·Space·Esc로 바로 걷힌다.
- 미니맵: 레이더 원 안에 지금 방의 벽·기둥·상자, 출구 문(닫힘 주황, 열림 초록). 내 자리가 가운데, 보는 쪽이 위.
- 전체 지도: M을 누르는 동안 지금 구역 전체(북쪽이 위)와 나·적·무기 상자·기록, 위에 구역 칸 줄(`1✓ 2✓ 3● 4 … 9 둥지 중심`). 메뉴가 열리거나 쓰러지면 닫힌다.
- 조작법에 `지도 M`(8줄), 앱 옆 안내 파일에도 더했다.
- 확인: 자동 검사 465개 통과, 실제 장면 확인(메뉴·수송선·판 전체와 엔딩·보스·보급품) 통과, 콘솔 오류 0, 적 20마리·보스전 초당 60.0장, 새 리뷰어의 검토를 거쳐 큰 결함 하나를 고쳤다. 앱을 새로 만들었다(196MB, Universal).

### 실행하며 정한 것

- 별 하늘은 URP 기본 셰이더로는 구 안쪽이 그려지지 않아 작은 전용 셰이더로 그렸다. 화면 밝기 보정을 받아도 우주가 어둡게 보이도록 별 하늘을 절반 밝기로.
- 행성 그림은 코드로 만들었다. 실제 행성 사진 그림(Solar System Scope의 Makemake)은 내려받기가 막혀 쓰지 못했고, Jay가 브라우저로 `2k_makemake_fictional.jpg`를 받아 주면 바꿀 수 있다.
- 인트로 안내 문구는 `클릭하면 다음 · Esc 건너뛰기`.
- 구역 칸 줄의 체크는 굵은 ✔ 대신 ✓(한국어 글꼴에 ✔가 없어 빈 네모로 보인다).
- 성능 측정에서는 강하 장면을 끈다.
- 강하 장면의 캡처는 다가오는 장면만 찍었다(쿵·걷힘은 자동 검사로 확인). 미니맵 캡처는 구역 1·4, 전체 지도는 구역 1·5(보스 구역은 찍지 못했다).

### 검토에서 찾아 고친 것

- 선발 보급을 해금한 판에서 강하 장면을 클릭으로 넘기면, 장면 아래에 먼저 떠 있던 카드가 보이지 않는 채 골라지고 장면이 끝나며 게임이 멈춘 채 풀리지 않던 것. 이제 카드는 강하 장면이 끝난 뒤에 뜬다.

### 미룬 작은 문제

- 보스 구역(둥지 중심)의 둥근 기둥과 일부 구역의 원통 기둥이 미니맵·전체 지도에 나오지 않는다(네모 상자만 읽는다).
- 탄약은 지도에 나오지 않는다(설계에는 있었고 계획에서 빠졌다).
- 구역을 정리해 다음 구역이 붙은 뒤에도, 다음 구역에 들어가기 전까지 지도에는 통로 끝이 막힌 것처럼 보인다.
- 미니맵 가장자리(15~20m)에서 적 점과 벽 위치가 1m쯤 어긋나 보일 수 있다.
- 강하 장면을 클릭으로 넘기고 버튼을 계속 누르고 있으면 착지하자마자 한 발 쏜다.
- M을 누르는 동안 전체 지도가 매 프레임 작은 메모리를 쓴다(초당 60장은 유지).
- 검사 흔들림: 시간에 민감한 화면 검사 하나가 한 번 실패했다가 다시 돌리면 통과했다.

### Jay(와 아이)가 해 볼 것

1. 시작 화면 뒤 창밖에 행성이 보이는지, 수송선을 걸으며 엔진 소리·깜빡이는 불빛.
2. `인트로 다시 보기` — 장면 네 장, 클릭으로 넘기기.
3. 강하 → 강하 장면이 나오는지, 클릭으로 바로 넘어가는지.
4. 왼쪽 위 미니맵에 방 모양이 보이는지, M을 누르고 있으면 전체 지도가 뜨는지.

## 3묶음 뒤 작은 문제 정리 (2026-12-17)

Jay가 "진행시켜"로 위 "미룬 작은 문제" 중 여섯을 고치기로 했다. 보스 구역 지도를 처음 찍어 보니 둥근 기둥이 없었고, 네 귀퉁이를 막은 45° 덩어리가 방 밖까지 마름모로 그려졌다. 귀퉁이는 안쪽 비스듬한 면이 실제 벽이고 방 밖은 갈 수 없는 곳이라 그대로 두었다.

| 고친 것 | 어떻게 |
|---|---|
| 둥근 기둥·둥지 구멍이 지도에 없음 | 서 있는 원통·공 모양 충돌체도 읽어 원으로 그린다. 적·보스 몸(체력이 있는 것)은 뺀다 |
| 탄약이 지도에 없음 | 구역이 바닥에 떨어진 탄약 목록을 갖고, 전체 지도가 연두 점으로 그린다 |
| 통로가 열려도 지도에는 막힌 채 | 구역 모양이 바뀌면(통로 끝 판을 치우면) 미니맵·전체 지도가 다시 그린다 |
| 강하 장면을 넘긴 클릭으로 착지하자마자 쏨 | 장면이 끝나면 누르고 있던 사격 버튼을 뗄 때까지 무시한다(보급 카드를 고른 클릭과 같은 방식) |
| 미니맵 가장자리에서 적 점과 벽이 어긋남 | 레이더 점을 미니맵과 같은 축척으로 놓고, 원 밖으로 나가는 점만 가장자리 안으로 당긴다 |
| 전체 지도가 매 프레임 작은 메모리를 씀 | 목록을 번호로 돈다(Unity의 메모리 할당 검사로 확인) |

- 확인: 자동 검사 472개 통과. 판 전체와 엔딩·메뉴·수송선 확인 통과, 콘솔 오류 0. 보스 구역 전체 지도(기둥 4·둥지 구멍 4)와 구역 1의 탄약 점 3개를 캡처로 확인. 적 20마리 초당 59.0장(20ms 넘는 프레임 0개), 보스전 59.0장. 앱을 새로 만들었다(197MB).
- 실행하며 정한 것: 확인 스크립트에서 M 키를 흉내 내려 했으나 에디터가 뒤에 있으면 키보드가 꺼져 눌리지 않았다. 캡처용으로만 지도 화면을 직접 켜서 그렸다(M을 누르면 뜨는 것은 자동 검사가 확인한다).
- 측정 기록: 적 20마리 측정 다섯 번 중 두 번은 적이 1마리만 나와 측정이 무효였고, 한 번은 vSync에서 1초마다 50ms 프레임이 6개 나왔으나 다시 재니 나오지 않았다(vSync를 끈 측정에서는 모두 0개).
- 남은 작은 문제: 검사 흔들림(시간에 민감한 화면 검사가 가끔 한 번 실패), 성능 측정이 가끔 적을 1마리만 내는 것.

## 글꼴 파일 정리 (2026-12-19)

글꼴 자산(`NotoSansKR-Bold SDF.asset`, `LiberationSans SDF.asset`)은 화면에 나오는 글자를 그때그때 그려 넣는 방식이라, 검사·재생 중에 글자 그림이 쌓여 파일이 계속 바뀌었다. 그래서 지금까지는 커밋에서 빼 왔는데, 한글 글꼴은 103.7MB까지 불어 GitHub의 파일 한도(100MB)를 넘었다.

- 원인: 글자 397개와 글자 사이 간격 정보 3,676쌍, 그리고 쓰이지 않는 채 파일에 남은 글자 그림판 49장(장당 약 2MB)이 쌓였다.
- 고친 것: `Assets/Game/Editor/FontCleanup.cs`가 에디터 안에서 쌓인 것을 모두 비운다. `run-tests.sh`, `playcheck.sh`, `capture-hud.sh`가 끝날 때와 에디터를 끌 때 이것을 부른다. 비운 판을 커밋했다(한글 글꼴 6KB).
- 게임에는 차이가 없다: 글자는 화면에 나올 때 원본 글꼴(`.otf`)에서 다시 그려지고, 앱을 만들 때도 TMP가 같은 부분을 비운다.
- git으로 되돌리면 안 되는 것은 그대로다(에디터가 기억하는 글꼴과 어긋나 검사가 실패한다). 에디터 안에서 비우면 둘이 함께 비워진다.
- 확인: 비운 뒤 자동 검사 472개 통과. 검사 → 비우기, 확인 스크립트 → 비우기 뒤 글꼴 파일이 비운 판과 바이트 단위로 같았다. 검사가 실패하면 스크립트는 여전히 실패로 끝난다(일부러 실패시킨 사본으로 확인).
- 에디터를 끌 때: TMP도 스스로 글자를 비우지만 글자 사이 간격 정보를 남긴 채 저장해 파일이 다시 바뀌었다(334KB). 그래서 에디터를 끌 때도 FontCleanup이 마저 비운다. 실제 글꼴에 글자 27개·간격 정보 800쌍을 넣고 에디터를 끈 뒤 파일이 git의 판과 같은 것을 확인했다.
- 남는 것: Jay가 에디터에서 ▶로 플레이하면 글자가 다시 쌓이지만, 에디터를 끄거나 검사를 돌리면 비워진다.

## 작은 정리 (2026-12-19)

| 문제 | 한 것 |
|---|---|
| 확인 스크립트 `two-runs.cs`가 3단계부터 깨져 있음(판 장면에서 바로 시작한다고 가정, 다시 시작이 수송선으로 감) | 판마다 수송선의 화면(시작·인트로·안내 글)을 넘기고 "강하" 단말기로 판을 연다. 체력 대신 무적. 두 판의 구역 순서와 첫 보급 카드가 다른 것을 확인 |
| `run-tests.sh`에 모르는 모드를 주면 지난 검사 결과를 통과로 보여 줌 | 검사를 시작하지 못하면 그 이유를 보이고 바로 멈춘다(끝 값 2) |
| 검사 흔들림(입력 검사의 첫 검사가 가끔 `ArgumentNullException(statePtr)`) | 원인 조사: 입력 시스템 안(`InputActionState.OnBeforeInitialUpdate`)에서 사라진 장치를 읽다 나며, 실제 입력 갱신 경로(`NativeInputSystem`)에서 불린다 — 우리 코드 밖으로 보이고 고치지 못했다. 그래서 실패가 모두 이 흔들림일 때만 그 검사를 한 번 더 돌리고 "흔들림 다시 돌림"으로 결과에 남기게 했다. 다른 실패가 하나라도 섞이면 그대로 실패 |
| 성능 측정이 가끔 적을 1마리만 냄 | 여섯 번 돌려 재현되지 않았다. 적이 다 나오지 않으면 결과 줄에 "측정 무효"와 그때의 상태(시간 배율, 웨이브, 깊이, 보급 화면·멈춤 메뉴, 조작)를 남기게 했다. 짐작: 적 출현 타이머가 게임 시간으로 줄어 시간이 멈추면 첫 1마리만 나온다 |
| `Assets/_Recovery/0.unity`(검사가 남긴 임시 장면, git에서 빠진 파일) | 지웠다 |

- 확인: 자동 검사 474개 통과(전체 3번 중 1번 흔들림 — 그 뒤 새 스크립트로 통과). 흔들림 판정은 가짜 결과 다섯 가지(모두 통과 / 흔들림만 / 흔들림+진짜 실패 / 진짜 실패만 / 안 끝남)로, 다시 돌리기는 이름으로 검사 하나만 고르는 것으로 확인했다.

## 칼을 쥔 손과 휘두르기 (2026-12-20)

칼(4번 키)이 손 없이 화면에 떠서 제자리에서 옆으로만 돌았다. Jay의 요청: 칼을 잡는 손이 있고, 그 손으로 자연스럽게 휘두를 것.

- 손: 주먹 팔과 같은 모델(Grab3D "Space Marine")의 오른팔을 떼어 쓴다. 원본은 손가락 뼈가 없고 손가락이 거의 펴져 있어, 메시를 뽑을 때 손가락을 접어 쥔 손으로 만든다(`ArenaBuilder.CurlFingers`).
  - 네 손가락은 한 덩어리로 보고 관절 세 곳(손등 마디·가운데 마디·끝 마디)에서 손잡이를 감는 각도로 접는다.
  - 손등의 보호판과 마디 장식은 접지 않고 손등에 남긴다. 손바닥 살도 접지 않는다(경계는 접힌 손가락 밑에 숨는다).
  - 원본은 엄지가 검지 옆면에 붙어 있다. 메시가 이어진 모양으로 엄지를 가려내 붙은 자리를 가르고, 엄지 끝마디를 검지 앞으로 접어 얹는다.
- 칼: 팔 메시 아래에 붙여 손과 함께 움직인다. 손잡이는 손바닥에 비스듬히(35도) 놓여 칼날이 앞을 향한다. 크기는 큰 장갑 손에 맞춰 1.25배.
- 자세: 팔이 화면 오른쪽 아래에서 들어오고 칼날이 화면 가운데 위를 향한다(칼끝은 조준점 아래).
- 휘두르기: 0.34초 — 안쪽(화면 왼쪽)으로 당기며 칼날이 왼쪽으로 누움 → 앞으로 내밀며 바깥쪽(오른쪽)으로 둥글게 벰 → 제자리. 처음에는 오른쪽 위에서 왼쪽 아래로 벴는데, Jay가 보고 안쪽에서 바깥쪽이 더 자연스럽다고 해 바꿨다(같은 날). 팔꿈치가 카메라 바로 옆이라 팔꿈치에서 돌리기만 하면 손이 화면 밖으로 나가므로, 순간마다 손과 팔꿈치의 자리를 정해 그 사이를 이은 길(`SwingPath`, 25점)을 프리팹에 넣고 `WeaponViews`가 따라간다. 길이 없는 모델은 예전처럼 제자리에서 돈다.
- 확인: 자동 검사 476개 통과(새 검사 2개: 길을 따라갔다 제자리로 돌아옴, 길의 점 사이를 잇는 계산). 구역 1에서 제자리와 휘두르는 순간 여덟 곳을 실제 조명으로 캡처해 확인, 콘솔 오류 0. 앱을 새로 만들었다(211MB).
- 정한 것: 피해는 지금처럼 누른 순간에 들어간다(화면의 베는 동작은 0.07~0.19초 사이). 연달아 베면 같은 방향으로 되풀이한다(번갈아 베기는 넣지 않았다).
- 남은 것: 손바닥 쪽·새끼손가락 쪽에 작은 틈이 있다(플레이어 쪽에서는 보이지 않는 면).

## 주먹을 왼손으로, 휘어 들어가게 (2026-12-20)

Jay: 주먹(F)이 오른쪽에서 왼손이 나가는 것 같고, 곧게 지르기만 해 어색하다. 실제로 왼팔 모델(손가락이 펴진 채)이 화면 오른쪽 아래에서 곧게 나갔다 돌아왔다.

- 손: 주먹 쥔 왼팔(`MarineFistLeft`). 손가락 접는 값을 재 둔 오른팔을 주먹 모양(칼을 쥔 손보다 꽉)으로 접고 좌우를 뒤집어 만든다. 옛 왼팔 메시(`MarineArm.asset`)는 쓰는 곳이 없어 지웠다.
- 자리: 화면 왼쪽 아래에서 나온다. 왼손으로 치므로 오른손의 총·칼은 그동안에도 그대로 보인다(전에는 숨겼다).
- 동작(0.3초): 바깥으로 살짝 돌아 안쪽으로 휘어 들어가며 조준점 바로 아래를 친다(빠르게 나가 맞히는 순간에 멎음, 손목을 틀어 손등이 위로) → 조금 더 밀며 잠깐 머묾 → 천천히 거둠. 칼과 같은 방식으로 길(`SwingPath`)을 팔 모델에 넣고 `FistView`가 따라간다.
- 확인: 자동 검사 477개 통과(주먹 검사를 새 동작에 맞게 고치고 "들고 있던 무기가 그대로 보인다"를 더함 — 둘 다 옛 코드에서 실패하는 것을 먼저 확인). 구역 1에서 칼·소총을 든 채 주먹의 순간 여덟 곳을 실제 조명으로 캡처, 콘솔 오류 0. 앱을 새로 만들었다(211MB).
- 정한 것: 오른손 주먹이 오른쪽에서 나오게 하지 않고 왼손이 왼쪽에서 나오게 했다 — 오른손은 총·칼을 들고 있어서. 피해는 지금처럼 누른 순간에 들어간다.

## 근접 공격을 총으로 때리기·칼로 베기로, 주먹은 없앰 (2026-12-20)

왼손 주먹을 본 Jay: 칼을 든 채 주먹을 쓰는 것은 어색하고, 총을 들었으면 총(개머리판)으로 때리는 것이 맞다. 그래서 바로 앞의 "주먹을 왼손으로"를 다음으로 바꿨다(Jay가 고름: 칼을 들면 F도 칼로 벤다, 주먹은 없앤다).

| 들고 있는 것 | F(근접 공격)를 누르면 |
|---|---|
| 총 | 총으로 때린다. 피해·거리·간격은 그대로(40, 2.2m, 0.6초). 총 모델이 0.36초 동안 살짝 뒤로 빠지며 돌기 시작해, 크게 돌며 앞·안쪽으로 나가 개머리판이 조준점 왼쪽 아래를 치고, 제자리로 돌아온다 |
| 칼 | 칼로 벤다(클릭과 같은 베기, 같은 간격 0.35초). 칼을 꺼내는 동안에는 베지 못한다 |

- 총으로 때리는 동작은 `WeaponViews`의 제자리 휘두르기다(옮김과 돌림을 함께). 전에 있던 "제자리에서 옆으로 돌기"를 대신한다 — 길(`SwingPath`)이 없는 모델이 벨 때도 이 동작을 쓴다.
- 지운 것: `FistView`와 그 검사·프리팹, 주먹 팔 메시(`MarineFistLeft`), 플레이어 프리팹의 주먹 오브젝트, 빌더의 주먹 만들기·좌우 뒤집기.
- 조작법 화면: "주먹 — F" → "근접 공격 — F"(Jay가 고름). 제작진 화면의 Space Marine 쓰임: "칼을 쥔 팔".
- 확인: 자동 검사 474개 통과(새 검사: 총을 휘둘렀다 제자리로, 칼을 든 채 F는 칼 베기 — 옛 코드에서 실패하는 것을 먼저 확인). 구역 1에서 소총으로 때리는 순간 여덟 곳을 실제 조명으로 캡처, 콘솔 오류 0. 앱을 새로 만들었다.
- 남은 것: 총 모델에는 손이 없어 총만 움직인다. 산탄총·유탄 발사기는 같은 동작을 쓰지만 화면으로는 소총만 확인했다.


## 총으로 때릴 때 총을 쥔 팔이 보이게 (2026-12-20)

Jay: 개머리판으로 치는 것은 되는데, 팔이 안 보이고 총만 움직인다.

- 팔: 칼을 쥔 오른팔과 같은 메시(`MarineArmRight`)를 총 세 자루(소총·산탄총·유탄 발사기)의 보기 모델에 붙였다. 새 모델·새 출처는 없다.
- 언제 보이나: **총으로 때리는 동안에만**. 평소에 들고 있을 때와 조준할 때는 전처럼 팔이 없다 — 늘 보이게 하면 산탄총을 조준할 때 손이 눈앞을 크게 가렸다.
- 어떻게 붙나(`GripArm`): 총은 때리는 동안 크게 도는데 팔에는 뼈대가 없다. 그래서 팔을 총에 굳혀 붙이지 않고, 매 프레임 "화면 아래의 팔꿈치 쪽 자리 → 총의 손잡이" 방향으로 팔을 놓고, 팔뚝을 축으로 돌려 쥔 손의 손잡이 방향을 총 손잡이의 방향에 맞춘다. 손은 늘 손잡이에 있고 팔은 화면 아래에서 뻗어 온다. `WeaponViews`가 제자리 휘두르기(총으로 때리기) 동안에만 켠다.
- 빌더 값: 총마다 손잡이 자리와 방향(`WeaponView`의 `gripAt`, `gripUp`), 팔꿈치 쪽 자리 `GunElbowAt (0.12, -0.45, 0.10)`(카메라 기준), 팔 크기 `GunArmScale 0.42`.
- 함께 고친 것: 유탄 발사기 모델이 그동안 앞뒤가 뒤집힌 채 옆으로 누워 있었다(모델의 총구가 −Z, 손잡이 쪽이 −X인데 돌리지 않고 놓았음). 손을 손잡이에 붙이려면 바로 서 있어야 해서 빌더에서 돌려 놓았다. 발사기를 든 모습이 달라졌다.
- 제작진 화면의 Space Marine 쓰임: "칼을 쥔 팔" → "칼과 총을 쥔 팔".
- 확인: 자동 검사 476개 통과(새 검사 둘: 때리는 동안에만 팔이 보인다, 손은 손잡이에 있고 팔은 팔꿈치 쪽에서 뻗는다 — 빈 구현에서 실패하는 것을 먼저 확인). 구역 1에서 세 총으로 때리는 순간 여덟 곳씩을 실제 조명으로 캡처, 콘솔 오류 0. 앱을 새로 만들었다.
- 남은 것: 왼손은 없다(오른손만 손잡이를 쥔다). 평소·조준 때는 총에 손이 없다.

## 산탄총을 넓게, 무리를 잡는 총으로 (2026-12-20)

Jay: 산탄총은 맞는 범위가 너무 좁아서 고르지 않게 된다.

| | 전 | 지금 |
|---|---|---|
| 탄알 수 | 8 | 16 |
| 퍼짐 | 6도 | 10도(조준하면 5도) |
| 탄알 하나의 피해 | 12 | 17 |
| 한 발 최대 피해 | 96 | 272 |

- 처음에는 퍼짐과 탄알 수만 늘렸는데(14개, 10도, 피해 12 그대로) 실제 판에서 재 보니 전보다 덜 잡았다. 돌격 적의 몸이 작아, 넓어진 원에서 탄알이 적 사이로 빠져 한 마리에 5개(피해 50)를 맞히기 어려웠다. 그래서 탄알 3개로 돌격 적(체력 50)이 죽게 피해를 17로 올렸다.
- 잰 방법: 구역 1에서 멈춰 선 돌격 적을 16발씩 쏴 죽은 수를 셈(발수가 적어 대략의 경향). 전 → 지금: 4m 앞 한 마리 14 → 13(16마리 중), 4m 앞에 0.8m 간격으로 나란한 세 마리 14 → 22(48마리 중), 6m 앞 세 마리 7~9 → 23.
- 알고 정한 것: 탄알이 다 맞는 큰 적에게는 훨씬 세다(덩치 큰 적 체력 400이 가까이에서 2발, 전에는 5발). 탄창 6발·예비 탄약 최대 36발은 그대로다.
- 확인: 자동 검사 476개 통과, Jay가 에디터에서 써 보고 정함. 앱을 새로 만들었다.

## 꼬마의 의견 셋: 사라지는 구매, 알 수 없는 아이템, 어두운 화면 (2026-12-20)

### 사 놓은 장비가 사라진다 — 에디터와 앱이 서로의 저장을 덮어썼다

- 무슨 일이었나: 에디터의 ▶와 만든 앱은 같은 저장 파일을 쓴다. 판은 시작할 때 진행 전체를 읽어 기억했다가 끝날 때 그 기억에 결과를 더해 파일 전체를 덮어썼다(수송선의 구매도 같았다). 그래서 둘을 함께 켜 두면 늦게 저장한 쪽이 옛 내용으로 덮어써, 그 사이 다른 쪽에서 산 것과 끝낸 판이 사라졌다.
- 실제로 일어난 일(저장 폴더의 판 기록과 앱 로그로 확인): 12월 20일 아침, 에디터에서 판을 시작해 둔 채로 앱을 켜 세 판을 하고 산탄총·발사기 휴대를 샀다. 10:23에 에디터의 ▶를 멈추자 에디터가 들고 있던 옛 진행이 저장되어 구매가 사라졌다. 판 기록은 25판인데 출동 횟수는 21이고, 사라진 네 판의 샘플 41개도 없다.
- 고친 것: 판의 끝과 구매는 저장하는 순간에 파일을 다시 읽어, 이쪽에서 바뀐 것만 더한다(`SaveStore.SaveChanges`, `Progress.Merge`) — 샘플·출동·해금 단계는 늘거나 준 만큼, 기록은 합치고, 엔딩과 가장 빠른 완주는 좋은 쪽. 파일 전체를 덮어쓰는 저장은 "처음부터 다시"에만 남겼다. 한 번에 하나만 켜면 전과 똑같다.
- 드문 경우: 양쪽에서 같은 장비를 따로 사면 샘플은 양쪽에서 다 빠지고 단계는 최고 단계에서 멈춘다(샘플은 0 아래로 내려가지 않는다).
- 손대지 않은 것: 사라진 네 판의 샘플 41개와 출동 횟수는 되살리지 않았다(Jay의 저장 파일은 건드리지 않는다).
- 확인: 새 검사 여섯(저장소 넷, 판 하나, 수송선 하나, 합치기 하나)이 고치기 전에는 "다른 쪽에서 산 장비가 남는다: 1이어야 하는데 0"으로 실패하고 고친 뒤 통과.

### 적이 떨어뜨리는 아이템이 무엇인지 모르겠다 — 탄약 상자로

- 바닥에 떨어지는 것은 샘플이 아니라 탄약이다(샘플은 적을 잡으면 저절로 쌓인다). 전의 모양(회색 받침에 노란 고리)이 탄약으로 보이지 않아 샘플로 알았다.
- 새 모양(Jay가 셋 중에 고름): 국방색 탄약 상자, 빛나는 노란 띠, 열린 위로 총알 머리 열 개가 두 줄로 보인다. 기본 도형으로 만들어 메시 하나로 합쳤다(`Art/Models/AmmoBox`) — 새 출처 없음. 크기 0.6 × 0.34 × 0.36m, 줍는 범위는 전과 같다.
- 지운 것: 전에 쓰던 소품(Prop_Clamp)에 노란 재질을 잇던 설정.

### 화면이 조금 더 밝았으면 — 그늘을 올렸다

- 어두운 까닭은 빛이 닿지 않는 벽·천장이 거의 검게 나와서였다. 설정의 화면 밝기 막대(밝기 보정)는 이런 곳을 거의 밝히지 못한다.
- 바꾼 것(Jay가 둘 중에 고름): 구역 분위기 넷의 주변 밝기를 1.3배로, 기본 밝기 보정을 +0.8 → +1.0단계로(막대 50%). 막대의 양끝(+0.3, +1.6)은 그대로다. 같은 장면에서 화면 평균 밝기가 약 20% 올랐다.

확인: 자동 검사 483개 통과. 구역 1에서 탄약 상자를 세 거리에 놓고 실제 조명으로 캡처, 콘솔 오류 0. 앱을 새로 만들었다.
