# 4단계: 겉모습과 소리 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 회색 상자 게임에 겉모습(재질, 소품, 조명, 적·무기 모델, 효과)과 소리(효과음, 음악)를 입힌다. 앞쪽 구역은 붉은 비상등, 뒤쪽은 빛나는 둥지. 싸움의 규칙과 방 모양은 그대로, 20마리·보스전에서 초당 60장.

**Architecture:** 방 모양(충돌·길 찾기)은 그대로 두고, 조립 도구가 상자마다 실제 크기에 맞춰 무늬가 반복되는 메시(BoxUv)와 사진 재질을 입히며 소품·조명을 규칙으로 놓는다. 깊이별 분위기는 Core의 규칙(깊이 → 분위기 종류)과 수치 자산(AtmosphereTuning)으로 판 진행이 구역을 만들 때 적용한다. 적은 받은 모델을 지금 적 오브젝트의 몸(Shape) 자리에 넣고, 적의 행동(Action)을 Animator 상태로 옮긴다. 소리는 장면마다 하나인 SoundBoard가 사건(SoundCue)을 받아 재생하고, 음악은 MusicPlayer가 장면에 맞춰 튼다.

**Tech Stack:** Unity 6000.7.0f1, URP 17.7(Forward+, HDR, Lit/Particles 셰이더), Mecanim(Animator), ParticleSystem, AudioMixer, uGUI + TextMesh Pro, Unity Test Framework, Unity CLI(`~/.unity/bin/unity`).

**Spec:** `/Users/jay/workspace/nestfall/docs/superpowers/specs/2026-12-14-stage4-look-and-sound-design.md` (바탕: `docs/superpowers/specs/2026-12-13-colony-shooter-design.md` 5절 4단계)

## Global Constraints

- Unity `6000.7.0f1`, URP, 대상 기기 Mac, 키보드와 마우스.
- 성능: 기준 장비(Apple M5 MacBook Air)에서 1920×1080, 적 20마리(섞임)와 보스전 모두 초당 60장(측정값 59 이상).
- 외부 재료는 CC0 또는 CC-BY만. 저장소가 공개이므로 받은 원본(zip, 고해상도)은 올리지 않고 줄인 결과(텍스처 최대 2K, 적·무기 1K~2K)만 올린다. CC-BY는 게임의 제작진 목록과 저장소의 출처 문서(`Colony/Assets/Game/Art/CREDITS.md`)에 작품·작가·링크·사용 조건을 적는다.
- 방의 모양, 충돌, 길 찾기, 적의 행동 규칙과 수치는 바꾸지 않는다. 예고 동작은 모델 동작으로 바꾸되 길이는 그대로.
- 보스의 "알 낳기" 동작은 쓰지 않는다. 다른 작품의 이름·괴물·부대·생김새를 쓰지 않는다.
- 미리 구운 조명은 쓰지 않는다(구역은 판마다 프리팹에서 만들어진다). 실시간 조명(Forward+)과 빛나는 재질.
- 게임 속 글자는 한국어. 커밋하면 바로 `git push`(갈래 `stage4-look-and-sound`). main 합치기·강제 push·PR은 Jay가 요청할 때만.
- Jay에게 Unity 화면 작업을 시키지 않는다. Jay가 하는 일은 Sketchfab 파일 받기(Task 1에서 목록 안내)와 플레이뿐.
- 확인 스크립트는 `playcheck.sh`로만 돌린다(Jay의 저장 파일 보호). 검사 도우미의 반복에는 상한을 둔다.
- 커밋 끝줄: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`

## Review Focus

| 상황 | 기대하는 동작 | 검사가 있는 곳 |
|---|---|---|
| 구역 수가 9가 아닌 판(검사의 3구역 판, 나중의 조정) | 깊이별 분위기가 구역 수에 비례해 나뉘고, 둥지 중심은 언제나 가장 짙은 둥지 | Task 3 `Atmosphere_scales_with_the_zone_count` |
| 소리가 한꺼번에 많이 남(떼 생물 20마리가 동시에 맞고 죽음, 산탄총 알갱이 8개) | 같은 소리는 한 프레임에 정해진 수까지만 나고, 오래된 소리부터 끊는다. 귀가 터지거나 소리가 밀리지 않는다 | Task 5 `Same_cue_is_capped_per_frame` |
| 적이 동작 중에 죽음(예고·공격 도중) | 동작이 멈추고 사라지는 효과가 한 번만 나며, 쓰러진 뒤 공격 판정이나 소리가 나지 않는다 | Task 9 `Death_mid_attack_plays_once_and_stops` |
| 무기를 빨리 바꿈(1→2→3→1) | 손에 든 모델이 언제나 지금 무기이고, 총구 불꽃이 그 무기의 총구에서 난다 | Task 11 `View_model_follows_quick_switches` |
| 장면이 바뀌는 순간(전사 → 수송선, 엔딩 → 수송선) | 음악이 겹치거나 끊기며 튀지 않고, 앞 장면의 소리가 다음 장면에 남지 않는다 | Task 6 `Music_changes_cleanly_on_scene_change` |

## 이 계획을 쓰기 전에 확인한 것

- 렌더러: URP 17.7, `PC_Renderer` 렌더링 방식 Forward+(`m_RenderingMode: 2`), HDR 켬, 추가 조명 물체당 4개. 지금 Run 장면에는 태양광 하나와 기본 하늘뿐이고 Volume이 없다. 구역은 천장이 없다.
- 구역·수송선의 벽은 `GameObject.CreatePrimitive(Cube)`를 늘린 것이라 기본 재질로는 무늬가 늘어난다. 그래서 상자마다 크기에 맞춘 UV 메시를 만든다(BoxUv). Shader Graph 자산을 코드로 만들지 않는다.
- 지금 겉모습을 내는 코드: `MuzzleFlash`(총구 공·빛, 총 반동), `ExplosionFlash`(주황 공), `DeathBurst`·`DebrisBurst`(조각), `HitFlash`(맞으면 흰색, 대상 Renderer 지정), 적 프리팹의 `Shape`(예고 때 크기 바꾸는 몸), `Door`(문짝 0.4초).
- 소리는 지금 없다(AudioListener만 플레이어 카메라에).
- 재료 조사(2026-12-14): Blight 4종 모두 CC BY 4.0·로그인 필요·**쓰러지는 동작 없음**, Bile Siren에 뱉는 동작 없음, Pteran 공격은 Headbutt 하나, Queen은 Vomit Attack·Fire Sweep Attack·Leap·Take Damage·Scared Idle 등 14개. 원본 형식 FBX.

## 모든 명령에 공통으로 쓰는 것 / 모든 Task의 마지막에 하는 일

3단계 계획과 같다: `recompile.sh` → `run-tests.sh all`(실패 0) → `console status`(오류 0) → 글꼴 파일 바뀜 되돌리기 → 장면을 다시 만들었으면 에디터에 Ship 장면 → 커밋 후 push. 받은 원본은 저장소 밖 `~/Downloads/nestfall/`(Jay가 받은 것)과 스크래치 폴더(도우미가 받은 것)에 둔다.

## 쓰는 스킬

| Task | 스킬 |
|---|---|
| 전부 | `superpowers:test-driven-development`, `unity-cli` |
| 2, 3, 12 (조명·안개·화면 효과) | `light-scene`, `urp-postprocessing` |
| 5, 6 (소리) | `unity:audio-setup-mixers`, `route-audio-to-mixer-groups`, `optimize-audio` |
| 4 (효과) | `craft-game-floors`(`references/game-feel.md`) |
| 9, 10 (적 동작) | `craft-game-floors` |
| 13 | 측정(`bench.sh`), `code-review` |

## File Structure

경로는 `Colony/Assets/Game/` 기준.

```
Core/
  Credits.cs          외부 재료 목록(제목, 작가, 링크, 사용 조건, 쓰임)과 제작진 글
  Atmosphere.cs       깊이 → 분위기 종류(비상등, 번짐, 둥지, 둥지 중심)
  CreatureAnim.cs     적의 행동 → 동작 이름
