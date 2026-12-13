# 1단계 "방 하나의 전투" Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 회색 상자로 된 방 하나에서 달리고, 뛰고, 대시하고, 소총과 근접 타격으로 몰려오는 외계 생물과 싸우다 죽으면 다시 시작하는, 그 자체로 플레이할 수 있는 게임을 만든다.

**Architecture:** 규칙(체력, 탄약, 대시 충전, 발사 간격, 웨이브 크기)은 Unity에 의존하지 않는 순수 C# 클래스로 만들어 자동 검사로 확인한다. Unity 쪽 스크립트(`MonoBehaviour`)는 이 규칙을 화면, 입력, 물리에 연결하는 얇은 층이다. 조정할 수치는 모두 Inspector에서 고칠 수 있는 `ScriptableObject` 자산에 둔다.

**Tech Stack:** Unity `6000.7.0f1`, Universal Render Pipeline 3D 템플릿, C#, Input System, AI Navigation(적의 길 찾기), Unity Test Framework(NUnit), Unity CLI `1.3.0`.

**Spec:** `/Users/jay/workspace/game/docs/superpowers/specs/2026-12-13-colony-shooter-design.md` (이 계획은 5절의 1단계만 다룬다. 2~5단계는 1단계가 끝난 뒤 각각 따로 계획한다.)

## Global Constraints

- Unity 버전은 설치되어 있는 `6000.7.0f1`을 쓴다.
- 대상 기기는 Mac이다. 성능 기준은 Jay의 MacBook Air(Apple M5, 메모리 24GB)에서 1920×1080 해상도, 초당 60장이다.
- 조작은 키보드와 마우스만 쓴다. 게임패드는 지원하지 않는다.
- 게임 속 글자는 한국어로 쓴다.
- 온라인 기능을 넣지 않는다. 프로젝트를 Unity Cloud에 연결하지 않고, 계정·통계 수집·공개 게시를 하지 않는다.
- 다른 영화나 게임의 이름, 괴물, 부대, 회사, 맵, 생김새를 가져오지 않는다.
- 한 번의 작업(Task)이 끝나면 플레이해 볼 수 있는 상태여야 한다.
- 역할: 코드와 Unity 화면 작업(방 만들기, 부품 조립, 수치의 시작값 정하기)을 모두 도우미가 한다. Jay는 완성된 것을 플레이해 보고 방향과 고칠 점을 정한다. (2026-12-13에 Jay가 바꾼 방향이다. 그 전에는 화면 작업과 수치 조정을 Jay가 맡기로 했었다.)
- 회색 상자 단계다. 3D 그림, 조명 분위기, 소리는 4단계에서 넣는다. 이 계획에서 넣지 않는다.
- Unity 기능을 쓰기 전에는 해당 스킬 문서와 설치된 버전의 공식 문서를 먼저 읽는다. 기억에 의존하지 않는다.

## 이 계획을 쓰기 전에 확인한 것

| 확인한 것 | 결과 | 확인 방법 |
|---|---|---|
| Unity CLI | `1.3.0`, 최신. 위치는 `~/.unity/bin/unity`이고 zsh의 PATH에는 없음 | `unity --version`, `unity self-update --check` |
| 로그인과 라이선스 | 로그인됨, Unity Personal 활성 | `unity auth status`, `unity license status` |
| 설치된 에디터 | `6000.7.0f1` (arm64), 추가 모듈 없음 | `unity editors --installed` |
| 프로젝트 생성 옵션 | `--template 3d`가 Universal Render Pipeline 템플릿, `--no-cloud`로 Cloud 연결 끔 | `unity projects create --help` |
| 에디터가 열려 있을 때 검사 실행 | `unity test`는 거부함(exit 6). 열린 에디터에서는 `unity command test run`을 씀 | `unity-cli/references/build-run-test.md` 193행, `unity-pipeline/SKILL.md` 74행 |

**아직 확인하지 못한 것** (Task 1에서 프로젝트를 만든 뒤 확인한다)

- 3D 템플릿에 Input System과 AI Navigation 패키지가 이미 들어 있는지.
- 에디터 사용 약관이 이미 수락되어 있는지 (`unity terms status`).
- 화면 표시(HUD)에 UI Toolkit과 uGUI 중 무엇을 쓸지. Task 7에서 `create-ui` 스킬을 읽고 정한다.

## 모든 명령에 공통으로 쓰는 것

```bash
export PATH="$HOME/.unity/bin:$PATH"
PROJECT=/Users/jay/workspace/game/Colony
```

- **검사 실행 (에디터가 열려 있을 때)**: `unity command test run --mode editor --project-path "$PROJECT"`
- **검사 실행 (에디터가 닫혀 있을 때)**: `unity test "$PROJECT" --mode EditMode -o "$PROJECT/test-results.xml"`
- **컴파일 확인**: `unity recompile --project-path "$PROJECT"`
- **콘솔 오류 확인**: `unity command console status --project-path "$PROJECT"` → 오류 0건이어야 한다.
- 에디터를 조작하기 전에 `unity-cli`, `unity-pipeline` 스킬을 읽는다. `console clear`는 절대 실행하지 않는다.

## 모든 Task의 마지막에 하는 일

1. 도우미가 재생 상태에서 이번에 만든 동작을 확인한다 (`unity-cli`의 `references/playmode-verification-loop.md` 절차).
2. 무엇을 만들었고 Jay가 플레이할 때 무엇을 보면 되는지 진행 기록에 두세 줄로 남긴다.
3. 커밋한다. 커밋 메시지 끝에 `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`을 붙인다. `Library/`, `Temp/`, `Logs/`, `obj/`가 스테이징되지 않았는지 `git status`로 확인한다. `.cs`와 자산은 `.meta` 파일과 함께 커밋한다.
4. 이 문서에서 끝낸 단계의 체크박스를 `- [x]`로 바꾼다.

Jay가 이 계획을 승인하면 각 Task 끝의 커밋도 함께 승인한 것으로 본다. 원격 저장소로 올리는 일(push)은 이 계획에 없고, Jay가 따로 요청할 때만 한다.

## Review Focus

설계가 암시하지만 놓치기 쉬운 상황이다. 각 항목의 검사는 아래 표에 적힌 Task에 들어 있다.

