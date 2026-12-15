# 5단계: 마무리 다듬기 — 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Unity 없이 Jay의 Mac에서 `Nestfall.app`을 더블클릭해 켜고, 시작 화면·멈춤 메뉴·설정·조작법을 갖춘 채 엔딩까지 갈 수 있는 게임으로 만든다.

**Architecture:** 새 장면을 만들지 않는다. 수송선 장면 위에 시작 화면을 띄우고, 두 장면(수송선·판)에 멈춤 메뉴·설정 화면을 놓는다. 화면은 지금 화면들처럼 코드로 만든 uGUI(`UiParts`)이고, 화면이 열리면 `Player.SetMenuOpen`으로 조작을 끈다. 설정 값은 PlayerPrefs, 진행은 지금의 `progress.json`, 판 기록은 그 옆의 `runs.log`에 둔다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.7, C#, Input System, uGUI + TextMesh Pro, Unity Test Framework(EditMode·PlayMode), Unity CLI(`~/.unity/bin/unity`).

**Spec:** `docs/superpowers/specs/2026-12-15-stage5-finishing-design.md` (바탕: `docs/superpowers/specs/2026-12-13-colony-shooter-design.md` 5절)

**갈래:** `stage5-finishing`(4단계 갈래 `stage4-look-and-sound` 위, main에 아직 안 합침). 실행은 도우미가 직접(인라인, superpowers:executing-plans). 실행 기록은 `.superpowers/sdd/2026-12-15-stage5-finishing/progress.md`.

## Global Constraints

- Unity 6000.7.0f1, URP. 대상 기기 Jay의 Mac(Apple M5 MacBook Air), 키보드와 마우스. 적 20마리·보스전 초당 60장을 계속 지킨다.
- 화면 글은 한국어. 화면은 지금 화면과 같은 모양: 배경막 검정 알파 0.6, 판 `(0.07, 0.08, 0.09, 0.95)`, 흰 글자, `UiParts.ScreenCanvas/Box/Label/Fill`.
- 화면 글자(설계에서 Jay가 승인한 그대로): 시작 화면 `시작`·`설정`·`나가기`, 제목 `NESTFALL`. 멈춤 메뉴 제목 `멈춤`, 버튼 `계속`·`설정`·`조작법`·`수송선으로 (이번 판 포기)`·`게임 끄기`. 설정 `효과음 크기`·`음악 크기`·`마우스 감도`·`화면` [`전체 화면` | `창`]·`돌아가기`·`처음부터 다시`, 확인 질문 `지금까지의 진행(샘플·해금·기록)을 백업하고 처음부터 시작할까요?` [`예` | `아니요`]. 깨어남 글 `구역 {0}에서 철수`·`둥지 중심에서 철수`. **여기 없는 새 이름이 화면에 필요하면 후보를 보여 Jay가 고르게 한다.**
- 새로 뜬 화면은 0.4초 동안 입력을 무시한다(지금 화면들과 같다).
- 도메인 다시 읽기가 꺼져 있으므로 정적 값은 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`으로 재생마다 되돌린다.
- 검사와 확인은 Jay의 저장 파일·PlayerPrefs에 쓰지 않는다: 검사는 `Store = null` 또는 임시 폴더, 설정은 검사용 접두사(`"Test."`로 시작)를 쓰고 TearDown에서 지운다. 재생 확인은 `AgentScripts/playcheck.sh`로만.
- 다시 컴파일·검사·장면 조립 전에 `AgentScripts/wait-idle.sh`(Jay가 재생 중이면 기다림). 검사는 다시 컴파일하지 않으므로 고친 뒤 `AgentScripts/recompile.sh` 먼저.
- 글꼴 자산(`NotoSansKR-Bold SDF.asset`, `LiberationSans SDF.asset`)은 커밋에서 빼고(`git reset -q -- <파일>`) git으로 되돌리지 않는다.
- Task마다 커밋하고 바로 push. main 합치기·강제 push·PR은 Jay가 요청할 때만. 커밋 끝줄 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Jay에게 Unity 화면 작업을 시키지 않는다.

## Review Focus

1. 다른 화면(안내 글·장비·기록·설정·조작법)을 **닫은 바로 그 Esc**가 멈춤 메뉴를 열거나 닫는다 → 그 프레임의 Esc는 그 화면만 닫아야 한다. (Task 6 `Esc_that_closes_a_ship_screen_does_not_open_the_pause_menu`, `Esc_that_closes_settings_keeps_the_pause_menu`)
2. 멈춤 메뉴에서 **수송선으로·게임 끄기**로 나간 뒤 시간이 멈춘 채(`timeScale 0`) 다음 장면이 열린다 → 나가기 전에 시간을 되돌린다. (Task 6 `Abandon_from_pause_restores_time_and_retreats`)
3. **죽거나 이긴 직후**(수송선으로 넘어가기 전 2초, 엔딩 중) 에디터 멈춤·Cmd+Q로 끈다 → 판이 두 번 기록되면 안 된다(출동 수·runs.log 한 번). (Task 4 `Quit_after_the_run_ended_records_nothing_more`)
4. 소리를 **0%**로 두고 다시 켠다 → "값 없음"으로 읽혀 100%가 되면 안 된다. (Task 1 `Zero_volume_is_kept`)
5. 이름을 바꾼 뒤 **새 위치에 이미 진행이 있다**(Jay가 한 번 켠 뒤) → 옛 파일로 덮어쓰면 안 된다. (Task 9 `Old_save_is_not_copied_over_a_newer_one`)

## 파일 구조

| 파일 | 맡은 일 | Task |
|---|---|---|
| `Colony/Assets/Game/Runtime/Flow/GameSettings.cs` (새) | 효과음·음악 크기, 화면 모드, 감도 저장 키. PlayerPrefs에 읽고 쓰고 소리 장치에 반영 | 1 |
| `Colony/Assets/Game/Runtime/Audio/MusicPlayer.cs` | 음악 크기가 재생 중인 곡에도 바로 반영 | 1 |
| `Colony/Assets/Game/Runtime/Ui/SettingsScreen.cs` (새) | 설정 화면(막대 3개, 화면 모드, 처음부터 다시 + 확인) | 2 |
| `Colony/Assets/Game/Core/ControlsText.cs` (새) | 조작법 표와 화면 글 | 3 |
| `Colony/Assets/Game/Runtime/Player/PlayerControls.cs` | 실제 입력 경로 목록(`BindingPaths`) | 3 |
| `Colony/Assets/Game/Core/Progress.cs` | `RunResult.Abandoned` | 4 |
| `Colony/Assets/Game/Core/RunLogLine.cs` (새) | runs.log 한 줄 만들기(순수 함수) | 4 |
| `Colony/Assets/Game/Runtime/Flow/RunLog.cs` (새) | runs.log에 덧붙이기(저장 파일 옆) | 4 |
| `Colony/Assets/Game/Runtime/Flow/RunDirector.cs` | 포기, 끌 때 저장, 판 기록 | 4 |
| `Colony/Assets/Game/Runtime/Flow/GameExit.cs` (새) | 게임 끄기(에디터면 재생 멈춤) | 5 |
| `Colony/Assets/Game/Runtime/Ui/TitleScreen.cs` (새) | 시작 화면 | 5 |
| `Colony/Assets/Game/Runtime/Ship/ShipDirector.cs` | 시작 화면 → 출동 안내 → 조작법, 철수 글, 처음부터 다시, 멈춘 동안 단말기 끄기 | 4·5·6 |
| `Colony/Assets/Game/Runtime/Flow/SaveStore.cs` | 백업, 옛 이름 위치에서 옮기기 | 5·9 |
| `Colony/Assets/Game/Runtime/Ui/PauseMenu.cs` (새) | 멈춤 메뉴 | 6 |
| `Colony/Assets/Game/Runtime/Player/Player.cs` | `MenuOpen`·`MenuClosedThisFrame`, Esc로 마우스 풀기 없앰 | 6 |
| `Colony/AgentScripts/ShipBuilder.cs`, `RunBuilder.cs` | 두 장면에 메뉴 놓기(`AddMenus`) | 7 |
| `Colony/AgentScripts/checks/menus.cs` (새) | 실제 장면에서 메뉴 한 바퀴 | 7 |
| `Colony/AgentScripts/playcheck.sh` | 시작 화면을 저장 위치를 바꾼 뒤 "시작"으로 넘김 | 5 |
| `Colony/Assets/Game/Core/Unlocks.cs`, `Colony/AgentScripts/ArenaBuilder.cs` | 해금 값·구역 정리 샘플 | 8 |
| `Colony/AgentScripts/ReleaseBuild.cs` (새), `docs/release/열기 전에 읽어 주세요.txt` (새) | 이름 바꾸기, Universal 실행 파일, 안내 파일 | 9 |

검사 파일은 `Colony/Assets/Tests/EditMode/`(Core)와 `Colony/Assets/Tests/PlayMode/`(Game). PlayMode 검사의 조립은 `TestRig`와 각 검사의 Setup을 따른다.

## 쓰는 스킬

| 언제 | 스킬 |
|---|---|
| 모든 Task | superpowers:executing-plans(실행), superpowers:test-driven-development(실패하는 검사 먼저) |
| Task 2·5·6 화면 만들기 | unity:ui-ugui(uGUI 슬라이더·버튼을 코드로 만들 때 참고) |
| Task 7·9 장면 조립·빌드 | unity:unity-cli |
| 막히는 버그 | demiurge:debug |
| 끝난 뒤 | 브랜치 전체 리뷰(가장 강한 모델의 새 리뷰어, superpowers:requesting-code-review) |

## 공통 명령

```bash
cd /Users/jay/workspace/nestfall/Colony
bash AgentScripts/wait-idle.sh && bash AgentScripts/recompile.sh
bash AgentScripts/run-tests.sh all        # 끝줄: tests: total=N passed=N failed=0
bash AgentScripts/playcheck.sh AgentScripts/checks/<파일>.cs [초] [캡처.png]
```

알려진 흔들림: `ShipTests.E_closes_the_screen_without_reopening_it`(InputSystem statePtr ArgumentNullException)는 다시 돌리면 통과한다. 그 외 실패는 진짜다.

---

### Task 1: 설정 값의 저장과 바로 반영

**Files:**
- Create: `Colony/Assets/Game/Runtime/Flow/GameSettings.cs`
- Modify: `Colony/Assets/Game/Runtime/Audio/MusicPlayer.cs`
- Test: `Colony/Assets/Tests/PlayMode/GameSettingsTests.cs` (새), `Colony/Assets/Tests/PlayMode/MusicTests.cs`

**Interfaces:**
- Consumes: `SoundBoard.SfxVolume`(static float), `MusicPlayer.Volume`(static float)
- Produces:
  - `public sealed class GameSettings` — `GameSettings(string prefix)`, `public const string DefaultPrefix = "Colony."`, `public static GameSettings Default { get; set; }`(처음 읽을 때 `new GameSettings(DefaultPrefix)`, SubsystemRegistration에서 null로)
  - `float SfxPercent { get; set; }` — 0~1로 자름, 기본 1, 키 `prefix + "SfxVolume"`. set이면 저장하고 `SoundBoard.SfxVolume = value`
  - `float MusicPercent { get; set; }` — 0~1, 기본 1, 키 `prefix + "MusicVolume"`. set이면 저장하고 `MusicPlayer.Volume = MusicPlayer.FullVolume * value`
  - `bool Fullscreen { get; set; }` — 기본 true, 키 `prefix + "Fullscreen"`(0/1 int). set은 저장만
  - `string SensitivityKey => prefix + "MouseSensitivity"` (Default에서 `"Colony.MouseSensitivity"` = 지금 `Player.sensitivityKey`와 같은 키), `void SaveSensitivity(float value)`
  - `void Apply()` — 두 크기를 소리 장치에 넣는다. `void ApplyScreen()` — 에디터가 아니고 키가 있을 때만 `Screen.SetResolution`(전체: `Screen.currentResolution` 크기 + `FullScreenMode.FullScreenWindow`, 창: 1600×900 `Windowed`). `void DeleteAll()` — 이 접두사의 키 4개를 지운다(검사 정리용)
  - `MusicPlayer.FullVolume = 0.5f` (public const, 지금의 기본 크기)

- [x] **Step 1: 실패하는 검사 쓰기** — `GameSettingsTests`(접두사 `"Test.Settings."`, SetUp·TearDown에서 `DeleteAll()`, TearDown에서 `SoundBoard.SfxVolume = 1f; MusicPlayer.Volume = MusicPlayer.FullVolume;`)

```csharp
[Test] public void Default_volumes_are_full() { var s = new GameSettings(Prefix); Assert.AreEqual(1f, s.SfxPercent); Assert.AreEqual(1f, s.MusicPercent); Assert.IsTrue(s.Fullscreen); }
[Test] public void Volumes_are_kept() { var s = new GameSettings(Prefix); s.SfxPercent = 0.3f; s.MusicPercent = 0.6f; s.Fullscreen = false;
    var again = new GameSettings(Prefix); Assert.AreEqual(0.3f, again.SfxPercent, 0.001f); Assert.AreEqual(0.6f, again.MusicPercent, 0.001f); Assert.IsFalse(again.Fullscreen); }