Runtime/Art/
  BoxUv.cs            크기에 맞춰 무늬가 반복되는 상자 메시
  ZoneDressing.cs     구역의 비상등·작업등·둥지 덮개·빛나는 둥지(분위기 적용)
  AtmosphereTuning.cs 분위기 종류별 수치(조명 색·밝기·깜빡임, 둥지 덮임, 안개, 주변광)
  Flicker.cs          비상등 깜빡임
  Pulse.cs            둥지의 빛 맥동
  CreatureAnimator.cs 적 행동 → Animator, 죽을 때 사라지는 효과
  WeaponViews.cs      손에 든 무기 모델 바꾸기, 총구 위치
  Effects.cs          파티클 효과 생성(총구, 맞은 자리, 체액, 폭발, 점액, 불, 증기)
Runtime/Audio/
  SoundCue.cs, SoundBank.cs, SoundBoard.cs, SoundHooks.cs, CreatureVoice.cs, Footsteps.cs, MusicPlayer.cs
Art/                  (새 폴더) 줄인 재료: Materials, Textures, Models, Effects, CREDITS.md
Audio/                (새 폴더) 줄인 소리, Mixer, SoundBank.asset
AgentScripts/
  AssetImport.cs      (새로) 받은 재료를 줄여 Art/·Audio/로 들여오기
  DressingBuilder.cs  (새로) 구역·수송선·둥지 중심에 재질·천장·소품·조명 입히기
  ZoneBuilder.cs, ArenaBuilder.cs, RunBuilder.cs, ShipBuilder.cs (고침)
```

---

### Task 1: 재료 받기와 출처 목록

**이 Task가 끝나면:** 로그인 없이 받을 수 있는 재료(벽·바닥 재질, 소품 키트, 배관, 효과음, 음악)가 줄인 크기로 들어오고, 출처 목록이 코드와 문서에 생긴다. 엔딩의 제작진 장이 이 목록으로 만들어진다. **Jay에게 Sketchfab 10개 받기를 부탁한다**(아래 목록, 이 Task를 시작할 때 보내 다른 Task와 나란히 진행).

**Files:** Create `Core/Credits.cs`, `Art/CREDITS.md`, `AgentScripts/AssetImport.cs`, `Tests/EditMode/CreditsTests.cs`; Modify `Core/Story.cs`(제작진 글을 Credits에서), `.gitignore`(받은 원본 폴더)

**Interfaces:**
- Produces: `CreditEntry { string Title; string Author; string Url; string License; string Use; }`, `Credits.All`, `Credits.RequiresAttribution(CreditEntry)`(CC BY 계열이면 true), `Credits.Text()`(제작진 장의 글), `Story.Credits => Credits.Text()`
- `AssetImport`: `ImportTexture(string source, string target, int maxSize)`(JPG/PNG를 최대 크기로 줄여 저장), `PackMetallicSmoothness(string metal, string roughness, string target)`(URP Lit의 금속·매끄러움 맵), `ImportAudio(string source, string target)`

- [x] **Step 1: 실패하는 검사**

```csharp
[Test] public void Credits_use_only_cc0_or_cc_by()          // 모든 항목 License가 "CC0" 또는 "CC BY 3.0"/"CC BY 4.0"
[Test] public void Every_attribution_credit_is_in_the_ending() // RequiresAttribution인 항목마다 Credits.Text()에 제목과 작가가 들어 있다
[Test] public void Credits_text_keeps_the_people()            // "만든 사람   Jay", "개발 도움   Claude", 글꼴 줄이 그대로
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 받기.** 스크래치의 빈 폴더마다 받는다(받은 파일은 실행하지 않는다): ambientCG 7종 1K/2K(MetalPlates017A, MetalWalkway010·014, PaintedMetal017, Rust009, Metal063, Concrete034), Modular Sci-Fi MegaKit Standard(OGA), Poly Haven modular_industrial_pipes_01·mounted_fluorescent_lights, Kenney Sci-fi·Impact·Interface Sounds, 80 CC0 creature SFX 1·2, The Free Firearm Sound Library(필요한 파일만 꺼냄), Steam release sounds, 2 High Quality Explosions, incompetech 3곡. 각 원래 페이지의 사용 조건 문장을 `CREDITS.md`에 옮긴다.
- [x] **Step 4: 들여오기.** `AssetImport`로 텍스처는 2K 이하, 소리는 효과음 22.05kHz 모노(Vorbis), 음악 44.1kHz 스테레오 스트리밍으로 `Art/`·`Audio/` 아래에 둔다. `Credits.All`에 위 재료와 Jay가 받을 10개(Sketchfab)를 모두 넣는다(아직 없는 것은 Task 8에서 파일이 들어온다).
- [x] **Step 5: Jay에게 받기 목록 보내기.** 표: 이름 | 링크 | 받을 것("Original format"과 "glTF" 둘 다) | 넣을 곳 `~/Downloads/nestfall/<이름>/`. 대상: Blight Bug, Bile Siren, Pteran - Humanoid Beetle, Fireborne Blight Queen, AR-H470, RL0N-25, Grenade Launcher GL-06, FREE [Military Soldier] RIGGED, PBR material biomasse, Living Flesh Blob.
- [x] **Step 6: 검사 통과, 저장소 크기 확인(`du -sh Colony/Assets/Game/Art Colony/Assets/Game/Audio`, 200MB 이하), 커밋 "재료 받기와 출처 목록" 후 push.**