| 상황 | 기대하는 동작 | 검사가 있는 곳 |
|---|---|---|
| 탄창과 예비 탄약이 모두 0일 때 사격·재장전 | 오류 없이 아무 일도 일어나지 않고, 근접 타격은 된다 | Task 4 (`WeaponAmmoTests`), Task 6 (플레이 확인) |
| 화면이 느려져 한 프레임이 길어질 때 | 연사 속도와 대시 충전 속도가 달라지지 않는다 | Task 3 (`DashChargesTests`), Task 4 (`CooldownTests`) |
| 같은 순간에 여러 번 맞아 죽을 때 | 사망 처리는 한 번만 일어난다 (재시작 한 번, 탄약 떨어뜨리기 한 번) | Task 4 (`HealthTests`), Task 5 (플레이 확인) |
| 벽을 향해 대시하거나 방 밖으로 떨어질 때 | 벽을 뚫지 못한다. 바닥 아래로 떨어지면 전사로 처리한다 | Task 3 (`PlayerMotorDashTests`), Task 5 |
| 죽은 뒤에 키를 누를 때 | 이동·사격이 되지 않고, 재시작은 한 번만 일어난다 | Task 5 (플레이 확인) |

## File Structure

```
/Users/jay/workspace/game/          ← git 저장소의 뿌리
├── .gitignore                      ← .superpowers/ 제외
├── docs/                           ← 설계와 계획 (이미 있음)
└── Colony/                         ← Unity 프로젝트 (Task 1에서 만듦)
    └── Assets/
        ├── Game/
        │   ├── Core/               ← 순수 C# 규칙. Colony.Core.asmdef (Unity 엔진 참조 없음)
        │   │   ├── Health.cs
        │   │   ├── WeaponAmmo.cs
        │   │   ├── Cooldown.cs
        │   │   ├── DashCharges.cs
        │   │   └── WaveSchedule.cs
        │   ├── Runtime/            ← Unity 연결 층. Colony.Game.asmdef
        │   │   ├── Tuning/         PlayerTuning.cs, WeaponTuning.cs, EnemyTuning.cs, WaveTuning.cs
        │   │   ├── Player/         PlayerControls.cs, PlayerLook.cs, PlayerMotor.cs, PlayerWeapon.cs, Player.cs
        │   │   ├── Combat/         Damageable.cs, AmmoPickup.cs
        │   │   ├── Enemies/        EnemyCharger.cs
        │   │   ├── Waves/          WaveSpawner.cs
        │   │   ├── Flow/           GameLoop.cs
        │   │   └── Ui/             Hud.cs
        │   ├── Tuning/             ← 수치 자산: Player.asset, Rifle.asset, Charger.asset, Waves.asset
        │   ├── Prefabs/            Player.prefab, Charger.prefab, AmmoPickup.prefab
        │   └── Scenes/             Arena.unity
        └── Tests/
            ├── EditMode/           Colony.Core.Tests.asmdef + 규칙 검사
            └── PlayMode/           Colony.Game.Tests.asmdef + 대시 충돌 검사
```

네임스페이스는 `Colony.Core`와 `Colony.Game`이다. `Colony`는 제목이 정해지기 전까지 쓰는 임시 이름이다.

## 시작 수치

도우미가 정한 시작값이다. Jay가 플레이한 뒤 주는 의견에 따라 고친다.

| 자산 | 필드 = 시작값 |
|---|---|
| `PlayerTuning` | `moveSpeed=8`, `jumpHeight=1.2`, `gravity=-25`, `mouseSensitivity=0.1`, `maxHealth=100`, `dashDistance=6`, `dashDuration=0.15`, `dashCharges=2`, `dashRechargeSeconds=1.5` |
| `WeaponTuning` | `damage=25`, `shotsPerSecond=10`, `range=100`, `magazineSize=24`, `startReserve=96`, `reserveMax=192`, `reloadSeconds=1.2`, `meleeDamage=40`, `meleeRange=2.2`, `meleeCooldown=0.6` |
| `EnemyTuning` | `maxHealth=50`, `moveSpeed=6`, `contactDamage=10`, `attackInterval=0.8`, `attackRange=1.6`, `ammoDropChance=0.5`, `ammoDropAmount=12` |
| `WaveTuning` | `firstWaveCount=4`, `addPerWave=2`, `maxAlive=20`, `secondsBetweenWaves=3`, `spawnInterval=0.3` |

조작 키: `W A S D` 이동, 마우스로 시점, `Space` 점프, `왼쪽 Shift` 대시, 마우스 왼쪽 버튼 사격, `R` 재장전, `F` 근접 타격, `Esc` 마우스 풀기(화면을 클릭하면 다시 잠금). 달리기 키는 따로 없고 항상 빠르게 움직인다.

---

### Task 1: 프로젝트 만들기와 첫 실행

**이 Task가 끝나면:** Unity 프로젝트가 열리고, 빈 장면에서 재생 버튼을 눌러 볼 수 있고, 자동 검사 하나가 통과하고, 첫 커밋이 있다.

**쓰는 스킬:** `new-unity-project`, `unity-cli`(`references/projects-templates.md`, `common-workflows.md`, `version-control.md`), `unity-pipeline`, `unity-package-management`

**Files:**
- Create: `/Users/jay/workspace/game/.gitignore`
- Create: `Colony/` (Unity 프로젝트 전체)
- Create: `Colony/Assets/Game/Core/Colony.Core.asmdef`, `Colony/Assets/Game/Runtime/Colony.Game.asmdef`
- Create: `Colony/Assets/Tests/EditMode/Colony.Core.Tests.asmdef`, `Colony/Assets/Tests/EditMode/SmokeTests.cs`
- Create: `Colony/Assets/Game/Scenes/Arena.unity`

**Interfaces:**
- Produces: 어셈블리 `Colony.Core`(Unity 엔진 참조 없음), `Colony.Game`(`Colony.Core`, `Unity.InputSystem` 참조), `Colony.Core.Tests`(에디터 전용, `Colony.Core` 참조). 장면 `Assets/Game/Scenes/Arena.unity`.

**`new-unity-project` 스킬의 기본 흐름에서 바꾸는 것:** Cloud 연결 안 함(`--no-cloud`), 계정·통계 수집·게시 단계 건너뜀, 겉모습 기준 작업(조명, 후처리)은 4단계로 미룸, 첫 플레이 루프는 이 계획의 Task 2~8이 대신함. Cinemachine은 기본 구성으로 설치되어도 쓰지 않는다.

- [x] **Step 1: 약관 상태 확인.** `unity terms status --format json`을 실행한다. 수락되어 있지 않으면 Jay에게 수락 여부를 묻고, 승낙을 받은 뒤에만 `unity terms accept`를 실행한다.

- [x] **Step 2: 저장소 준비.** `/Users/jay/workspace/game`에서 `git init`을 실행하고, `.gitignore`에 `.superpowers/` 한 줄을 넣는다.

- [x] **Step 3: 프로젝트 생성 (백그라운드로 실행).**

```bash
unity projects create Colony --output-dir /Users/jay/workspace/game \
  --template 3d --editor-version 6000.7.0f1 --no-cloud --format json
```

Expected: `success: true`, `data.path`가 `/Users/jay/workspace/game/Colony`, `data.version`이 `6000.7.0f1`. `data.steps`에서 Pipeline 패키지가 설치됐는지 읽는다.