[Test] public void Zero_volume_is_kept() { new GameSettings(Prefix).SfxPercent = 0f; Assert.AreEqual(0f, new GameSettings(Prefix).SfxPercent); }
[Test] public void Volumes_reach_the_sound_players() { var s = new GameSettings(Prefix); s.SfxPercent = 0.4f; s.MusicPercent = 0.5f;
    Assert.AreEqual(0.4f, SoundBoard.SfxVolume, 0.001f); Assert.AreEqual(0.25f, MusicPlayer.Volume, 0.001f); }
[Test] public void Values_outside_0_to_1_are_clamped() { var s = new GameSettings(Prefix); s.SfxPercent = 1.5f; Assert.AreEqual(1f, s.SfxPercent); s.MusicPercent = -0.2f; Assert.AreEqual(0f, s.MusicPercent); }
[Test] public void Default_sensitivity_key_is_the_players() { Assert.AreEqual("Colony.MouseSensitivity", GameSettings.Default.SensitivityKey); }
```

`MusicTests`에 더한다: `[UnityTest] Volume_change_reaches_the_playing_track` — Ship 곡을 틀고 페이드가 끝날 때까지(실제 시간 1.2초) 기다린 뒤 `MusicPlayer.Volume = 0.1f`, 한 프레임 뒤 재생 중인 AudioSource의 `volume`이 0.1(오차 0.001). AudioSource를 찾는 법은 이 파일의 다른 검사를 따른다.

- [x] **Step 2: 실패 확인** — `recompile.sh` → 컴파일 오류(GameSettings 없음). 클래스 뼈대만 두고 다시 돌리면 위 검사들과 `Volume_change_reaches_the_playing_track`이 FAIL.
- [x] **Step 3: 구현** — `GameSettings`(PlayerPrefs `HasKey`로 "값 없음"과 0을 구별). `MusicPlayer.Update`는 페이드가 끝난 뒤에도 매 프레임 `_playing.volume = Volume * _progress`를 넣는다(페이드 중의 `_fading` 처리는 그대로). `MusicPlayer` 맨 위 주석의 "곡이 바뀔 때만 반영" 같은 옛 설명이 있으면 고친다.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"설정 값 저장(효과음·음악 크기, 화면 모드), 음악 크기 바로 반영"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`, 새 검사 7개가 목록에 있다.