---

### Task 2: 상자 재질과 천장

**이 Task가 끝나면:** 13개 방(구역 12 + 둥지 중심)과 수송선의 벽·바닥·기둥·문에 금속 재질이 실제 크기로 반복되어 입혀진다(늘어나지 않음). 구역에 천장이 생기고 태양광 대신 실내 조명이 비친다(Task 3 전까지는 고르게 밝은 임시 조명).

**Files:** Create `Runtime/Art/BoxUv.cs`, `AgentScripts/DressingBuilder.cs`, `Tests/PlayMode/BoxUvTests.cs`, `Art/Materials/*.mat`; Modify `AgentScripts/ZoneBuilder.cs`(상자를 만들 때 BoxUv와 재질), `ShipBuilder.cs`, `RunBuilder.cs`(태양광 끄기), `checks/zones.cs`(기본 재질이 남은 상자 세기)

**Interfaces:**
- Produces: `BoxUv.Make(Vector3 size, float tileMeters) -> Mesh`(각 면의 UV = 면의 가로·세로 / tileMeters, 법선·탄젠트 포함), `DressingBuilder.Material(string name) -> Material`(이름: `Hull`, `Floor`, `Grate`, `Hazard`, `Rust`, `Concrete`, `Door`, URP Lit, 금속·매끄러움 맵 포함)

- [x] **Step 1: 실패하는 검사**