- [x] **Step 4: Unity용 제외 목록.** `Colony/.gitignore`가 없으면 `unity-cli`의 `version-control.md`에 적힌 방법으로 Unity용 `.gitignore`를 `Colony/` 안에 만든다. `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`가 제외되는지 확인한다.

- [x] **Step 5: 패키지 확인.** `Colony/Packages/manifest.json`에서 `com.unity.inputsystem`, `com.unity.ai.navigation`, `com.unity.test-framework`가 있는지 본다. 없는 것은 `unity-package-management` 스킬의 방법으로 설치한다. `manifest.json`을 손으로 고치지 않는다.

- [x] **Step 6: 에디터 열기.** `unity open "$PROJECT"` 후 `unity status --until-ready --project-path "$PROJECT"`. Expected: 상태가 `ready`.

- [x] **Step 7: 어셈블리와 첫 검사 만들기.** 위 Interfaces의 어셈블리 정의 3개를 만들고, `SmokeTests.cs`에 아래 검사를 넣는다.

```csharp
[Test] public void Test_runner_works() => Assert.AreEqual(2, 1 + 1);
```

- [x] **Step 8: 검사 실행.** `unity command test run --mode editor --project-path "$PROJECT"`. Expected: 1개 통과, 실패 0.

- [x] **Step 9: `Arena` 장면 만들기.** 도우미가 `unity command`로 기본 3D 장면을 새로 만들어 `Assets/Game/Scenes/Arena.unity`로 저장하고, 재생 상태로 들어갔다 나온다.

- [x] **Step 10: 확인과 커밋.** `unity command console status --project-path "$PROJECT"` → 오류 0건. `git add -A && git status`로 `Library/`가 스테이징되지 않았는지 확인한 뒤 커밋한다. 메시지: `Unity 프로젝트 생성과 검사 환경`.

- [ ] **Step 11: 다음 작업을 위한 안내 한 줄 제안.** 작업 폴더의 `CLAUDE.md`에 "Unity 작업 전에 `unity-cli`·`unity-pipeline` 스킬을 읽고, PATH에 `~/.unity/bin`을 넣는다"는 한 줄을 넣을지 Jay에게 묻는다. 승낙할 때만 쓴다.

**끝났다고 보는 기준:** Step 8의 검사가 통과하고, 콘솔 오류가 0건이고, `git log --oneline`에 이 Task의 커밋이 있고, `Arena` 장면이 저장되어 있다.

---

### Task 2: 회색 상자 방과 걸어 다니기

**이 Task가 끝나면:** 회색 상자 방 안에서 1인칭 시점으로 걷고 뛰어다닐 수 있다.

**쓰는 스킬:** `craft-game-floors`(`references/character-motion.md`, `placeholder-assets.md`만 적용. 그림·소리·메뉴 관련 항목은 적용하지 않는다), 충돌이 이상하면 `fix-3d-physics-collisions`

**Files:**
- Create: `Runtime/Tuning/PlayerTuning.cs`, `Runtime/Player/PlayerControls.cs`, `Runtime/Player/PlayerLook.cs`, `Runtime/Player/PlayerMotor.cs`, `Runtime/Player/Player.cs`
- Create: `Assets/Game/Tuning/Player.asset`, `Assets/Game/Prefabs/Player.prefab`
- Modify: `Assets/Game/Scenes/Arena.unity`

**Interfaces:**
- Produces:

```csharp
[CreateAssetMenu(menuName = "Colony/Player Tuning")]
public sealed class PlayerTuning : ScriptableObject { /* "시작 수치" 표의 필드, 모두 public */ }

public sealed class PlayerControls : IDisposable {
    public Vector2 Move { get; }         // W A S D, 길이 1 이하
    public Vector2 LookDelta { get; }    // 이번 프레임의 마우스 이동량
    public bool JumpPressed { get; }     // Space, 누른 프레임만 true
    public bool DashPressed { get; }     // 왼쪽 Shift
    public bool FireHeld { get; }        // 마우스 왼쪽
    public bool ReloadPressed { get; }   // R
    public bool MeleePressed { get; }    // F
    public void Enable(); public void Disable(); public void Dispose();
}

public sealed class PlayerLook : MonoBehaviour {
    public void Init(PlayerTuning tuning, Transform cameraPivot);
    public void AddLook(Vector2 delta);  // 좌우는 몸통, 상하는 cameraPivot. 상하 ±85도 제한
}

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMotor : MonoBehaviour {
    public void Init(PlayerTuning tuning);
    public void SetMoveInput(Vector2 move);   // 몸통 기준 좌우(x)·앞뒤(y)
    public void RequestJump();                // 땅에 있을 때만 뜀
}

public sealed class Player : MonoBehaviour {  // 플레이어 뿌리. 입력을 읽어 각 부품에 넘김
    public PlayerMotor Motor { get; }
    public void SetControlEnabled(bool enabled);
}
```

- `PlayerControls`는 입력 자산 파일을 쓰지 않고 코드에서 `InputAction`을 만든다. 쓰기 전에 설치된 Input System 버전의 공식 문서에서 `InputAction` 사용법을 확인한다.
- 마우스 커서: 재생을 시작하면 잠그고, `Esc`를 누르면 풀고, 화면을 클릭하면 다시 잠근다.

- [x] **Step 1: 스크립트 작성.** 위 다섯 파일을 만든다. 점프 높이는 `jumpHeight`와 `gravity`에서 초기 속도를 계산한다(`v = sqrt(2 × jumpHeight × -gravity)`).
- [x] **Step 2: 컴파일 확인.** `unity recompile --project-path "$PROJECT"` → 오류 0.
- [x] **Step 3: 방 만들기.** 도우미가 장면을 만드는 스크립트로 Cube만 써서 만든다. 바닥 30m × 20m, 벽 높이 4m, 엄폐물로 쓸 기둥이나 상자 4~6개. 재질은 기본 회색 그대로 둔다.
- [x] **Step 4: 플레이어 조립.** 빈 오브젝트에 `CharacterController`, `PlayerMotor`, `PlayerLook`, `Player`를 붙이고, 눈높이 1.6m에 카메라를 자식으로 두고, `Player.asset`을 만들어 연결한 뒤 `Assets/Game/Prefabs/Player.prefab`으로 저장한다.
- [x] **Step 5: 재생 상태에서 확인.** 이동을 요청하면 위치가 바뀌는지, 점프한 뒤 다시 땅에 닿는지, 벽 앞에서 멈추는지를 `script eval`로 읽어 확인한다.
- [x] **Step 6: 확인과 커밋.** 콘솔 오류 0건. 메시지: `회색 상자 방과 1인칭 이동`.