---

### Task 2: 설정 화면

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/SettingsScreen.cs`
- Test: `Colony/Assets/Tests/PlayMode/SettingsScreenTests.cs` (새, `InputTestFixture`)

**Interfaces:**
- Consumes: Task 1 `GameSettings`(SfxPercent, MusicPercent, Fullscreen, SaveSensitivity, ApplyScreen), `PlayerLook.Sensitivity`·`SetSensitivity(float)`, `MouseSensitivity.Min`(0.05)·`Max`(2)
- Produces (`public sealed class SettingsScreen : MonoBehaviour`, 캔버스 sortingOrder 60, clickable):
  - `void Show(GameSettings settings, PlayerLook look, Action onStartOver, Action onClosed)` — `onStartOver`가 null이면 `처음부터 다시`를 숨긴다. 열 때 막대·화면 모드를 지금 값으로 맞춘다(화면 모드는 `settings.Fullscreen`)
  - `bool IsOpen`, `bool StartOverVisible`, `bool ConfirmOpen`, `float SfxValue`, `float MusicValue`, `float SensitivityValue`, `bool FullscreenSelected`
  - `void SetSfx(float)`, `void SetMusic(float)`, `void SetSensitivity(float)`(look에 넣고 `settings.SaveSensitivity(look.Sensitivity)`), `void SetFullscreen(bool)`(`settings.Fullscreen = v; settings.ApplyScreen()`)
  - `void AskStartOver()`, `void AnswerStartOver(bool yes)`(예면 확인 판을 닫고 `onStartOver`를 한 번 부른다), `void Close()`(한 번만 `onClosed`)
  - 막대를 끌면 위 Set 함수를 부른다. Esc: 확인 판이 열려 있으면 `AnswerStartOver(false)`, 아니면 `Close()`. 둘 다 열린 지 0.4초 안이면 무시. 감도 막대 오른쪽에 지금 값(소수 둘째 자리), 소리 막대 오른쪽에 `{0}%`.

- [x] **Step 1: 실패하는 검사 쓰기** — 플레이어는 `TestRig.MakePlayer(root, Vector3.zero, sensitivityKey: "Test.Settings.Look")`, 설정은 `new GameSettings("Test.Settings.")`, TearDown에서 `DeleteAll()`과 `PlayerPrefs.DeleteKey("Test.Settings.Look")`, 소리 정적 값 되돌림.

```csharp
Show_reads_the_current_values            // SfxPercent 0.3, MusicPercent 0.7, look.SetSensitivity(0.8) → Show → SfxValue 0.3, MusicValue 0.7, SensitivityValue 0.8 (오차 0.001)
Moving_a_slider_saves_and_applies        // SetSfx(0.2) → settings.SfxPercent 0.2, SoundBoard.SfxVolume 0.2; SetMusic(0.4) → MusicPlayer.Volume 0.2
Sensitivity_slider_moves_the_look_and_is_saved  // SetSensitivity(1.5) → look.Sensitivity 1.5, PlayerPrefs.GetFloat(settings.SensitivityKey) 1.5
Sensitivity_slider_is_limited            // SetSensitivity(5) → 2; SetSensitivity(0) → 0.05
Fullscreen_choice_is_saved               // SetFullscreen(false) → FullscreenSelected false, new GameSettings(prefix).Fullscreen false
Start_over_is_hidden_without_a_handler   // Show(..., onStartOver: null, ...) → StartOverVisible false
Start_over_asks_first_and_no_keeps_everything   // AskStartOver → ConfirmOpen; AnswerStartOver(false) → !ConfirmOpen, 부른 수 0, IsOpen
Start_over_yes_calls_the_handler_once    // AskStartOver; AnswerStartOver(true); AnswerStartOver(true) → 부른 수 1
Esc_closes_the_question_before_the_screen       // 실제 시간 0.5초 뒤 AskStartOver, Esc → !ConfirmOpen && IsOpen; 0.5초 뒤 Esc → !IsOpen, onClosed 1번
Esc_right_after_opening_is_ignored       // Show 직후 Esc → IsOpen
```

- [x] **Step 2: 실패 확인** — `recompile.sh` 후 `run-tests.sh playmode` → 위 검사 FAIL(뼈대만 둔 상태).
- [x] **Step 3: 구현** — uGUI `Slider`를 코드로 만든다(배경·채움·손잡이, `UiParts.Box`). 화면 모드는 버튼 두 개(고른 쪽 밝게). 확인 판은 같은 캔버스 안의 판 하나(`예`·`아니요`). 판 크기·색은 `ArmoryScreen`과 어울리게.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"설정 화면: 효과음·음악 크기, 마우스 감도, 화면 모드, 처음부터 다시(한 번 더 물음)"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`.

---

### Task 3: 조작법 글

**Files:**
- Create: `Colony/Assets/Game/Core/ControlsText.cs`
- Modify: `Colony/Assets/Game/Runtime/Player/PlayerControls.cs`
- Test: `Colony/Assets/Tests/EditMode/ControlsTextTests.cs` (새), `Colony/Assets/Tests/PlayMode/PlayerControlsTests.cs` (새)

**Interfaces:**
- Produces:
  - `public static class ControlsText` — `const string Title = "조작법"`, `IReadOnlyList<(string Action, string Keys)> Rows`, `string Body`
  - `Body`: 한 줄에 두 항목씩(둘째 항목은 TMP `<pos=50%>`로 가운데부터), 마지막 줄은 하나 → 6줄. 항목 모양 `"{Action}  <b>{Keys}</b>"`
  - `PlayerControls.BindingPaths` — `IEnumerable<string>`, 이 클래스가 만든 InputAction들의 모든 binding `path`(합성 바인딩의 부분 포함)

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// EditMode ControlsTextTests
[Test] public void Rows_match_the_design() => CollectionAssert.AreEqual(new[] {
    ("이동","W A S D"),("조준","마우스"),("사격","왼쪽 클릭"),("재장전","R"),("대시","Shift"),("점프","Space"),
    ("근접 공격","F"),("무기 바꾸기","1 · 2 · 3"),("사용","E"),("마우스 감도","- / ="),("멈춤","Esc") }, ControlsText.Rows);
[Test] public void Body_is_six_lines() => Assert.AreEqual(6, ControlsText.Body.Split('\n').Length);
[Test] public void Body_shows_every_row() { foreach (var row in ControlsText.Rows) { StringAssert.Contains(row.Action, ControlsText.Body); StringAssert.Contains(row.Keys, ControlsText.Body); } }

// PlayMode PlayerControlsTests
[Test] public void Controls_page_keys_are_the_real_bindings() {
    using var controls = new PlayerControls(); var paths = controls.BindingPaths.ToList();
    foreach (var p in new[] { "<Keyboard>/w","<Keyboard>/a","<Keyboard>/s","<Keyboard>/d","<Mouse>/leftButton","<Keyboard>/r","<Keyboard>/leftShift",
        "<Keyboard>/space","<Keyboard>/f","<Keyboard>/1","<Keyboard>/2","<Keyboard>/3","<Keyboard>/minus","<Keyboard>/equals" })
        CollectionAssert.Contains(paths, p); }
```

- [x] **Step 2: 실패 확인** — `recompile.sh` → 컴파일 오류(없는 이름). 뼈대 뒤 EditMode 3개 FAIL.
- [x] **Step 3: 구현** — 표는 설계 4절 그대로.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"조작법 글(실제 입력 설정과 맞춤)"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`.

---