```csharp
[Test] public void Uvs_repeat_by_real_size()    // size (4, 2, 1), tile 2 → +Z면 UV 범위 (0..2, 0..1), +X면 (0..0.5, 0..1)
[Test] public void Mesh_keeps_the_unit_cube_shape()   // 꼭짓점 24개, 경계 상자 1×1×1(크기는 transform이 맡음), 법선 6방향
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 메시는 크기별로 한 번 만들어 구역 프리팹 옆의 메시 자산 하나(`Zones/Meshes.asset`, AddObjectToAsset)에 모은다. 재질 배치 규칙: 바닥 `Floor`(구덩이·다리 바닥 `Grate`), 둘레 벽 `Hull`, 기둥·상자 `Concrete` 또는 `Rust`, 문 `Door`(경고 줄무늬 `Hazard` 띠), 천장 `Hull`. 천장은 각 방의 가장 높은 바닥 + 4m 위(두 층 저장고 등은 위층 + 4m), 길 찾기에 들어가지 않게 굽기 뒤에 더한다. 태양광은 끄고 주변광을 어둡게(Task 3에서 분위기가 덮어씀).
- [x] **Step 4: 조립 다시 실행(ZoneBuilder 전부, BuildNestCore, ShipBuilder, RunBuilder), `checks/zones.cs`로 기본 재질 0·길 찾기 삼각형 수가 전과 같은지 확인, 캡처 3장(구역 둘, 수송선), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "상자 재질과 천장" 후 push.**

---

### Task 3: 깊이별 분위기와 소품·조명

**이 Task가 끝나면:** 구역에 배관·환기구·조명·상자 소품이 놓이고, 판에서 몇 번째 구역이냐에 따라 1~4는 붉은 비상등이 깜빡이고 증기가 오르며, 5~6은 살덩이가 번지기 시작하고, 7~9는 청록·보라 둥지, 둥지 중심은 가장 짙은 둥지가 된다(둥지 재질은 Task 12에서 실제 텍스처로 바뀌고, 그 전에는 빛나는 색 재질). 빛 번짐·안개·가장자리 어둡게가 깊이마다 바뀐다.

**Files:** Create `Core/Atmosphere.cs`, `Runtime/Art/ZoneDressing.cs`, `AtmosphereTuning.cs`, `Flicker.cs`, `Pulse.cs`, `Tuning/Atmosphere.asset`, `Tests/EditMode/AtmosphereTests.cs`, `Tests/PlayMode/ZoneDressingTests.cs`; Modify `DressingBuilder.cs`, `RunDirector.cs`, `RunBuilder.cs`(Volume), `Tests/PlayMode/RunDirectorTests.cs`

**Interfaces:**
- Produces: `enum AtmosphereKind { Emergency, Spreading, Nest, Core }`, `Atmosphere.For(int depth, int zoneCount) -> AtmosphereKind`(깊이/구역 수 ≤ 4/9 비상등, ≤ 6/9 번짐, 그 위 둥지, 구역 수 초과는 둥지 중심)
- `AtmosphereTuning`: 종류마다 `emergencyColor`, `emergencyIntensity`, `flickerAmount`, `workLightIntensity`, `nestCoverage`(0~1), `nestGlowColor`, `fogColor`, `fogDensity`, `ambientColor`, `bloomIntensity`, `vignetteIntensity`; `Profile(AtmosphereKind) -> AtmosphereProfile`
- `ZoneDressing`(구역 프리팹에 붙음): 직렬화 `Light[] emergencyLights`, `Light[] workLights`, `GameObject[] nestGrowth`(덮이는 순서), `ParticleSystem[] steam`; `Apply(AtmosphereProfile)`, `int NestShown`
- `RunDirector`: 직렬화 `AtmosphereTuning atmosphere`, `Volume volume`; 구역을 만들 때 `ZoneDressing.Apply`, 들어갈 때 안개·주변광·Volume을 그 구역의 것으로

- [x] **Step 1: 실패하는 검사**

```csharp
[Test] public void Depth_picks_the_atmosphere()            // 9구역: 1·4 → Emergency, 5·6 → Spreading, 7·9 → Nest, 10 → Core
[Test] public void Atmosphere_scales_with_the_zone_count()   // 3구역: 1 → Emergency, 2 → Spreading, 3 → Nest, 4 → Core
[UnityTest] public IEnumerator Dressing_follows_the_profile()   // nestCoverage 0.5, 둥지 8개 → NestShown 4(앞의 넷), 비상등 색·밝기, 증기는 Emergency에서만
[UnityTest] public IEnumerator Run_applies_the_atmosphere_by_depth()   // 3구역 검사 판: 구역 1 Emergency, 다음 구역 Spreading, 둥지 중심 Core, 들어가면 RenderSettings.fogColor가 그 분위기
```

- [x] **Step 2: 실행해서 실패 확인.**
- [x] **Step 3: 구현.** 소품 규칙(DressingBuilder): 둘레 벽을 따라 6~8m마다 벽 조명 한 쌍(비상등 빨강 + 작업등 흰색, 실시간, 그림자 없음, 범위 8m), 천장 모서리를 따라 배관(Poly Haven), 벽 아래 환기구·상자·배럴(MegaKit, 출현 지점·문·무기 자리에서 2m 떨어진 곳만, 충돌체 없음 — 길 찾기와 싸움에 영향 없게), 바닥 틈 증기(DressingBuilder가 만드는 단순한 ParticleSystem, Task 4에서 연기 텍스처로 바꿈). 둥지 덮개: 벽·모서리·천장에 붙는 납작한 덩어리 8~16개를 문에서 먼 순서로 만들어 두고 비율만큼 켠다. 조명은 구역마다 12개 이하(Forward+).
- [x] **Step 4: 조립 다시 실행, 재생 확인(`checks/run.cs`로 깊이 1·5·8·둥지 중심 캡처 4장), 측정(`bench.sh` 59 이상), 콘솔 오류 0.**
- [x] **Step 5: 커밋 "깊이별 분위기와 소품·조명" 후 push.**

---

### Task 4: 효과

**이 Task가 끝나면:** 총구 불꽃(무기마다 크기), 맞은 자리 불꽃·먼지, 적이 맞으면 청록 체액, 유탄 폭발(불꽃·연기·빛), 점액 탄의 꼬리와 튐, 증기가 파티클로 난다. 회색 공 표시(ExplosionFlash, 총구 공, 맞은 자리 흰 공)는 이것으로 바뀐다.

**Files:** Create `Runtime/Art/Effects.cs`, `Art/Effects/*`(파티클 프리팹, 코드로 만든 둥근 점·연기 텍스처), `Tests/PlayMode/EffectsTests.cs`; Modify `MuzzleFlash.cs`, `Combat/Explosion.cs`·`ExplosionFlash.cs`(지움), `PlayerWeapon.cs`(맞은 자리 표시), `AcidGlob.cs`, `AgentScripts/ArenaBuilder.cs`

**Interfaces:**
- Produces: `enum EffectKind { Muzzle, Spark, Goo, Explosion, Spit, SpitSplash, Fire, Steam }`, `Effects.Play(EffectKind kind, Vector3 at, Vector3 normal, float scale = 1f)`(장면의 `Effects` 하나가 풀(pool)에서 꺼내 씀, 없으면 아무 일도 안 함), `Effects.PlayedCount(EffectKind)`(검사용 누적)

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Firing_plays_a_muzzle_effect_at_the_muzzle()
[UnityTest] public IEnumerator Hitting_an_enemy_plays_goo_and_hitting_a_wall_plays_sparks()
[UnityTest] public IEnumerator Explosion_plays_once_per_detonation()     // 유탄 1발 → Explosion 1, 처치 폭발 강화 포함
[UnityTest] public IEnumerator Pool_reuses_effects_under_load()          // 같은 효과 200번 → 활성 파티클 오브젝트 수가 풀 크기(32)를 넘지 않음
```

- [x] **Step 2~4: 실패 확인, 구현(URP Particles/Unlit, 더하기 섞기, 텍스처는 AssetImport가 코드로 만든 64×64 둥근 점·연기), 통과·캡처(사격, 폭발)·측정(59 이상)·콘솔 오류 0.**
- [x] **Step 5: 커밋 "효과" 후 push.**

---

### Task 5: 효과음

**이 Task가 끝나면:** 사격(무기별), 재장전, 빈 탄창, 폭발, 근접, 대시, 플레이어 피격, 적 피격·처치·울음·점액 뱉기, 보스 포효, 문, 보급품 화면·카드 선택, 무기·기록 줍기, 증기, 발소리에 소리가 난다. 소리는 효과음·음악 두 묶음(AudioMixer)으로 나뉜다.

**Files:** Create `Runtime/Audio/SoundCue.cs`, `SoundBank.cs`, `SoundBoard.cs`, `SoundHooks.cs`, `CreatureVoice.cs`, `Footsteps.cs`, `Audio/SoundBank.asset`, `Audio/Main.mixer`, `Tests/PlayMode/SoundTests.cs`; Modify `Door.cs`(열림·닫힘 알림), `SupplyScreen.cs`(열림·고름 알림), `RunBuilder.cs`, `ShipBuilder.cs`, `ArenaBuilder.cs`(적 프리팹에 CreatureVoice)

**Interfaces:**
- Produces: `enum SoundCue { RifleShot, ShotgunShot, LauncherShot, Reload, DryFire, Explosion, Melee, Dash, PlayerHurt, EnemyHurt, EnemyDie, EnemyCall, Spit, BossRoar, DoorOpen, DoorClose, SupplyOpen, CardPick, Pickup, Steam, Footstep, UiClick }`
- `SoundBank`(ScriptableObject): 소리마다 `AudioClip[] clips`, `float volume`, `float pitchJitter`, `int maxPerFrame`
- `SoundBoard`(장면에 하나): `static void Play(SoundCue cue, Vector3 at)`, `static void Play2D(SoundCue cue)`(없으면 아무 일도 안 함), `event Action<SoundCue> Played`, AudioSource 풀 24개, 묶음 `Sfx`
- `Door.Moved`(`event Action<bool>` 열림 true), `SupplyScreen.Opened`·`Chose`(`event Action`)

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Each_event_plays_its_cue()    // 사격(무기별), 문 열림, 보급품 열림·고름, 적 처치, 줍기, 플레이어 피격 → 해당 SoundCue가 Played
[UnityTest] public IEnumerator Same_cue_is_capped_per_frame()   // 한 프레임에 EnemyDie 20번 → Played 최대 maxPerFrame(4)번
[UnityTest] public IEnumerator Shotgun_pellets_make_one_shot_sound()
[UnityTest] public IEnumerator Footsteps_follow_running_not_standing()   // 달리면 0.38초마다, 서 있거나 공중이면 없음
```

- [x] **Step 2~4: 실패 확인, 구현(Mixer는 `unity:audio-setup-mixers` 스킬로 Master/Sfx/Music, 3D 소리 거리 감쇠 2~30m), 통과·재생 확인(소리 사건 목록을 로그로)·콘솔 오류 0.**
- [x] **Step 5: 커밋 "효과음" 후 push.**

---

### Task 6: 음악

**이 Task가 끝나면:** 수송선에서는 "Ossuary 6 - Air", 강하하면 "Industrial Cinematic", 엔딩에서는 "Lasting Hope"가 나온다(모두 Kevin MacLeod, CC BY 4.0). 장면이 바뀌거나 엔딩이 시작될 때 1초 동안 겹치며 넘어간다.

**Files:** Create `Runtime/Audio/MusicPlayer.cs`, `Tests/PlayMode/MusicTests.cs`; Modify `ShipDirector.cs`, `RunDirector.cs`(엔딩), `ShipBuilder.cs`, `RunBuilder.cs`

**Interfaces:**
- Produces: `enum MusicTrack { None, Ship, Combat, Ending }`, `MusicPlayer.Play(MusicTrack track)`(같은 곡이면 그대로), `MusicPlayer.Current`, 묶음 `Music`, 직렬화 곡 세 개

- [x] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator Ship_plays_the_ship_track()
[UnityTest] public IEnumerator Run_plays_combat_and_the_ending_switches()   // Begin → Combat, 보스 처치 후 엔딩이 뜨면 Ending
[UnityTest] public IEnumerator Music_changes_cleanly_on_scene_change()      // Play(Combat) 뒤 Play(Ending): 1초 동안 둘의 볼륨 합이 1을 넘지 않고, 끝나면 앞 곡은 멈춤
```

- [x] **Step 2~4: 실패 확인, 구현, 통과·재생 확인·콘솔 오류 0.**
- [x] **Step 5: 커밋 "음악" 후 push.**

---

### Task 7: 소품 키트로 바꾸는 작은 것들

**이 Task가 끝나면:** 탄약 상자, 무기 상자, 기록 자료판, 수송선 단말기·강하정이 소품 키트(MegaKit) 모델로 바뀐다. 빛기둥(노랑·하늘색)과 크기·충돌은 그대로.

**Files:** Modify `AgentScripts/ArenaBuilder.cs`(AmmoPickup, WeaponCache, RecordPickup), `ShipBuilder.cs`
- [x] **Step 1: 확인 스크립트 기준**: `checks/zones.cs`에 프리팹의 기본 재질·원시 도형(Cube/Capsule 기본 메시) 세기를 더하고, 지금 값(바뀌기 전)을 기록.
- [x] **Step 2: 바꾸기(감지 상자·물리 몸체는 그대로, 겉모습 자식만 교체), 검사 전부 통과, 캡처(수송선, 무기 상자), 원시 도형 수가 줄었는지 확인.**
- [x] **Step 3: 커밋 "소품 모델" 후 push.**

---

### Task 8: Jay가 받은 모델 들여오기

**이 Task가 끝나면:** `~/Downloads/nestfall/`의 10개가 저장소 안 `Art/Models/<이름>/`에 줄인 텍스처(적 1K~2K, 무기 2K)와 함께 들어오고, 출처 목록의 링크·작가가 받은 파일 안의 표기와 맞는지 확인된다. **Jay가 아직 받지 않았으면** Task 9~12를 미루고 Task 13의 측정·확인을 먼저 한다(기록에 남김).

**Files:** Modify `AgentScripts/AssetImport.cs`(모델 들여오기: FBX 우선, 없으면 glTF — glTF면 `com.unity.cloud.gltfast` 패키지를 더함), `Core/Credits.cs`, `Art/CREDITS.md`
- [ ] **Step 1: 파일 확인**: 10개 폴더의 형식·텍스처 수·동작 이름을 표로 기록(조사와 다른 점은 Ruling).
- [ ] **Step 2: 들여오기**: 모델은 Generic rig, 동작 클립은 이름 그대로, 텍스처 줄이기, 적은 재질을 1~2개로 합친다(텍스처 아틀라스), Unity의 메시 LOD 생성을 켠다(없으면 끔).
- [ ] **Step 3: 확인 스크립트로 모델별 삼각형 수·재질 수·동작 목록을 출력, 저장소 크기 확인(Art 전체 300MB 이하), 커밋 "받은 모델 들여오기" 후 push.**

---

### Task 9: 적 모델과 동작 (떼·점액·큰 생물)

**이 Task가 끝나면:** 떼 생물은 Blight Bug, 점액 생물은 Bile Siren, 큰 생물은 Pteran으로 보인다. 걷기·대기·공격·맞음 동작이 행동에 맞춰 나오고, 예고는 공격 동작의 앞부분(같은 길이)으로 보이며, 죽으면 빛나며 쪼그라들어 바닥으로 꺼지고 체액이 튄다(쓰러지는 동작이 없어서). 설계의 "녹아 사라지는 효과(디졸브)"는 움직이는 모델에 쓸 셰이더를 새로 짜야 하므로, 같은 느낌을 빛·쪼그라듦·꺼짐·체액으로 낸다 — 캡처로 녹아내리는 느낌이 부족하면 그때 셰이더를 더하고 기록에 남긴다.

**Files:** Create `Core/CreatureAnim.cs`, `Runtime/Art/CreatureAnimator.cs`, `Tests/EditMode/CreatureAnimTests.cs`, `Tests/PlayMode/CreatureAnimatorTests.cs`; Modify `AgentScripts/ArenaBuilder.cs`(적 프리팹의 Shape 자리에 모델, Animator Controller를 코드로), `Enemy.cs`(죽을 때 바로 없애지 않고 사라지는 효과 뒤 없앰, 그동안 충돌·생각 끔)

**Interfaces:**
- Produces: `enum CreatureMove { Idle, Walk, Attack, HeavyAttack, Hurt }`, `CreatureAnim.For(BruteAction)`, `For(SpitterAction)`, `For(BossAction)`, 떼 생물은 `CreatureAnim.Swarmer(bool moving, bool attacking)`; `CreatureAnimator`: `Init(Enemy enemy, Animator animator)`, `Hurt()`, `Die(Action whenGone)`(0.6초: 빛 → 쪼그라듦 → 0.5m 꺼짐 → whenGone)

- [ ] **Step 1: 실패하는 검사**

```csharp
[Test] public void Brute_wind_up_and_slam_use_the_headbutt()      // SlamWindUp·ChargeWindUp → HeavyAttack, Approach → Walk, Recover → Idle
[Test] public void Spitter_spit_uses_the_heavy_attack()
[Test] public void Boss_actions_map_to_its_moves()                // VolleyWindUp·Volley → Attack(Vomit), SlamWindUp → HeavyAttack(Fire Sweep), ChargeWindUp·Charge → Leap, PhaseShift → Hurt(Scared Idle)
[UnityTest] public IEnumerator Death_mid_attack_plays_once_and_stops()   // 큰 생물이 예고 중 죽음 → Die 한 번, 0.6초 뒤 없어짐, 그 사이 피해 0·Died 한 번·EnemyKilled 한 번
[UnityTest] public IEnumerator Zone_still_clears_after_the_fade()          // 사라지는 동안에도 구역 전투의 살아 있는 수에서는 바로 빠진다
```

- [ ] **Step 2~4: 실패 확인, 구현, 통과·재생 확인(`checks/run.cs` 구역 4·7 캡처 2장)·측정(`bench.sh` 59 이상)·콘솔 오류 0.**
- [ ] **Step 5: 커밋 "적 모델과 동작" 후 push.**

---

### Task 10: 보스 모델과 동작

**이 Task가 끝나면:** 둥지 여왕이 Fireborne Blight Queen으로 보이고, 토하기(점액 연발), 휩쓸기(내려찍기), 뛰어들기(돌진), 단계 바뀜(겁먹은 대기·맞음), 불 뿜기 효과가 난다. 알 낳기는 쓰지 않는다.

**Files:** Modify `AgentScripts/ArenaBuilder.cs`(BuildBossPrefab), `EnemyBoss.cs`(불 효과 위치), `Tests/PlayMode/EnemyBossTests.cs`
- [ ] **Step 1: 실패하는 검사** `Boss_moves_follow_its_actions`(행동 → Animator 상태, CreatureAnim 사용), `Boss_never_lays_eggs`(컨트롤러의 상태 목록에 "Lay Egg" 없음).
- [ ] **Step 2~4: 실패 확인, 구현, 통과·`checks/boss.cs` 캡처(단계마다)·`bench.sh -bench-boss` 59 이상·콘솔 오류 0.**
- [ ] **Step 5: 커밋 "보스 모델과 동작" 후 push.**

---

### Task 11: 무기와 쓰러진 대원

**이 Task가 끝나면:** 손에 든 총이 소총 AR-H470, 산탄총 RL0N-25, 유탄 발사기 GL-06 모델로 바뀌고 반동·총구 불꽃이 그 총에서 난다. 쓰러진 대원은 리깅된 병사 모델이 쓰러진 자세로 누워 있다.

**Files:** Create `Runtime/Art/WeaponViews.cs`, `Tests/PlayMode/WeaponViewsTests.cs`; Modify `Runtime/Tuning/WeaponTuning.cs`(`GameObject viewModel`, `Vector3 viewOffset`, `Vector3 muzzleLocal`), `Player.cs`(gunView → WeaponViews), `AgentScripts/ArenaBuilder.cs`(BuildPlayer, WeaponCache의 대원)

**Interfaces:**
- Produces: `WeaponViews.Show(WeaponTuning weapon)`, `Transform Muzzle`, `GameObject Current`; `PlayerWeapon.Equipped`에 따라 바뀜, `Player.SetArmed(false)`면 모두 숨김

- [ ] **Step 1: 실패하는 검사**

```csharp
[UnityTest] public IEnumerator View_model_follows_quick_switches()   // Give 2개 → Equip 1→2→3→1을 한 프레임씩 → Current가 지금 무기의 모델, MuzzleFlash가 그 Muzzle 자식
[UnityTest] public IEnumerator Unarmed_hides_every_view_model()
```

- [ ] **Step 2~4: 실패 확인, 구현(모델은 카메라 근처 평면에서 벽에 파고들지 않게 작게·가깝게 — 1단계 결정과 같은 방식, 대원 자세는 팔·다리 뼈 몇 개를 돌려 만들고 캡처로 확인), 통과·캡처(무기 셋, 무기 상자)·콘솔 오류 0.**
- [ ] **Step 5: 커밋 "무기와 쓰러진 대원" 후 push.**

---

### Task 12: 둥지 재질, 수송선과 둥지 중심 다듬기

**이 Task가 끝나면:** 둥지 덮개와 둥지 중심이 biomasse 텍스처(청록·보라로 색을 바꾸고 빛나는 부분을 더함)와 맥동하는 살덩이 소품(Living Flesh Blob)으로 보인다. 수송선은 따뜻한 실내 조명, 둥지 중심은 둥지 구멍과 보스 자리가 빛난다.

**Files:** Modify `AgentScripts/AssetImport.cs`(biomasse 색 바꾸기·빛 마스크를 텍스처로 구워 저장), `DressingBuilder.cs`, `ShipBuilder.cs`, `ZoneBuilder.cs`(BuildNestCore), `Tuning/Atmosphere.asset`
- [ ] **Step 1: 확인 기준**: `checks/zones.cs`의 원시 도형·기본 재질 수 0을 목표로, 지금 값 기록.
- [ ] **Step 2: 구현, 조립 다시 실행, 캡처 4장(깊이 6·9, 둥지 중심, 수송선), `bench.sh` 59 이상, 콘솔 오류 0, 원시 도형·기본 재질 0.**
- [ ] **Step 3: 커밋 "둥지 재질과 수송선·둥지 중심" 후 push.**

---

### Task 13: 한 바퀴 확인, 측정, Jay의 플레이

- [x] **Step 1:** `checks/loop.cs`(소리 사건 수·음악 바뀜도 출력하게 늘림), `checks/ship.cs`, `checks/records.cs`, `checks/boss.cs` 모두 통과, 콘솔 오류 0.
- [x] **Step 2:** `bench.sh` 59 이상, `bench.sh -bench-boss` 59 이상(발열을 피해 빌드 뒤 5분 쉬고 잰다).
- [ ] **Step 3:** Jay의 플레이: 분위기(깊이별), 적의 생김새와 동작, 소리 크기와 무게감, 음악. 의견을 수치 자산(분위기, SoundBank 볼륨)으로 바로 반영하고 기록. (아직: Jay의 의견을 받지 못함 — 받은 모델을 넣은 뒤 다시)
- [x] **Step 4:** 커밋 "한 바퀴 확인과 측정" 후 push.

---

### Task 14: 4단계 마무리 확인

| 기준 | 확인 방법 |
|---|---|
| 회색 상자 0 | `checks/zones.cs`(원시 도형·기본 재질 0) + 캡처 + Jay의 플레이 |
| 앞쪽 비상등, 뒤쪽 둥지 | 깊이 1·5·8·둥지 중심 캡처, `Run_applies_the_atmosphere_by_depth` |
| 사격·피격·처치·문·보급품 소리, 음악 셋 | `SoundTests`, `MusicTests`, `checks/loop.cs`의 소리 사건 수 |
| 20마리·보스전 초당 60장 | `bench.sh`, `bench.sh -bench-boss` 59 이상 |
| 출처 표기 | `CreditsTests` + `Art/CREDITS.md`와 `Credits.All`이 같은 목록인지 확인 |
| 자동 검사 전부 통과, 콘솔 오류 0 | `run-tests.sh all`, `console status` |
| 코드 검토 결함 정리 | 내장 `code-review` high + 새 문맥 검토자 1명, 고친 것은 검사 먼저 |

- [ ] **Step 1~7: 위 표를 차례로 확인한다.**
- [ ] **Step 8: 계획 끝에 "4단계를 마치며"를 적고 커밋 "4단계 완료" 후 push. main 합치기와 5단계 시작을 Jay에게 묻는다.**

---

## 4단계 중간 정리 — 받은 모델 전 (2026-12-14)

Jay가 "14번까지 쭉 진행해 달라"고 했지만, 적·보스·무기·쓰러진 대원의 3D 모델은 Sketchfab에서 로그인한 사람만 받을 수 있어 아직 들어오지 않았다(`~/Downloads/nestfall`이 없다). 그래서 계획대로 Task 8~12(받은 모델 들여오기, 적 모델과 동작, 보스 모델, 무기와 대원, 둥지 재질)를 미루고, 나머지(Task 1~7, 13)를 끝낸 뒤 검토까지 마쳤다. **4단계는 아직 끝나지 않았다.** 아래 "다시 시작하는 법"대로 모델을 받으면 이어 간다.

### 지금 게임에서 달라진 것

- **방의 겉모습:** 회색 상자였던 벽·바닥·기둥·상자가 사진 재질(금속 바닥, 격자 위층, 콘크리트 기둥, 녹슨 상자)이 되었고, 방마다 천장(6m)이 생겼다. 막힌 통로 끝에는 "DANGER" 표지.
- **깊이별 분위기:** 판에서 몇 번째 구역이냐에 따라 1~4번째는 붉은 비상등이 깜빡이고 바닥에서 증기가 오르며 흰 작업등이 켜져 있다. 5~6번째는 청록빛 둥지 덩어리가 벽에 번지기 시작하고, 7~9번째는 작업등이 꺼지고 보랏빛 둥지가 덮으며, 둥지 중심은 가장 짙다. 안개·빛 번짐·화면 가장자리 어둡기도 함께 바뀐다. 벽에는 배관·환기구·상자·배럴 같은 소품이 놓인다(부딪히지 않는다 — 길 찾기와 싸움을 바꾸지 않으려고).
- **효과:** 총구 불꽃(무기마다 크기), 벽에 맞으면 불똥과 먼지, 적에 맞으면 청록 체액, 유탄 폭발(불덩이·연기·불똥·잠깐의 빛), 점액 탄의 꼬리와 튐. 예전의 회색·주황 공 표시는 없어졌다.
- **효과음 22종:** 무기마다 다른 사격, 재장전, 빈 탄창, 폭발, 근접, 대시, 피격, 적의 신음·비명·울음·점액, 보스 포효, 문, 보급품 화면, 줍기, 증기, 발소리, 단말기. 떼가 한꺼번에 죽어도 같은 소리는 한 프레임에 몇 번까지만 난다.
- **음악:** 수송선 "Ossuary 6 - Air", 강하하면 "Industrial Cinematic", 엔딩 "Lasting Hope"(Kevin MacLeod). 장면이 바뀔 때 1초 동안 겹치며 넘어가고, 보스를 쓰러뜨린 뒤 2초 정적에는 음악도 멎는다.
- **소품 모델:** 탄약은 손잡이가 노랗게 빛나는 가방, 무기 상자는 뚜껑 열린 상자, 기록은 하늘색 빛 그림이 뜬 받침. 수송선 단말기는 컴퓨터 모델(기록 하늘색·장비 주황 화면), 강하정은 금속 문과 붉은 경고등.
- **제작진 장:** 두 장으로 늘었다. 출처를 밝혀야 하는 재료마다 원래 페이지 링크와 사용 조건 링크를 적었다.

### 완료 기준 확인(지금까지)

| 기준 | 결과 |
|---|---|
| 회색 상자 0 | 방·수송선·소품은 0(남은 원시 도형 3개: 빛기둥 2, 쓰러진 대원 1). **적과 보스는 아직 회색 도형** — 모델을 받은 뒤 |
| 앞쪽 비상등, 뒤쪽 둥지 | 같은 방에 네 분위기를 입혀 같은 자리에서 찍어 확인, 실제 판 진행은 자동 검사(구역 수가 9가 아니어도 비율로) |
| 소리와 음악 | 자동 검사(소리 사건마다, 한 프레임 상한, 음악 겹침), 처음부터 엔딩까지 한 바퀴: 음악 수송선 → 전투 → 엔딩 → 수송선, 소리 22종 모두 한 번 이상 남 |
| 적 20마리·보스전 초당 60장 | Mac 실행 파일 1920×1080 vSync 켬 59.0 / 59.0(끔 346 / 365) |
| 출처 표기 | 게임의 목록과 `Art/CREDITS.md`가 같은 21개, 제작진 장에 링크까지 |
| 자동 검사, 콘솔 오류 | 321개 통과, 오류 0 |
| 코드 검토 | 두 갈래 검토에서 고칠 것 5개를 고침(아래), 작은 것은 기록 |

검토에서 나와 고친 것: 대시 소리가 5초 내내 나는 엔진 소리였다(0.35초로 자름) / 총구 불꽃이 쏘며 움직이면 뒤에 남았다(총구에 붙음) / 소리 설정을 다시 만들어도 재생에서 옛 값이 보였다 / 제작진 장에 링크·사용 조건 문구가 빠져 있었다 / 보스 뒤 2초 정적에 음악이 계속 났다.

### 다시 시작하는 법

1. Jay가 아래 10개를 Sketchfab에서 로그인해 받는다(각 페이지의 Download → "Original format"과 "glTF" 둘 다). 받은 zip을 `~/Downloads/nestfall/` 폴더에 넣는다(풀지 않아도 된다).
   Blight Bug(떼), Bile Siren(점액), Pteran - Humanoid Beetle(큰 것), Fireborne Blight Queen(여왕), AR-H470(소총), RL0N-25(산탄총), Game Ready PBR Grenade Launcher GL-06(유탄 발사기), FREE [Military Soldier] RIGGED(쓰러진 대원), PBR material biomasse(둥지 재질), Living Flesh Blob(둥지 소품). 링크는 `Colony/Assets/Game/Art/CREDITS.md`.
2. 도우미가 Task 8 → 9 → 10 → 11 → 12를 하고 Task 13(한 바퀴 확인·측정)을 다시 한 뒤 Task 14로 4단계를 마친다.

### 알아 둘 것

- **소리 묶음(AudioMixer)을 쓰지 않았다.** Unity는 소리 묶음을 코드로 만드는 공개된 방법이 없어, 효과음·음악의 크기를 코드 안의 값으로 나눴다. 나중에 울림(리버브)이나 음악 줄이기 같은 효과가 필요하면, 에디터의 Audio Mixer 창에서 믹서 하나(효과음·음악 두 묶음)를 한 번 만들면 도우미가 소리들을 그 묶음으로 보낼 수 있다.
- **천장이 생겨** 위로 높이 쏜 유탄은 천장(6m, 통로 4m)에서 터진다.
- **둥지 구역(7~9)은 어둡다.** 플레이해 보고 어두우면 `Colony/Assets/Game/Tuning/Atmosphere.asset`의 주변광 값만 올리면 된다.
- 소리 크기의 균형은 아직 아무도 들어 보지 않았다. Jay의 플레이 의견으로 `Audio/SoundBank.asset`의 크기를 맞춘다(도우미가 `AgentScripts/AudioBuilder.cs`의 표를 고치고 다시 만든다).

### 미룬 작은 문제

- 음악 크기 값을 바꿔도 곡이 바뀔 때까지 그대로(소리 설정 화면을 만들 때 고침)
- 음악이 1초 안에 두 번 바뀌면 나가던 곡이 바로 끊김
- 분위기(안개·밝기)가 구역에 들어서는 순간 한 번에 바뀜 — 1~2초에 걸쳐 바꿀 것
- 둥지 덩어리의 빛 맥동이 덩어리마다 따로 그려짐(덩어리 모델이 늘면 다시 볼 것)
- 소총 소리 파일 끝 0.6초가 조용함(소리가 탁하면 자를 것)
- 검사가 덜 다루는 것: 모든 소리 자리가 찼을 때 가장 오래된 것을 끊는지, 실제 장면 전환에서의 음악, 시간이 멈춘 동안의 음악 겹침, 증기 소리가 비상등 구역에서만 나는지
- 분위기 수치가 없는 구역에서도 증기 소리가 남(지금 게임에서는 늘 수치가 있음)
- 쏘는 키를 누른 채 무기를 바꾸면 빈 탄창 딸깍이 다시 나지 않음
- 확인 스크립트(checks/loop.cs)가 중간에 실패하면 소리·음악 감시가 남음, 그 스크립트의 첫 글이 앞 확인의 임시 저장 때문에 '깨어남'으로 나옴
- 입력 검사(ShipTests의 E로 닫기)가 3단계에 이어 한 번 더 입력 패키지 안쪽 예외로 실패했다가 다시 돌리면 통과