**끝났다고 보는 기준:** 재생 상태에서 플레이어가 움직이고, 점프했다가 땅에 닿고, 벽에 막힌다. 콘솔 오류 0건.

---

### Task 3: 대시

**이 Task가 끝나면:** `왼쪽 Shift`로 움직이는 방향으로 순간 이동하듯 피할 수 있고, 두 번 쓰면 잠시 기다려야 다시 찬다.

**쓰는 스킬:** `superpowers:test-driven-development`, `unity-pipeline`(PlayMode 검사 실행법)

**Files:**
- Create: `Core/DashCharges.cs`, `Tests/EditMode/DashChargesTests.cs`
- Create: `Tests/PlayMode/Colony.Game.Tests.asmdef`, `Tests/PlayMode/PlayerMotorDashTests.cs`
- Modify: `Runtime/Player/PlayerMotor.cs`, `Runtime/Player/Player.cs`

**Interfaces:**
- Produces:

```csharp
public sealed class DashCharges {
    public DashCharges(int max, float rechargeSeconds);
    public int Max { get; }
    public int Available { get; }
    public bool TryUse();           // 남은 것이 없으면 false
    public void Tick(float dt);     // rechargeSeconds마다 한 칸씩 참. 남는 시간은 다음 칸으로 넘김
}
// PlayerMotor에 추가
public DashCharges Dash { get; }
public bool RequestDash();          // 이동 입력 방향으로, 입력이 없으면 앞으로. 충전이 없으면 false
```

- 대시는 `dashDuration` 동안 매 프레임 `CharacterController.Move`로 나눠 움직인다. 위치를 직접 옮기지 않는다(벽을 뚫는 원인이 된다). 대시 중에는 중력을 적용하지 않는다.

- [x] **Step 1: 실패하는 검사 작성 (`DashChargesTests.cs`).**

```csharp
[Test] public void Starts_full_and_spends_one_per_use() {
    var d = new DashCharges(2, 1.5f);
    Assert.AreEqual(2, d.Available);
    Assert.IsTrue(d.TryUse()); Assert.IsTrue(d.TryUse());
    Assert.IsFalse(d.TryUse()); Assert.AreEqual(0, d.Available);
}
[Test] public void Recharges_one_at_a_time_and_carries_leftover_time() {
    var d = new DashCharges(2, 1.5f); d.TryUse(); d.TryUse();
    d.Tick(1.4f); Assert.AreEqual(0, d.Available);
    d.Tick(0.2f); Assert.AreEqual(1, d.Available);
    d.Tick(1.5f); Assert.AreEqual(2, d.Available);
}
[Test] public void One_long_frame_never_exceeds_max() {
    var d = new DashCharges(2, 1.5f); d.TryUse();
    d.Tick(100f); Assert.AreEqual(2, d.Available);
}
```

- [x] **Step 2: 실패 확인.** `unity command test run --mode editor --filter DashChargesTests --project-path "$PROJECT"` → `DashCharges`가 없어 컴파일 실패.
- [x] **Step 3: `DashCharges` 구현.** 다시 실행 → 3개 통과.
- [x] **Step 4: 실패하는 PlayMode 검사 작성 (`PlayerMotorDashTests.cs`).** 코드로 장면을 만든다: 원점에 바닥, z=3에 두께 0.5m의 벽, z=0에 `CharacterController`와 `PlayerMotor`를 붙인 오브젝트(수치는 "시작 수치" 표의 값을 넣은 `PlayerTuning` 인스턴스).

```csharp
[UnityTest] public IEnumerator Dash_into_wall_does_not_pass_through() {
    // 앞(z+)으로 대시를 요청하고 0.5초 기다린다
    Assert.IsTrue(motor.RequestDash());
    yield return new WaitForSeconds(0.5f);
    Assert.Less(motor.transform.position.z, 2.75f);   // 벽의 앞면보다 앞에 있다
    Assert.Greater(motor.transform.position.z, 1.0f); // 실제로 움직였다
}
```

- [x] **Step 5: 실패 확인 후 `RequestDash` 구현.** `unity command test run --mode playmode --async-tests true --filter PlayerMotorDashTests --project-path "$PROJECT"` → 구현 전 실패, 구현 후 통과.
- [x] **Step 6: `Player`에서 `DashPressed`를 `RequestDash`에 연결.**
- [x] **Step 7: 재생 상태에서 확인.** 대시를 요청하면 `Dash.Available`이 줄었다가 `dashRechargeSeconds` 뒤에 다시 차는지 `script eval`로 읽어 확인한다.
- [x] **Step 8: 확인과 커밋.** 모든 검사 통과, 콘솔 오류 0건. 메시지: `대시`.

**끝났다고 보는 기준:** EditMode 검사 4개(첫 검사 1 + 대시 3)와 PlayMode 검사 1개가 통과한다. 콘솔 오류 0건.

---

### Task 4: 소총 사격

**이 Task가 끝나면:** 마우스 왼쪽 버튼으로 연사하고, `R`로 재장전하고, 표적 상자를 쏘면 체력이 닳아 사라진다.

**쓰는 스킬:** `superpowers:test-driven-development`

**Files:**
- Create: `Core/Health.cs`, `Core/WeaponAmmo.cs`, `Core/Cooldown.cs` + `Tests/EditMode/HealthTests.cs`, `WeaponAmmoTests.cs`, `CooldownTests.cs`
- Create: `Runtime/Tuning/WeaponTuning.cs`, `Runtime/Combat/Damageable.cs`, `Runtime/Player/PlayerWeapon.cs`, `Assets/Game/Tuning/Rifle.asset`
- Modify: `Runtime/Player/Player.cs`, `Assets/Game/Prefabs/Player.prefab`

**Interfaces:**
- Produces:

```csharp
public sealed class Health {
    public Health(int max);
    public int Max { get; }  public int Current { get; }  public bool IsDead { get; }
    public event Action<int> Damaged;   // 실제로 깎인 양
    public event Action Died;           // 한 번만 발생
    public void Damage(int amount);     // 0 이하는 무시. 0 아래로 내려가지 않음
    public void Heal(int amount);       // 죽은 뒤에는 효과 없음. Max를 넘지 않음
}
public sealed class WeaponAmmo {
    public WeaponAmmo(int magazineSize, int reserve, int reserveMax);
    public int MagazineSize { get; }  public int Loaded { get; }
    public int Reserve { get; }       public int ReserveMax { get; }
    public bool IsEmpty { get; }        // Loaded와 Reserve가 모두 0
    public bool TryConsume();           // Loaded가 0이면 false
    public int Reload();                // 옮긴 탄 수를 돌려줌
    public int AddReserve(int amount);  // 실제로 늘어난 양을 돌려줌. 0 이하는 0
}
public sealed class Cooldown {
    public Cooldown(float duration);
    public bool Ready { get; }
    public bool TryStart();             // Ready일 때만 true
    public void Tick(float dt);         // 넘친 시간은 다음 TryStart에서 빼 줌 (최대 duration만큼)
    public void DropCredit();           // 넘친 시간을 버림. 연속으로 쓰지 않는 프레임에 부른다
}
public sealed class Damageable : MonoBehaviour {
    // Inspector 필드: startingHealth (0보다 크면 Awake에서 그 값으로 초기화), destroyOnDeath
    public void Init(int maxHealth);
    public Health Health { get; }
    public void ApplyDamage(int amount);
}
public sealed class PlayerWeapon : MonoBehaviour {
    public void Init(WeaponTuning tuning, Camera aimCamera);
    public WeaponAmmo Ammo { get; }
    public bool IsReloading { get; }
    public event Action Fired;
    public event Action<Vector3> Impact;   // 맞은 지점
    public void SetFireHeld(bool held);
    public void RequestReload();           // 탄창이 가득이거나 예비가 0이면 무시
    public void RequestMelee();            // Task 6에서 구현. 이 Task에서는 빈 메서드
}
// Player에 추가
public PlayerWeapon Weapon { get; }
```

- 사격은 카메라 중앙에서 쏘는 `Physics.Raycast`다. 플레이어 자신은 맞지 않게 레이어로 제외한다.
- 사격 버튼을 누르고 있지 않은 프레임에는 발사 간격의 `DropCredit()`을 부른다. 한참 쉬었다가 눌렀을 때 두 발이 연달아 나가는 것을 막기 위해서다.
- 맞은 지점에는 0.1초 동안 보이는 작은 흰색 구를 띄운다(회색 상자 단계의 임시 표시).
- 탄창이 비면 자동으로 재장전을 시작한다. 재장전에는 `reloadSeconds`가 걸린다.

- [x] **Step 1: 실패하는 검사 작성.**

```csharp
// HealthTests
[Test] public void Damage_reduces_and_clamps_at_zero() {
    var h = new Health(100); h.Damage(30); Assert.AreEqual(70, h.Current);
    h.Damage(1000); Assert.AreEqual(0, h.Current); Assert.IsTrue(h.IsDead);
}
[Test] public void Died_fires_exactly_once() {
    var h = new Health(50); int n = 0; h.Died += () => n++;
    h.Damage(50); h.Damage(50); h.Damage(1); Assert.AreEqual(1, n);
}
[Test] public void Non_positive_damage_is_ignored() {
    var h = new Health(100); h.Damage(0); h.Damage(-5); Assert.AreEqual(100, h.Current);
}
[Test] public void Heal_clamps_at_max_and_does_nothing_when_dead() {
    var h = new Health(100); h.Damage(10); h.Heal(50); Assert.AreEqual(100, h.Current);
    h.Damage(100); h.Heal(50); Assert.AreEqual(0, h.Current);
}

// WeaponAmmoTests
[Test] public void Magazine_empties_after_its_size() {
    var a = new WeaponAmmo(24, 96, 192);
    for (int i = 0; i < 24; i++) Assert.IsTrue(a.TryConsume());
    Assert.IsFalse(a.TryConsume()); Assert.AreEqual(0, a.Loaded);
}
[Test] public void Reload_moves_only_what_is_missing() {
    var a = new WeaponAmmo(24, 96, 192);
    for (int i = 0; i < 4; i++) a.TryConsume();
    Assert.AreEqual(4, a.Reload()); Assert.AreEqual(24, a.Loaded); Assert.AreEqual(92, a.Reserve);
}
[Test] public void Reload_with_short_or_empty_reserve() {
    var a = new WeaponAmmo(24, 10, 192);
    for (int i = 0; i < 24; i++) a.TryConsume();
    Assert.AreEqual(10, a.Reload()); Assert.AreEqual(10, a.Loaded); Assert.AreEqual(0, a.Reserve);
    for (int i = 0; i < 10; i++) a.TryConsume();
    Assert.AreEqual(0, a.Reload()); Assert.IsTrue(a.IsEmpty); Assert.IsFalse(a.TryConsume());
}
[Test] public void AddReserve_clamps_and_reports_what_was_added() {
    var a = new WeaponAmmo(24, 96, 192);
    Assert.AreEqual(96, a.AddReserve(500)); Assert.AreEqual(192, a.Reserve);
    Assert.AreEqual(0, a.AddReserve(-3));
}

// CooldownTests
[Test] public void Blocks_until_duration_passes() {
    var c = new Cooldown(0.1f); Assert.IsTrue(c.TryStart()); Assert.IsFalse(c.TryStart());
    c.Tick(0.05f); Assert.IsFalse(c.Ready); c.Tick(0.06f); Assert.IsTrue(c.Ready);
}
[Test] public void Long_frame_overshoot_is_credited_to_the_next_cycle() {
    var c = new Cooldown(0.1f); c.TryStart();
    c.Tick(0.13f); Assert.IsTrue(c.TryStart());   // 0.03초가 넘침
    c.Tick(0.05f); Assert.IsFalse(c.Ready);
    c.Tick(0.03f); Assert.IsTrue(c.Ready);        // 0.1초가 아니라 0.07초만 기다리면 됨
}
[Test] public void Dropped_credit_is_not_applied() {
    var c = new Cooldown(0.1f); c.TryStart();
    c.Tick(5f); c.DropCredit(); Assert.IsTrue(c.TryStart());
    c.Tick(0.05f); Assert.IsFalse(c.Ready);       // 쉬었다 쏴도 다음 발은 0.1초를 다 기다림
}
```

- [x] **Step 2: 실패 확인.** `unity command test run --mode editor --project-path "$PROJECT"` → 세 클래스가 없어 컴파일 실패.
- [x] **Step 3: `Health`, `WeaponAmmo`, `Cooldown` 구현.** 다시 실행 → 새 검사 11개 통과.
- [x] **Step 4: `WeaponTuning`, `Damageable`, `PlayerWeapon` 작성, `Player`에 연결.** 컴파일 확인.
- [x] **Step 5: 표적 놓기.** Cube 3개에 `Damageable`을 붙이고 `startingHealth`를 100으로, `destroyOnDeath`를 켠다. `Rifle.asset`을 만들어 `Player.prefab`에 연결한다.
- [x] **Step 6: 재생 상태에서 확인.** 표적을 조준한 채 사격을 켜면 표적이 사라지는지, 탄창이 비면 재장전되는지, 탄약을 전부 쓴 뒤 사격·재장전을 요청해도 콘솔 오류가 없는지 `script eval`로 확인한다.
- [x] **Step 7: 확인과 커밋.** 모든 검사 통과, 콘솔 오류 0건. 메시지: `소총 사격과 재장전`.