### Task 4: 판 기록, 판 포기, 끌 때 저장

**Files:**
- Modify: `Colony/Assets/Game/Core/Progress.cs`, `Colony/Assets/Game/Runtime/Flow/RunDirector.cs`, `Colony/Assets/Game/Runtime/Ship/ShipDirector.cs`
- Create: `Colony/Assets/Game/Core/RunLogLine.cs`, `Colony/Assets/Game/Runtime/Flow/RunLog.cs`
- Test: `Colony/Assets/Tests/EditMode/RunLogLineTests.cs` (새), `Colony/Assets/Tests/PlayMode/RunDirectorTests.cs`, `Colony/Assets/Tests/PlayMode/ShipTests.cs`

**Interfaces:**
- Consumes: `TimeText.Clock(float)`(m:ss), `RunDirector.ZoneSeconds`, `player.Stats.Owned`, `GameLoop.Restart()`
- Produces:
  - `RunResult.Abandoned { get; set; }` (bool). `Progress.RecordRun`은 전사와 같게 센다(바꾸지 않음)
  - `public sealed class RunSnapshot` (Core) — `IReadOnlyList<float> ZoneSeconds`, `IReadOnlyList<string> Upgrades`(`"QuickBolt×2"`, 1개면 `"LightGear"`), `IReadOnlyList<string> Weapons`(무기 자산 이름), `int Health`, `int MaxHealth`, `IReadOnlyList<string> Ammo`(`"{무기} {탄창}+{여분}"`)
  - `RunLogLine.Format(DateTime at, RunResult result, RunSnapshot snapshot) → string`, `RunLogLine.StartOver(DateTime at) → string`
  - `RunLog.FileName = "runs.log"`, `RunLog.Append(SaveStore store, string line)` — `store`가 null이면 아무것도 안 함. 저장 파일과 같은 폴더에 한 줄 덧붙임. 입출력 오류는 `Debug.LogWarning`만
  - `RunDirector.Abandon()` — 판이 진행 중이면 `SaveAsAbandoned()` 후 `loop.Restart()`. `RunDirector.SaveAsAbandoned()` — 판이 진행 중일 때만(시작 전·끝난 뒤는 아무 일도 없음) 보급품 화면을 닫고 `Abandoned = true`로 끝낸다(저장·기록, 수송선으로 가지는 않음). `OnApplicationQuit()`은 `SaveAsAbandoned()`
  - `Finish`가 결과를 저장한 뒤 `RunLog.Append(Store, RunLogLine.Format(DateTime.Now, Result, snapshot))`
  - 깨어남 글 첫 줄: Abandoned면 `구역 {0}에서 철수` / AtNestCore면 `둥지 중심에서 철수`

줄 형식(탭으로 나눔): `yyyy-MM-dd HH:mm:ss` · 결과(`전사`|`승리`|`철수`) · 도달(`구역 N`|`둥지 중심`) · 전체 시간 · `구역별 a,b,…` · `샘플 N` · `강화 …`|`강화 없음` · `무기 …`|`무기 없음` · `체력 h/max` · `탄약 …`|`탄약 없음`. 새로 시작 줄: `yyyy-MM-dd HH:mm:ss\t새로 시작`.

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// EditMode RunLogLineTests — at = new DateTime(2026, 12, 15, 21, 4, 5)
Died_run_line  // result {Depth 4, Seconds 751, Samples 63}, snapshot {ZoneSeconds [80,105,130], Upgrades ["QuickBolt×2","LightGear"], Weapons ["Rifle","Shotgun"], Health 0, MaxHealth 120, Ammo ["Rifle 12+90","Shotgun 4+16"]}
  // == "2026-12-15 21:04:05\t전사\t구역 4\t12:31\t구역별 1:20,1:45,2:10\t샘플 63\t강화 QuickBolt×2,LightGear\t무기 Rifle,Shotgun\t체력 0/120\t탄약 Rifle 12+90,Shotgun 4+16"
Outcomes_read_won_and_retreat   // Won → 2번째 칸 "승리"; Abandoned → "철수"; AtNestCore(Depth 10) → 3번째 칸 "둥지 중심"
Empty_lists_read_none           // 빈 Upgrades/Weapons/Ammo/ZoneSeconds → "강화 없음", "무기 없음", "탄약 없음", "구역별 없음"
Start_over_line                 // == "2026-12-15 21:04:05\t새로 시작"
Line_has_no_newline             // Format 결과에 '\n' 없음

// PlayMode RunDirectorTests (이 파일의 판 조립을 쓴다; loop.RestartAction은 세는 가짜)
Abandon_counts_as_a_retreat         // Begin → Abandon() → Result.Abandoned, !Result.Won, Progress.Sorties 1, 다시 시작 1번
Abandon_twice_records_once          // Abandon 두 번 → Sorties 1, RunFinished 1번
Quit_after_the_run_ended_records_nothing_more  // 플레이어 전사 → SaveAsAbandoned() → !Result.Abandoned, Sorties 1
Quit_before_the_run_began_does_nothing          // Begin 전 SaveAsAbandoned() → Result null
Run_end_appends_one_log_line        // Store = new SaveStore(<임시 폴더>/progress.json); 전사 → <임시 폴더>/runs.log가 1줄, "\t전사\t구역 1\t" 포함. 임시 폴더는 TearDown에서 지움
// PlayMode ShipTests
Retreat_wake_text                   // Begin(progress, new RunResult { Abandoned = true, Depth = 3 }) → 글 첫 줄 "구역 3에서 철수"; { Abandoned = true, Depth = 10, AtNestCore = true } → "둥지 중심에서 철수"
```

- [x] **Step 2: 실패 확인** — `recompile.sh` → 컴파일 오류. 뼈대 뒤 위 검사 FAIL.
- [x] **Step 3: 구현** — 스냅숏은 `Finish`에서 플레이어로부터 만든다. 끝난 판(`Result != null`)이면 `SaveAsAbandoned`는 아무것도 안 한다.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"판 기록(runs.log), 판 포기, 판 도중에 꺼도 포기처럼 저장"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`.

---