**끝났다고 보는 기준:** EditMode 검사 15개와 PlayMode 검사 1개가 통과한다. 재생 상태에서 표적이 사격으로 사라지고, 탄약이 0일 때 사격·재장전을 요청해도 콘솔 오류가 없다.

---

### Task 5: 달려드는 적과 죽음

**이 Task가 끝나면:** 적이 장애물을 돌아 달려와 때리고, 쏘면 죽고, 내 체력이 0이 되면 "전사"가 뜬 뒤 처음부터 다시 시작된다.

**쓰는 스킬:** `initialize-ai-navigation`(먼저 읽는다), `fix-3d-physics-collisions`(충돌이 이상할 때)

**Files:**
- Create: `Runtime/Tuning/EnemyTuning.cs`, `Runtime/Enemies/EnemyCharger.cs`, `Runtime/Flow/GameLoop.cs`
- Create: `Assets/Game/Tuning/Charger.asset`, `Assets/Game/Prefabs/Charger.prefab`
- Modify: `Runtime/Player/Player.cs`, `Assets/Game/Scenes/Arena.unity`

**Interfaces:**
- Consumes: `Damageable`, `Health`, `Cooldown`, `Player.SetControlEnabled(bool)`
- Produces:

```csharp
[RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]
public sealed class EnemyCharger : MonoBehaviour {
    public void Init(EnemyTuning tuning, Damageable target);
    public event Action<EnemyCharger> Died;   // 한 번만 발생. 발생 후 오브젝트는 사라짐
}
// Player에 추가
public Damageable Body { get; }               // maxHealth로 초기화된 플레이어의 체력
public sealed class GameLoop : MonoBehaviour {
    public event Action PlayerDied;           // 한 번만 발생
}
```

- 적은 임시로 캡슐 모양이다(높이 1m, 플레이어보다 작게). 색은 재질 하나로 붉게 해서 회색 방에서 잘 보이게 한다.
- 적은 `attackRange` 안에 들어오면 `attackInterval`마다 `contactDamage`를 준다.
- `GameLoop`의 규칙: 플레이어 체력이 0이 되거나 플레이어의 높이가 `-10` 아래로 내려가면 전사로 처리한다. 전사하면 조작을 끄고(`SetControlEnabled(false)`), 2초 뒤 현재 장면을 다시 불러온다. 이 처리는 한 번만 일어난다.
- 죽은 적은 공격하지 않는다.

- [x] **Step 1: 스크립트 작성과 컴파일 확인.**
- [x] **Step 2: 길 찾기 지도 굽기.** 바닥에 `NavMeshSurface`를 붙이고 굽는다. 구운 영역이 있는지 확인한다. 방 모양을 바꾸면 다시 구워야 한다.
- [x] **Step 3: 적 프리팹을 만들고 장면에 5마리를 놓는다.** `GameLoop`를 장면에 넣어 플레이어와 적을 연결한다.
- [x] **Step 4: 재생 상태에서 확인.** 적과 플레이어 사이의 거리가 줄어드는지, 닿으면 플레이어 체력이 줄어드는지 `script eval`로 확인한다.
- [x] **Step 5: 경계 상황 확인 (재생 상태에서 `script eval`로).** ① 플레이어 체력을 0으로 만든다 → `PlayerDied`가 한 번만 발생하고 2초 뒤 장면이 한 번만 다시 불린다. ② 전사한 뒤 이동·사격을 요청한다 → 위치와 탄약이 변하지 않는다. ③ 플레이어를 높이 `-11`로 옮긴다 → 전사로 처리된다.
- [x] **Step 6: 확인과 커밋.** 모든 검사 통과, 콘솔 오류 0건. 메시지: `달려드는 적과 전사 후 재시작`.

**끝났다고 보는 기준:** Step 5의 세 가지가 모두 기대대로 동작하고, 적이 플레이어에게 다가와 피해를 준다. 콘솔 오류 0건.

---

### Task 6: 웨이브, 탄약 줍기, 근접 타격

**이 Task가 끝나면:** 적이 무리 지어 계속 몰려오고, 죽은 적이 떨어뜨린 탄약을 주우며 버티고, 탄약이 없어도 `F`로 때릴 수 있다. 여기서부터 게임이 된다.

**쓰는 스킬:** `superpowers:test-driven-development`

**Files:**
- Create: `Core/WaveSchedule.cs`, `Tests/EditMode/WaveScheduleTests.cs`
- Create: `Runtime/Tuning/WaveTuning.cs`, `Runtime/Waves/WaveSpawner.cs`, `Runtime/Combat/AmmoPickup.cs`
- Create: `Assets/Game/Tuning/Waves.asset`, `Assets/Game/Prefabs/AmmoPickup.prefab`
- Modify: `Runtime/Enemies/EnemyCharger.cs`, `Runtime/Player/PlayerWeapon.cs`, `Runtime/Flow/GameLoop.cs`, `Arena.unity`

**Interfaces:**
- Consumes: `EnemyCharger.Init`, `EnemyCharger.Died`, `PlayerWeapon.Ammo.AddReserve(int)`, `Cooldown`
- Produces:

```csharp
public static class WaveSchedule {
    public static int EnemyCount(int wave, int first, int addPerWave, int cap);
}
public sealed class WaveSpawner : MonoBehaviour {
    public int Wave { get; }                  // 1부터
    public int Alive { get; }
    public event Action<int> WaveStarted;
    public void Begin(Damageable target, PlayerWeapon weapon);
}
public sealed class AmmoPickup : MonoBehaviour {
    public void Init(int amount, PlayerWeapon weapon);   // 플레이어가 닿으면 AddReserve 후 사라짐
}
```

- 1단계의 웨이브는 끝없이 이어진다. 구역을 정리하고 문이 열리는 구조는 2단계에서 만든다.
- 적은 장면에 놓인 출현 지점(빈 오브젝트 4개 이상, 방 구석에 배치) 중 플레이어에게서 가장 먼 곳부터 `spawnInterval` 간격으로 나온다. 한 웨이브의 적이 모두 죽으면 `secondsBetweenWaves` 뒤에 다음 웨이브가 시작된다. 동시에 살아 있는 적은 `maxAlive`를 넘지 않는다.
- 적이 죽으면 `ammoDropChance` 확률로 그 자리에 `ammoDropAmount`만큼의 탄약을 떨어뜨린다. 예비 탄약이 가득이면 줍지 않고 남는다.
- 근접 타격: `RequestMelee()`는 `meleeCooldown`마다, 카메라 앞 `meleeRange` 안에서 가장 가까운 `Damageable`에 `meleeDamage`를 준다. 탄약과 무관하게 항상 쓸 수 있다.

- [x] **Step 1: 실패하는 검사 작성 (`WaveScheduleTests.cs`).**

```csharp
[TestCase(1, 4)] [TestCase(2, 6)] [TestCase(9, 20)] [TestCase(50, 20)] [TestCase(0, 4)] [TestCase(-3, 4)]
public void EnemyCount_grows_then_caps(int wave, int expected) =>
    Assert.AreEqual(expected, WaveSchedule.EnemyCount(wave, first: 4, addPerWave: 2, cap: 20));
```

- [x] **Step 2: 실패 확인 후 `WaveSchedule` 구현.** 새 검사 6개 통과.
- [x] **Step 3: `WaveSpawner`, `AmmoPickup`, 근접 타격 작성.** 컴파일 확인.
- [x] **Step 4: 출현 지점 배치.** 방의 네 구석에 출현 지점을 놓는다. Task 5에서 놓았던 적 5마리는 지운다. 탄약 줍기 프리팹은 임시로 노란 작은 Cube다.
- [x] **Step 5: 재생 상태에서 확인.** 웨이브가 시작되어 `Alive`가 늘고, 적을 모두 없애면 `secondsBetweenWaves` 뒤에 `Wave`가 2가 되는지 확인한다.
- [x] **Step 6: 경계 상황 확인.** 탄창과 예비 탄약을 0으로 만든다 → 사격·재장전을 요청해도 오류가 없고, 근접 타격으로 적의 체력이 줄고, 탄약 줍기에 닿으면 예비 탄약이 늘어난다.
- [x] **Step 7: 확인과 커밋.** 모든 검사 통과, 콘솔 오류 0건. 메시지: `웨이브, 탄약 줍기, 근접 타격`.

**끝났다고 보는 기준:** EditMode 검사 21개와 PlayMode 검사 1개가 통과한다. 재생 상태에서 웨이브가 2 이상으로 넘어간다. Step 6이 기대대로 동작한다.

---

### Task 7: 화면 표시

**이 Task가 끝나면:** 체력, 탄약, 대시 남은 횟수, 웨이브 번호, 조준점이 화면에 보이고, 죽으면 안내 문구가 뜬다.

**쓰는 스킬:** `create-ui`(먼저 읽고 UI Toolkit과 uGUI 중 하나를 정한다. 정한 이유를 Jay에게 한 줄로 알린다)

**Files:**
- Create: `Runtime/Ui/Hud.cs`와 정한 UI 방식에 필요한 자산
- Modify: `Runtime/Flow/GameLoop.cs`, `Arena.unity`

**Interfaces:**
- Consumes: `Player.Body.Health`, `PlayerWeapon.Ammo`, `PlayerWeapon.IsReloading`, `PlayerMotor.Dash`, `WaveSpawner.Wave`, `GameLoop.PlayerDied`
- Produces:

```csharp
public sealed class Hud : MonoBehaviour {
    public void Bind(Player player, WaveSpawner waves, GameLoop loop);
}
```

배치는 설계 문서 4절의 그림을 따른다.

| 위치 | 내용 | 글자 |
|---|---|---|
| 위 가운데 | 웨이브 번호 (설계의 "구역 3 / 9" 자리. 구역은 2단계에서 생긴다) | `웨이브 3` |
| 한가운데 | 조준점 (작은 원) | 없음 |
| 조준점 바로 아래 | 대시 남은 횟수 (막대 `dashCharges`개, 쓴 것은 흐리게) | 없음 |
| 왼쪽 아래 | 체력 숫자와 막대 | `체력` |
| 오른쪽 아래 | 무기 이름, 탄창 수(크게), 예비 탄약 | `소총`, `24`, `/ 96`. 재장전 중에는 `재장전 중` |
| 화면 가운데 (전사했을 때만) | 안내 문구 | `전사 — 다음 대원 투입 준비 중` |

- 한글이 깨지지 않는 글꼴을 쓴다. 기본 글꼴에 한글이 없으면 사용 허락 조건이 자유로운 한글 글꼴(예: Noto Sans KR, SIL Open Font License)을 넣고, 출처와 허락 조건을 `Colony/Assets/Game/Fonts/README.md`에 적는다.

- [x] **Step 1: `create-ui` 스킬을 읽고 방식을 정한다.**
- [x] **Step 2: `Hud` 작성과 장면 연결.** 컴파일 확인.
- [x] **Step 3: 화면 확인.** 1920×1080 해상도에서 화면을 캡처해 글자가 깨지지 않고 표의 위치에 있는지 본다.
- [x] **Step 4: 확인과 커밋.** 콘솔 오류 0건. 메시지: `전투 화면 표시`.

**끝났다고 보는 기준:** 사격하면 탄약 숫자가 줄고, 맞으면 체력 막대가 줄고, 대시하면 막대가 흐려졌다 다시 차고, 웨이브가 바뀌면 번호가 바뀌고, 죽으면 안내 문구가 뜬다. 한글이 깨지지 않는다.

---

### Task 8: 손맛 다듬기 (재밌어질 때까지 반복)

**이 Task가 끝나면:** 쏘는 느낌, 맞히는 느낌, 맞는 느낌이 화면에서 느껴진다. 도우미가 후보 효과를 모두 넣은 뒤 Jay가 플레이해 보고, Jay가 만족할 때까지 의견을 받아 고친다.

**쓰는 스킬:** `craft-game-floors`(`references/game-feel.md`, `camera-rigs.md`. 소리 관련 항목은 4단계로 미룬다)

**Files:**
- Modify: `Runtime/Player/PlayerWeapon.cs`, `Runtime/Player/PlayerLook.cs`, `Runtime/Enemies/EnemyCharger.cs`, `Runtime/Ui/Hud.cs`, 수치 자산들
- Create: 필요할 때만 `Runtime/Feel/` 아래에 한 가지 효과당 한 파일

**후보 목록** (위에서부터 하나씩. `game-feel.md`를 읽고 순서와 값을 조정한다. 효과마다 세기를 수치 자산에 넣어 0으로 끌 수 있게 한다)

1. 사격할 때 카메라가 살짝 위로 튀었다 돌아온다.
2. 적이 맞으면 잠깐 하얗게 번쩍이고 뒤로 밀린다.
3. 적을 맞히면 조준점에 짧은 표시가 뜬다.
4. 내가 맞으면 화면 가장자리가 붉어지고 카메라가 흔들린다.
5. 적이 죽을 때 작은 조각으로 흩어진다.
6. 대시할 때 시야가 잠깐 넓어진다.
7. 총구에서 짧은 섬광이 나온다.