### Task 5: 시작 화면과 수송선 흐름, 처음부터 다시

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/TitleScreen.cs`, `Colony/Assets/Game/Runtime/Flow/GameExit.cs`
- Modify: `Colony/Assets/Game/Runtime/Ship/ShipDirector.cs`, `Colony/Assets/Game/Runtime/Flow/SaveStore.cs`, `Colony/AgentScripts/playcheck.sh`
- Test: `Colony/Assets/Tests/PlayMode/TitleScreenTests.cs` (새), `ShipTests.cs`, `SaveStoreTests.cs`

**Interfaces:**
- Consumes: Task 1 `GameSettings.Default`(Apply, ApplyScreen), Task 2 `SettingsScreen.Show`, Task 3 `ControlsText.Title/Body`, Task 4 `RunLog.Append`, `RunLogLine.StartOver`
- Produces:
  - `GameExit.Quit()` — 에디터면 `UnityEditor.EditorApplication.isPlaying = false`(`#if UNITY_EDITOR`), 아니면 `Application.Quit()`
  - `public sealed class TitleScreen : MonoBehaviour` (sortingOrder 40, clickable) — `enum Choice { Start, Settings, Quit }`, `static bool ShownThisLaunch`(public `static void ResetOnPlay()`, SubsystemRegistration), `bool IsOpen`, `string ButtonText(Choice)`, `void Show(Action<Choice> onChoose)`(ShownThisLaunch = true), `void Choose(Choice)`(지연 없이: 닫고 한 번 알림), `void Press(Choice)`(버튼 경로: 열린 지 0.4초 안이면 무시, 아니면 Choose). 배경막은 검정 알파 0.75(수송선 실내가 어둡게 비침), 제목 `NESTFALL`
  - `ShipDirector` 직렬화 `TitleScreen title`, `SettingsScreen settings` 추가. `Action QuitAction { get; set; } = GameExit.Quit`, `Action ReloadAction { get; set; } = SceneFlow.LoadShip`, `bool TitleOpen`
  - `ShipDirector.Open(Func<Progress> load, RunResult last)` — `title`이 있고 이번 실행에 아직 안 보였으면 시작 화면(플레이어 비무장·메뉴 열림), "시작"에서 `Begin(load(), last)`; 아니면 바로 `Begin(load(), last)`. **진행은 "시작"을 누를 때 읽는다.** `Start()`는 `Store = SaveStore.Default; GameSettings.Default.Apply(); GameSettings.Default.ApplyScreen(); MusicPlayer.Play(Ship); Open(() => Store.Load(), last)`
  - 시작 화면 "설정": `settings.Show(GameSettings.Default, player.Look, StartOver, 닫히면 시작 화면 다시)`. "나가기": `QuitAction()`
  - `Begin`: 지난 판이 없고 출동 0번이면 출동 안내 → 닫으면 조작법(`ControlsText.Title`, `ControlsText.Body`) → 닫으면 조작 시작
  - `ShipDirector.StartOver()` — `Store?.Backup(DateTime.Now)`(예외면 `Debug.LogError` 후 **아무것도 바꾸지 않고** 끝), `Store?.Save(new Progress())`, `RunLog.Append(Store, RunLogLine.StartOver(DateTime.Now))`, `ReloadAction()`
  - `SaveStore.Backup(DateTime at) → string` — 파일이 있으면 같은 폴더에 `progress.backup-yyyyMMdd-HHmmss.json`으로 복사(이미 있으면 `-2`, `-3` …)하고 그 경로, 없으면 null
  - `playcheck.sh`의 저장 위치 바꾸는 eval 끝에 더한다: `foreach (var title in FindObjectsByType<Colony.Game.TitleScreen>(...)) if (title.IsOpen) title.Choose(Colony.Game.TitleScreen.Choice.Start);` — 저장 위치를 바꾼 **뒤**라 수송선은 임시(처음 상태) 진행을 읽는다

- [x] **Step 1: 실패하는 검사 쓰기** — ShipTests Setup에 `TitleScreen`·`SettingsScreen`을 만들어 연결하고 `TitleScreen.ResetOnPlay()`, `_ship.QuitAction`·`ReloadAction`은 세는 가짜. 기존 검사는 `Begin`을 바로 부르므로 그대로 둔다.

```csharp
// TitleScreenTests
Shows_three_choices                 // ButtonText(Start/Settings/Quit) == "시작"/"설정"/"나가기"
Choose_reports_once_and_closes      // Choose(Start) 두 번 → 알림 1번, !IsOpen
Press_right_after_opening_is_ignored // Show 직후 Press(Start) → IsOpen; 실제 시간 0.5초 뒤 Press(Start) → !IsOpen
Showing_marks_this_launch           // ResetOnPlay → !ShownThisLaunch; Show → ShownThisLaunch
// ShipTests
Title_comes_first_and_progress_loads_on_start  // Open(() => { loads++; return new Progress(); }, null) → title.IsOpen, loads 0; title.Choose(Start) → loads 1, 안내 제목 Story.BriefingTitle
Title_shows_once_per_launch         // Open → Choose(Start); 다시 Open → !title.IsOpen, 안내가 바로 뜸
First_launch_shows_controls_after_briefing     // Begin(new Progress(), null) → 안내 Close → message.TitleText "조작법" → Close → !ScreenOpen
Returning_player_skips_controls     // 출동 1번인 진행으로 Begin → 깨어남 글 Close → !ScreenOpen
Title_settings_return_to_title      // Choose(Settings) → settings.IsOpen, !title.IsOpen; settings.Close() → title.IsOpen
Title_quit_calls_quit               // Choose(Quit) → 끄기 1번
Start_over_backs_up_and_resets      // Store = 임시 SaveStore, 샘플 169인 진행 저장 → StartOver() → backup 파일 1개(내용에 "samples": 169), Store.Load()의 Samples 0·Sorties 0, ReloadAction 1번, runs.log 마지막 줄이 "\t새로 시작"으로 끝남
// SaveStoreTests
Backup_copies_the_file              // 이름이 ^progress\.backup-\d{8}-\d{6}\.json$, 내용이 원본과 같음
Backup_without_a_file_returns_null
Two_backups_in_the_same_second_are_both_kept   // 같은 at으로 두 번 → 서로 다른 두 파일
```

- [x] **Step 2: 실패 확인** — `recompile.sh` → 컴파일 오류. 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — 위 인터페이스대로. `playcheck.sh` 수정. 처음 상태(출동 0번)에서 출동 안내를 닫고 바로 단말기로 가던 기존 검사와 확인 스크립트는 이제 조작법이 한 장 더 뜨므로 그것도 닫게 고친다: `grep -n "new Progress()" Colony/Assets/Tests/PlayMode/ShipTests.cs`, `grep -ln "message.Close" Colony/AgentScripts/checks/*.cs`.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`.
- [x] **Step 5: 커밋·push** — `"시작 화면, 출동 안내 뒤 조작법, 처음부터 다시(백업)"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`. (장면에 놓기는 Task 7)

---

### Task 6: 멈춤 메뉴

**Files:**
- Create: `Colony/Assets/Game/Runtime/Ui/PauseMenu.cs`
- Modify: `Colony/Assets/Game/Runtime/Player/Player.cs`, `Colony/Assets/Game/Runtime/Ship/ShipDirector.cs`
- Test: `Colony/Assets/Tests/PlayMode/PauseMenuTests.cs` (새, `InputTestFixture`), `ShipTests.cs`, `RunDirectorTests.cs`

**Interfaces:**
- Consumes: Task 2 `SettingsScreen`, Task 3 `ControlsText`, Task 4 `RunDirector.Abandon()`·`SaveAsAbandoned()`, Task 5 `GameExit.Quit`·`ShipDirector.StartOver`, `MessageScreen.Show/Close/IsOpen`
- Produces:
  - `Player.MenuOpen => _menuOpen`, `Player.MenuClosedThisFrame => Time.frameCount == _menuClosedFrame`. `UpdateCursorLock`에서 Esc로 마우스를 푸는 부분을 없앤다(클릭으로 다시 잠그기는 둔다)
  - `public sealed class PauseMenu : MonoBehaviour` (sortingOrder 50, clickable) — 직렬화 `Player player`, `SettingsScreen settings`, `MessageScreen controls`, `RunDirector run`(수송선에서는 null), `ShipDirector ship`(판에서는 null)
  - `enum Choice { Resume, Settings, Controls, Abandon, Quit }`, `bool IsOpen`, `bool AbandonVisible => run != null`, `bool Visible`(하위 화면이 열린 동안 false), `Action QuitAction { get; set; } = GameExit.Quit`, `GameSettings Settings { get; set; }`(기본 `GameSettings.Default`)
  - `bool CanOpen => player.ControlEnabled && !player.MenuOpen && !player.MenuClosedThisFrame`
  - `void Open()` — 지금 `Time.timeScale`을 기억하고 0, `player.SetMenuOpen(true)`. `void Close()` — 기억한 값으로 되돌리고 `player.SetMenuOpen(false)`. `void Choose(Choice)`: Resume → Close; Settings → `settings.Show(Settings, player.Look, ship != null ? ship.StartOver : null, 다시 보이기)`; Controls → `controls.Show(ControlsText.Title, ControlsText.Body, 다시 보이기)`; Abandon → `Close(); run.Abandon()`; Quit → `Close(); run?.SaveAsAbandoned(); QuitAction()`
  - `Update`: Esc가 눌렸을 때 — 열려 있고 하위 화면이 없고 이번 프레임에 하위 화면이 닫히지 않았으면 Close; 닫혀 있고 `CanOpen`이면 Open. 버튼은 열린 지 0.4초 안이면 무시
  - `ShipDirector.Update`: `player.MenuOpen`인 동안 단말기 쓰기(`interactor.Enabled`)를 끈다

- [x] **Step 1: 실패하는 검사 쓰기**

```csharp
// PauseMenuTests (TestRig 플레이어 + SettingsScreen + MessageScreen, QuitAction은 세는 가짜, TearDown에서 Time.timeScale = 1)
Esc_opens_and_closes_the_pause_menu   // Esc → IsOpen, timeScale 0, Cursor.lockState None, !player.ControlEnabled; 실제 0.5초 뒤 Esc → !IsOpen, timeScale 1, ControlEnabled
Esc_does_not_open_over_another_screen // player.SetMenuOpen(true) 뒤 Esc → !IsOpen
Esc_does_not_open_after_death         // player.SetControlEnabled(false) 뒤 Esc → !IsOpen
Resume_click_does_not_fire            // 마우스 왼쪽을 누른 채 Choose(Resume) → 몇 프레임 동안 탄창 그대로; 뗐다 누르면 쏨 (SupplyScreen 검사의 같은 패턴을 따름)
Controls_choice_shows_the_controls_page // Choose(Controls) → controls.IsOpen, TitleText "조작법", !Visible; controls.Close() → Visible, IsOpen
Esc_that_closes_settings_keeps_the_pause_menu // Choose(Settings), 0.5초 뒤 Esc → !settings.IsOpen, IsOpen
Abandon_is_only_in_a_run              // run null → !AbandonVisible
Quit_on_the_ship_just_quits           // Choose(Quit) → 끄기 1번, timeScale 1
// RunDirectorTests (판 조립에 PauseMenu를 붙임)
Abandon_from_pause_restores_time_and_retreats // Open → Choose(Abandon) → timeScale 1, Result.Abandoned, 다시 시작 1번
Quit_in_a_run_saves_first             // Open → Choose(Quit) → Result.Abandoned, 끄기 1번
// ShipTests (수송선 조립에 PauseMenu를 붙임, ship 연결)
Esc_that_closes_a_ship_screen_does_not_open_the_pause_menu // 출동 안내가 뜬 뒤 0.5초, Esc → !message.IsOpen, !pause.IsOpen
E_does_nothing_while_paused_on_the_ship // 장비 단말기를 바라보고 pause.Open(), E → !armory.IsOpen
Ship_settings_offer_start_over        // pause.Choose(Settings) → settings.StartOverVisible
```

- [x] **Step 2: 실패 확인** — `recompile.sh` 후 `run-tests.sh playmode` → 위 검사 FAIL.
- [x] **Step 3: 구현** — 위 인터페이스대로. 버튼 모양은 `ArmoryScreen`의 줄 버튼과 어울리게.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`. Esc를 쓰는 기존 ShipTests(218·258행 근처)가 그대로 통과하는지 본다.
- [x] **Step 5: 커밋·push** — `"멈춤 메뉴(Esc): 계속, 설정, 조작법, 수송선으로, 게임 끄기"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`.

---

### Task 7: 두 장면에 놓기와 실제 장면 확인

**Files:**
- Modify: `Colony/AgentScripts/ShipBuilder.cs`, `Colony/AgentScripts/RunBuilder.cs`
- Create: `Colony/AgentScripts/checks/menus.cs`, 캡처용 `checks/menus-title.cs`·`menus-settings.cs`·`menus-controls.cs`(각각 출동 안내·조작법을 닫고 그 화면 하나를 열어 둔 채 끝남)
- 장면: `Colony/Assets/Game/Scenes/Ship.unity`, `Run.unity`

**Interfaces:**
- Consumes: Task 2·5·6의 화면과 `ShipDirector` 직렬화 이름(`title`, `settings`), `PauseMenu` 직렬화 이름(`player`, `settings`, `controls`, `run`, `ship`)
- Produces: `ShipBuilder.AddMenus()` — 열린 수송선 장면에 `Title`(TitleScreen), `Settings`(SettingsScreen), `Pause`(PauseMenu: player, settings, controls = 기존 `Message`, ship)을 만들거나(이미 있으면 지우고 새로) 연결하고 `ShipDirector.title/settings`를 이어 저장. `RunBuilder.AddMenus()` — 판 장면에 `Settings`, `Controls`(MessageScreen), `Pause`(player, settings, controls, run). 두 Build 함수의 끝에서도 부른다(장면을 처음부터 다시 만들어도 메뉴가 들어가게)

- [x] **Step 1: 확인 스크립트 쓰기** — `checks/menus.cs`(수송선 장면): ① `title` 넘김 확인(`playcheck`가 넘겼으면 `title: passed`), ② 출동 안내·조작법을 닫고, ③ `pause.Open()` → `timeScale 0` 출력, `Choose(Controls)` 제목 출력·닫기, `Choose(Settings)` → `StartOverVisible` 출력·닫기, `Close()` → `timeScale 1` 출력, ④ 끝으로 캡처용으로 `pause.Open()`.
- [x] **Step 2: 실패 확인** — 장면에 아직 없으므로 `playcheck.sh AgentScripts/checks/menus.cs` → PauseMenu를 못 찾는 오류.
- [x] **Step 3: 구현과 장면 갱신** — `AddMenus` 두 개를 쓰고, Ship 장면을 연 채 `unity command script run --file AgentScripts/ShipBuilder.cs --entry ShipBuilder.AddMenus --project-path "$PWD"`, Run 장면을 연 채 `RunBuilder.AddMenus`. 끝나면 수송선 장면을 열어 둔다(Jay가 ▶로 시작하는 장면).
- [x] **Step 4: 확인** — 아래가 모두 기대대로:
  - `playcheck.sh AgentScripts/checks/menus.cs 60 <스크래치>/pause.png` → `title: passed`, `paused timeScale 0`, `controls 조작법`, `start over visible True`, `resumed timeScale 1`, `console: "consoleErrors":0`
  - `playcheck.sh AgentScripts/checks/ship.cs`, `loop.cs`, `two-runs.cs`, `records.cs` → 각 스크립트의 기존 기대 출력 그대로, `consoleErrors":0`
  - 캡처: `menus.cs`(멈춤 메뉴)와 `menus-title.cs`·`menus-settings.cs`·`menus-controls.cs`를 캡처 파일을 주어 돌리고, 4장을 `Read`로 보고 글자 잘림·겹침이 없는지 확인
- [x] **Step 5: 커밋·push** — `"수송선·판 장면에 시작 화면·멈춤 메뉴·설정 놓기"`

**완료조건:** 위 확인 출력이 모두 맞고, 캡처 4장에 잘림·겹침이 없고, `run-tests.sh all` 끝줄 `failed=0`.

---

### Task 8: 샘플 양과 해금 값 첫 조정

**Files:**
- Modify: `Colony/Assets/Game/Core/Unlocks.cs`, `Colony/AgentScripts/ArenaBuilder.cs`(`SetSampleValues`), `Colony/Assets/Game/Tuning/Encounter.asset`(빌더로)
- Test: `Colony/Assets/Tests/EditMode/ProgressTests.cs` (+ 값을 박아 둔 다른 검사가 있으면 함께: `grep -rn "NextCost\|다음 60\|120" Colony/Assets/Tests`)

**정한 값과 이유** (설계 5절: 5~8번째 도전에 엔딩, 처음 두세 번에 방탄복·보조 추진기):