- [x] **Step 1: 후보 목록의 효과를 위에서부터 하나씩 넣는다.** 하나 넣을 때마다 컴파일, 검사, 콘솔을 확인하고 커밋한다.
- [x] **Step 2: 수치의 시작값을 다듬는다.** 적의 속도와 수, 탄약 양, 방 크기를 본다. 기준은 "탄약이 아슬아슬하게 모자라서 적에게 달려들어야 하는" 흐름이다.
- [x] **Step 3: Jay에게 플레이를 부탁한다.** 조작 키와 눈여겨볼 곳을 알려 준다.
- [x] **Step 4: Jay의 의견을 받아 고친다.** 효과의 세기, 수치, 방 모양 중 무엇이든 해당한다. 고칠 때마다 검사와 콘솔을 확인하고 커밋한다.
- [x] **Step 5: Jay에게 묻는다. "10분 이어서 플레이하고 한 판 더 하고 싶은가?"** 아니라면 Step 3으로 돌아간다.

**끝났다고 보는 기준:** Jay가 10분 동안 이어서 플레이한 뒤 "한 판 더 하고 싶다"고 말한다.

---

### Task 8b: 마지막 플레이 의견 반영 (2026-12-13 추가)

**이 Task가 끝나면:** 감도를 게임 안에서 조절할 수 있고, 적이 처음에는 느리게 오며, 맞은 적의 체력과 레이더 위 적의 위치가 보인다. 내용은 설계 4절 "첫 플레이 의견으로 더한 것"이다.

**Files:**
- Create: `Core/FireGate.cs`(검토 반영에서 이미 만듦), `Core/Radar.cs`, `Runtime/Enemies/EnemyHealthBar.cs`, `Tests/EditMode/RadarTests.cs`
- Modify: `Core/WaveSchedule.cs`, `Runtime/Tuning/WaveTuning.cs`, `Runtime/Waves/WaveSpawner.cs`, `Runtime/Enemies/EnemyCharger.cs`, `Runtime/Player/PlayerLook.cs`, `Runtime/Player/PlayerControls.cs`, `Runtime/Player/Player.cs`, `Runtime/Ui/Hud.cs`, `AgentScripts/ArenaBuilder.cs`, 관련 검사 파일

- [ ] **Step 1: 웨이브별 적 속도.** 검사 먼저: `WaveSchedule.EnemySpeed(wave, first, addPerWave, max)`가 웨이브 1에 first, 웨이브마다 addPerWave씩 늘고 max에서 멈춘다. 웨이브 1에 나온 적의 이동 속도가 4, 웨이브 2는 4.25다. 수치: `WaveTuning.firstWaveSpeed 4`, `speedPerWave 0.25`, 상한은 `EnemyTuning.moveSpeed 6`.
- [ ] **Step 2: 감도 조절 키.** 검사 먼저: `PlayerLook.AdjustSensitivity(+1)`은 10% 올리고 `-1`은 10% 내리며 0.05~2.0 안에 머문다. 화면 표시가 "마우스 감도 0.33"을 잠깐 보였다가 감춘다. 저장(PlayerPrefs)은 실제 장면의 플레이어에만 켠다. 검사에서 저장된 값을 건드리지 않기 위해서다.
- [ ] **Step 3: 적 체력 막대.** 검사 먼저: 막 나온 적은 막대가 없고, 맞으면 막대가 보이며 채워진 비율이 남은 체력 비율과 같다. 막대는 카메라를 향하는 사각형 두 장(바탕, 채움)이고 충돌체가 없다.
- [ ] **Step 4: 레이더.** 검사 먼저: `Radar.Project(dx, dz, yaw, range)`가 정면의 적을 위쪽에, 오른쪽의 적을 오른쪽에 놓고, 몸을 돌리면 함께 돌며, 반경 밖의 적은 가장자리에 붙인다. 화면 표시가 살아 있는 적 수만큼 점을 보인다.
- [ ] **Step 5: 확인.** 전체 검사, 콘솔 오류 0, 1920×1080 화면 캡처로 레이더·체력 막대·감도 표시를 눈으로 확인, 측정용 실행 파일로 적 20마리 성능 재측정(59장 이상), 새 코드에 내장 코드 검토 한 번.

**끝났다고 보는 기준:** 위 검사가 모두 통과하고, Task 9 Step 7에서 Jay가 다시 플레이한다.

---

### Task 9: 1단계 마무리 확인

**이 Task가 끝나면:** 1단계가 설계의 기준을 만족한다는 것을 숫자와 플레이로 확인했고, 코드 검토를 마쳤다.

**쓰는 스킬:** `unity-cli`(`references/playmode-verification-loop.md`), `code-review`, `superpowers:verification-before-completion`

- [x] **Step 1: 성능 측정 준비.** `Waves.asset`의 `firstWaveCount`를 임시로 20으로 바꾼다. Game 창 해상도를 1920×1080으로 맞춘다.
- [x] **Step 2: 측정.** `playmode-verification-loop.md`의 절차로 재생하고, 적 20마리가 살아 있는 상태(`WaveSpawner.Alive == 20`)에서 5초 동안의 평균 초당 화면 수를 `unity command script eval`로 읽어 숫자로 남긴다. Expected: 60 이상(화면 주사율이 60이면 59 이상).
- [x] **Step 3: 기준에 못 미치면.** 원인을 `demiurge:debug`로 찾아 고친 뒤 Step 2를 다시 한다. 에디터 자체의 부담이 의심되면 `unity-cli`의 `build-run-test.md`를 읽고 Mac용 실행 파일을 만들어 그 안에서 다시 잰다.
- [x] **Step 4: `firstWaveCount`를 원래 값으로 되돌린다.** `git diff`로 되돌려졌는지 확인한다.
- [x] **Step 5: 전체 검사.** `unity command test run --mode all --async-tests true --project-path "$PROJECT"` → 실패 0. `unity command console status` → 오류 0건.
- [x] **Step 6: 코드 검토.** `/code-review`를 실행하고, 실제 결함으로 확인된 것을 고친 뒤 Step 5를 다시 한다.
- [ ] **Step 7: Jay의 최종 플레이.** 10분 동안 이어서 플레이한다.
- [ ] **Step 8: 커밋하고 2단계 계획을 시작할지 Jay에게 묻는다.** 메시지: `1단계 완료`.

**끝났다고 보는 기준 (이 계획 전체의 완료 조건)**

| 기준 | 확인 방법 |
|---|---|
| 방 하나에서 달리기·점프·대시·사격·근접 타격으로 떼로 달려드는 적과 싸우고, 탄약을 줍고, 체력과 탄약이 보이고, 죽으면 다시 시작된다 | Step 7의 플레이 |
| Jay가 10분 이어서 플레이한 뒤 "한 판 더 하고 싶다"고 판단한다 | Step 7 뒤 Jay의 답 |
| 적 20마리가 동시에 있을 때 1920×1080에서 초당 60장 | Step 2의 숫자 |
| 자동 검사 전부 통과, 콘솔 오류 0건 | Step 5의 출력 |
| 검토에서 나온 결함이 남아 있지 않다 | Step 6 |