| | 지금 | 바꾼 값 |
|---|---|---|
| 강화 방탄복 | 60 / 120 / 200 | 50 / 100 / 150 |
| 보조 추진기 | 250 | 150 |
| 산탄총 휴대 | 150 | 100 |
| 유탄 발사기 휴대 | 300 | 200 |
| 선발 보급 | 200 | 150 |
| 재보급 요청 | 150 | 100 |
| **전부** | 1,430 | **1,000** |
| 구역을 정리할 때 | 5 | 15 |
| 적(떼 1, 점액 2, 큰 것 5, 보스 50) | | 그대로 |

지금 수치로 구역마다 모이는 샘플(적 구성 `EncounterPlan`)은 구역 1~9가 17·23·25·43·52·55·63·72·75. 구역 정리 15로 바꾸면 27·33·35·53·62·65·73·82·85이고, 판마다 구역 2·3·4·5·6·7에서 끝난다고 치면 도전 3번에 약 235(방탄복 1단계 50 + 보조 추진기 150 = 200), 6번에 약 960(해금 대부분)이 모인다. 싸움 쪽 난이도는 Jay의 판 기록을 본 뒤 맞춘다(아래 "Jay의 판 기록으로 맞추기").

- [x] **Step 1: 실패하는 검사 쓰기** — `ProgressTests`의 첫 해금 뒤 다음 값 기대를 120 → 100으로 고치고, 새 검사:

```csharp
[Test] public void Unlock_costs_total_1000() => Assert.AreEqual(1000, UnlockCatalog.All.Sum(u => u.Costs.Sum()));
[Test] public void Core_unlocks_are_cheap() { CollectionAssert.AreEqual(new[] { 50, 100, 150 }, UnlockCatalog.Get(UnlockId.ArmoredVest).Costs);
    CollectionAssert.AreEqual(new[] { 150 }, UnlockCatalog.Get(UnlockId.AuxThruster).Costs); }
```

- [x] **Step 2: 실패 확인** — `run-tests.sh editmode` → 위 검사 FAIL.
- [x] **Step 3: 구현** — `Unlocks.cs` 값, `ArenaBuilder`에 `const int ZoneClearSamples = 15`와 `SetSampleValues`가 Encounter 자산의 `zoneClearSamples`도 넣고 결과에 `구역 15`를 붙이게. `unity command script run --file AgentScripts/ArenaBuilder.cs --entry ArenaBuilder.SetSampleValues` → `샘플: 떼 1, 점액 2, 큰 것 5, 구역 15`. `UnlockCatalog` 주석의 "비용은 시작값" 문장이 맞는지 본다.
- [x] **Step 4: 통과 확인** — `run-tests.sh all` → `failed=0`. `playcheck.sh AgentScripts/checks/ship.cs` → 기존 기대 출력(샘플 500으로 방탄복·산탄총 해금) 그대로.
- [x] **Step 5: 커밋·push** — `"샘플 양과 해금 값 첫 조정(해금 전부 1,430 → 1,000, 구역 정리 5 → 15)"`

**완료조건:** `run-tests.sh all` 끝줄 `failed=0`, `SetSampleValues` 출력이 위와 같다.

---

### Task 9: 이름 Nestfall, 진행 옮기기, Universal 실행 파일과 안내 파일

**Files:**
- Modify: `Colony/Assets/Game/Runtime/Flow/SaveStore.cs`, `Colony/ProjectSettings/ProjectSettings.asset`(빌더로), `Colony/AgentScripts/BenchBuild.cs`·`bench.sh`(주석·이름이 바뀐 곳만)
- Create: `Colony/AgentScripts/ReleaseBuild.cs`, `docs/release/열기 전에 읽어 주세요.txt`
- Test: `Colony/Assets/Tests/PlayMode/SaveStoreTests.cs`

**Interfaces:**
- Produces:
  - `SaveStore.LegacyPath(string persistentDataPath) → string` — `persistentDataPath`의 부모 폴더 + `Colony` + `progress.json`
  - `SaveStore.CopyIfMissing(string from, string to) → bool` — `to`가 없고 `from`이 있을 때만 복사(폴더 만듦), 했으면 true. `from`은 지우지 않는다
  - `SaveStore.Default`의 getter가 처음 만들 때 `LegacyPath(Application.persistentDataPath)`가 새 경로와 다르면 `CopyIfMissing(옛, 새)`(실패는 `LogWarning`)
  - `ReleaseBuild.Build()` — `PlayerSettings.productName = "Nestfall"`, `PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow`, macOS 아키텍처 Universal(Intel 64 + Apple 칩), Development Build 끔, 장면 `[Ship, Run]`, 출력 `Builds/Nestfall/Nestfall.app`, 빌드 뒤 `../docs/release/열기 전에 읽어 주세요.txt`를 `Builds/Nestfall/`에 복사. 결과 한 줄(성공/크기/경로)을 돌려준다

- [x] **Step 1: 실패하는 검사 쓰기** (임시 폴더 둘, TearDown에서 지움)

```csharp
Old_save_is_copied_to_the_new_place          // CopyIfMissing → true, 내용 같음, 옛 파일 남음
Old_save_is_not_copied_over_a_newer_one      // 새 위치에 다른 내용 → false, 새 내용 그대로
Nothing_happens_without_an_old_save          // false, 새 파일 없음
Legacy_path_is_next_to_the_new_folder        // LegacyPath("/Users/x/Library/Application Support/DefaultCompany/Nestfall") == "/Users/x/Library/Application Support/DefaultCompany/Colony/progress.json"
```

- [x] **Step 2: 실패 확인** — 컴파일 오류 → 뼈대 뒤 FAIL.
- [x] **Step 3: 구현** — `SaveStore` 함수. `ReleaseBuild.cs`(macOS 아키텍처를 정하는 API 이름은 이 Unity 버전 문서에서 확인: `unity command` 문서 찾기 또는 unity:unity-cli 스킬). 안내 파일은 2026-12-15 대화에서 Jay에게 보인 초안 그대로 쓰되, 맨 위 줄에 지원하는 최저 macOS(Step 4에서 읽은 값)를 넣는다.
- [x] **Step 4: 빌드와 확인** — `run-tests.sh all` → `failed=0` 뒤 `ReleaseBuild.Build` 실행, 그리고:
  - `lipo -archs Builds/Nestfall/Nestfall.app/Contents/MacOS/Nestfall` → `x86_64 arm64`
  - `codesign --verify --deep Builds/Nestfall/Nestfall.app` → 출력 없음(통과)
  - `/usr/libexec/PlistBuddy -c "Print :LSMinimumSystemVersion" Builds/Nestfall/Nestfall.app/Contents/Info.plist` → 값을 안내 파일 첫 줄에 넣고 다시 복사
  - `open Builds/Nestfall/Nestfall.app` → 몇 초 뒤 `screencapture -x <스크래치>/app-title.png`, `Read`로 시작 화면(제목 NESTFALL, 버튼 3개) 확인, `osascript -e 'tell application "Nestfall" to quit'`. 시작 화면에서 끄므로 판·진행은 바뀌지 않는다
  - `ls ~/Library/Application\ Support/DefaultCompany/Nestfall/progress.json` → 있음(옛 진행이 복사됨), `cmp` 로 옛 파일과 같음, 옛 파일도 남아 있음
  - 에디터 쪽: 이름을 바꿨으므로 에디터 재생도 새 위치를 쓴다. `bash AgentScripts/bench.sh`가 여전히 결과 줄을 내는지(`BenchBuild.Build` 뒤) 확인
- [x] **Step 5: 커밋·push** — `"이름 Nestfall, 옛 진행 옮기기, Universal 실행 파일과 열기 안내 파일"`

**완료조건:** 위 확인 출력이 모두 맞고 `run-tests.sh all` 끝줄 `failed=0`. 감도(PlayerPrefs)는 이름을 따라 저장 위치가 바뀌어 기본값부터 다시 시작한다(옮기지 않음 — 설계 "만드는 사람에게 맡기는 것"에 따라. Jay에게 알린다).

---

## 끝내기 전 전체 확인

- [x] `run-tests.sh all` → `failed=0`
- [x] `playcheck.sh`로 `menus.cs`, `ship.cs`, `loop.cs`, `two-runs.cs`, `records.cs`, `boss.cs` → 각 기대 출력, `consoleErrors":0`
- [x] 성능: `BenchBuild.Build` 뒤 `bench.sh`와 `bench.sh -bench-boss` → 둘 다 초당 59 이상(vSync)
- [x] 브랜치 전체 리뷰(가장 강한 모델의 새 리뷰어, 위 Review Focus를 함께 넘김). Critical·Important는 실패하는 검사부터 써서 고치고 전체 검사를 다시 돌린다
- [x] 이 계획 끝에 "5단계를 마치며" 절: 정한 것(Ruling), 미룬 작은 문제, Jay가 할 일
- [x] 메모리 `colony-game-how-to-resume.md` 갱신: 진행 위치가 `~/Library/Application Support/DefaultCompany/Nestfall/progress.json`으로 바뀜(옛 파일 남음), `runs.log`, 시작 화면과 playcheck, 5단계 상태

## Jay의 판 기록으로 맞추기 (Jay가 몇 판 한 뒤 — 이 계획의 완료 조건에는 넣지 않음)

Jay가 `Nestfall.app`(또는 에디터 ▶)으로 몇 판 하면 `~/Library/Application Support/DefaultCompany/Nestfall/runs.log`에 줄이 쌓인다. 그 줄을 읽고 설계 5절의 목표(한 판 15~20분, 5~8번째 도전에 엔딩, 뒤쪽 구역에서 탄약이 바닥나지 않음)에 맞춰 수치 자산(`Colony/Assets/Game/Tuning/*.asset`, `Unlocks.cs`)을 고친다. 고칠 때마다 검사 전체를 돌리고 커밋·push하며, 무엇을 왜 바꿨는지 Jay에게 한 줄씩 알린다.

## 5단계를 마치며 (2026-12-15, Jay의 판 전)

### 결과

- 에디터 ▶와 `Colony/Builds/Nestfall/Nestfall.app` 모두: 시작 화면(NESTFALL, 시작·설정·나가기) → 처음 출동이면 출동 안내와 조작법 → 수송선 → 판 → 엔딩까지 이어진다. Esc로 멈춤 메뉴(계속·설정·조작법·수송선으로·게임 끄기), 설정에서 효과음·음악 크기, 마우스 감도, 전체 화면/창, 처음부터 다시(백업을 남김).
- 판이 끝날 때마다(전사·승리·철수) 저장 폴더의 `runs.log`에 한 줄이 쌓인다. 판 도중에 꺼도 철수로 저장한다.
- 해금 값 전부 1,430 → 1,000, 구역 정리 샘플 5 → 15(첫 조정).
- 앱 이름 Nestfall, Universal(Apple 칩 + Intel), 최저 macOS 12.0, 앱 옆에 `열기 전에 읽어 주세요.txt`.
- 진행은 이제 `~/Library/Application Support/DefaultCompany/Nestfall/progress.json`(에디터 ▶와 앱이 같이 씀). 옛 위치 `…/DefaultCompany/Colony/progress.json`의 진행을 복사해 왔고, 옛 파일은 그대로 있다.
- 확인: 자동 검사 392개 통과, 확인 스크립트(메뉴 한 바퀴, 수송선, 기록, 보스, 판 전체와 엔딩) 통과, 콘솔 오류 0, 적 20마리 59.0~59.2장/초·보스전 59.0장/초(vSync), 새 리뷰어의 브랜치 전체 검토를 거쳐 큰 결함 하나와 중요한 문제 둘을 고침.

### 실행하며 정한 것

- 계획은 에디터와 앱이 같은 저장 폴더를 쓴다고 봤지만, Unity 6의 Mac 앱은 기본 저장 폴더가 번들 식별자 이름이라 달랐다. Mac에서는 둘 다 `DefaultCompany/Nestfall`을 쓰도록 직접 정했다(앱을 켜서 옛 진행이 복사되는 것을 확인). 설정 값(PlayerPrefs)은 에디터와 앱이 따로 둔다 — 소리 크기를 앱에서 한 번 더 맞춰야 할 수 있다.
- 번들 식별자를 템플릿이 남긴 `com.Unity-Technologies.URP-Blank`에서 `com.DefaultCompany.Nestfall`로 바꿨다. 성능 측정 앱은 `NestfallBench`로 따로 만든다(같으면 측정의 창 크기가 Jay의 앱 설정에 남았다 — 남은 값은 지웠다).
- 빌드가 템플릿의 입력 설정 파일을 미리 읽을 자산에 넣으므로 빌드 뒤에 뺀다(게임은 입력을 코드로 만든다).
- 마우스 감도는 이름을 바꾸며 저장 위치가 바뀌어 기본값부터 다시 시작한다(옮기지 않음).
- 화면을 보고 다듬음: 제목 글자 간격, 시작 화면 버튼 색, 조작법 줄 간격, 수송선 멈춤 메뉴 크기. 효과음 막대는 움직이면 그 크기로 딸깍 소리를 낸다.
- `checks/two-runs.cs`는 3단계부터 깨져 있어(다시 시작이 수송선으로 감) 이번 확인에서 뺐다.
- 검사의 알려진 흔들림(전체 검사에서 첫 입력 검사가 가끔 ArgumentNullException statePtr)은 원인을 찾지 못했다. 짐작한 고침 둘은 효과가 없어 되돌렸고, 그 실패 하나뿐이면 다시 돌린다.

### 미룬 작은 문제

- 새 진행 파일이 나중에 없어지면(깨진 파일을 옆으로 옮김, 직접 지움) 옛 이름의 진행이 다시 복사될 수 있다.
- 수송선에서 Esc와 E를 같은 순간에 누르면 멈춤 메뉴 밑에 단말기 화면이 열릴 수 있다.
- 처음부터 다시의 확인 질문이 다른 버튼을 막지 않는다. 처음부터 다시가 실패하면 화면에 알리지 않는다(기록에만 남김).
- 수송선에 올 때마다 고른 화면 모드를 다시 적용한다. 소리 막대를 끄는 동안 설정을 매번 디스크에 쓴다.
- 저장 폴더 검사 하나가 실제 위치에서 옛 진행 복사를 부른다(복사만, 덮어쓰지 않음). `capture-hud.sh`는 저장 위치를 바꾸지 않고 재생한다(예전부터).
- `checks/two-runs.cs` 고치기.

### Jay가 할 일

1. `Colony/Builds/Nestfall/Nestfall.app`을 Finder에서 더블클릭해 켜 본다(이 Mac에서 만든 앱이라 경고 없이 열릴 것이다). 지난 진행(샘플 169 등)이 그대로인지 본다.
2. 몇 판 해 본다. 판 결과는 `runs.log`에 저절로 쌓이니 따로 적지 않아도 된다. 한 판의 길이, 어디서 죽는지, 탄약이 모자란지를 그 기록으로 보고 싸움 수치를 맞춘다(아래 "Jay의 판 기록으로 맞추기").
3. 처음 하는 사람이 있으면 조작법 한 장으로 첫 구역을 정리할 수 있는지 봐 준다.
4. 친구 Mac에서 해 보려면 `Colony/Builds/Nestfall` 폴더째(앱 + 안내 파일) 보낸다.
