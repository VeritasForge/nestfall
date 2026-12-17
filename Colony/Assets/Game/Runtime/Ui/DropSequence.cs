using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Colony.Game.UiParts;

namespace Colony.Game
{
    // 강하 장면(6단계): 판을 시작할 때마다(RunDirector.Begin이 부른다) 강하정의 둥근 창 너머로 행성이 다가오다 쿵 하고 내리고, 검은 화면이 걷히며 구역 1이 시작된다.
    // 그동안 시간을 멈추고(timeScale 0) 조작을 끈다. 움직임은 실제 시간으로 잰다. 클릭·Space·Esc → 걷히는 단계로 바로(0.3초).
    // 끝나면 장면 전의 시간·조작 상태로 돌아간 뒤 onDone을 부른다(판은 여기서 선발 보급 카드를 띄운다).
    // 꺼져 있으면(Disabled) 장면 없이 onDone을 바로 부른다.
    // 확인 스크립트(playcheck.sh)는 Disabled를 켜 장면 없이 돌린다.
    public sealed class DropSequence : MonoBehaviour
    {
        const float ApproachSeconds = 3.2f;     // 행성이 다가오는 동안
        const float ImpactSeconds = 0.15f;      // 쿵: 흰 번쩍임
        const float BlackSeconds = 0.4f;        // 검게
        const float RevealSeconds = 0.5f;       // 걷힘
        const float SkipRevealSeconds = 0.3f;
        const float RumbleVolume = 0.6f;
        static readonly Vector2 WindowSize = new Vector2(1180f, 680f);
        static readonly Color HullColor = new Color(0.05f, 0.055f, 0.06f, 1f);
        static readonly Color FrameColor = new Color(0.16f, 0.17f, 0.18f, 1f);

        [SerializeField] Player player;
        [SerializeField] Texture starfield;
        [SerializeField] Texture planet;
        [SerializeField] AudioClip rumble;

        enum Phase { Approach, Impact, Black, Reveal }

        GameObject _canvas;
        RectTransform _window;
        RawImage _stars;
        RawImage _planet;
        Image _flash;
        Image _black;
        CanvasGroup _group;
        AudioSource _audio;
        InputAction _skip;
        Phase _phase;
        float _phaseAt;
        float _revealSeconds;
        float _savedTimeScale;
        bool _savedControl;
        System.Action _onDone;

        public static bool Disabled { get; set; }
        public bool Playing { get; private set; }

        // 도메인 다시 읽기가 꺼져 있어 재생마다 되돌린다(확인 스크립트가 켠 Disabled가 Jay의 다음 플레이로 넘어가지 않게).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay() => Disabled = false;

        void Awake()
        {
            _skip = new InputAction("Drop Skip", InputActionType.Button);
            _skip.AddBinding("<Mouse>/leftButton");
            _skip.AddBinding("<Keyboard>/space");
            _skip.AddBinding("<Keyboard>/escape");
            _skip.performed += _ => Skip();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.loop = true;
            _audio.spatialBlend = 0f;
            _audio.ignoreListenerPause = true;
        }

        void OnDestroy()
        {
            _skip?.Dispose();
            if (Playing) Time.timeScale = _savedTimeScale;   // 장면이 바뀌어도 시간이 멈춘 채 남지 않게
        }

        public void Play(System.Action onDone = null)
        {
            if (Playing) return;
            if (Disabled)
            {
                onDone?.Invoke();
                return;
            }
            _onDone = onDone;
            Build();
            _savedTimeScale = Time.timeScale;
            _savedControl = player == null || player.ControlEnabled;
            Time.timeScale = 0f;
            if (player != null) player.SetControlEnabled(false);
            Playing = true;
            SetPhase(Phase.Approach);
            _revealSeconds = RevealSeconds;
            _canvas.SetActive(true);
            _skip.Enable();
            if (rumble != null)
            {
                _audio.clip = rumble;
                _audio.volume = RumbleVolume * SoundBoard.SfxVolume;
                _audio.pitch = 0.8f;
                _audio.Play();
            }
            Apply(0f);
        }

        // 걷히는 단계로 바로 넘어간다.
        public void Skip()
        {
            if (!Playing || _phase == Phase.Reveal) return;
            _revealSeconds = SkipRevealSeconds;
            SetPhase(Phase.Reveal);
        }

        // 바로 끝낸다(확인 스크립트).
        public void Stop()
        {
            if (Playing) End();
        }

        void Update()
        {
            if (!Playing) return;
            float t = Time.realtimeSinceStartup - _phaseAt;
            switch (_phase)
            {
                case Phase.Approach:
                    Apply(Mathf.Clamp01(t / ApproachSeconds));
                    if (t >= ApproachSeconds) Impact();
                    break;
                case Phase.Impact:
                    _flash.color = new Color(1f, 1f, 1f, 1f - t / ImpactSeconds);
                    Shake(28f * (1f - t / ImpactSeconds));
                    if (t >= ImpactSeconds) SetPhase(Phase.Black);
                    break;
                case Phase.Black:
                    _flash.color = Color.clear;
                    _black.color = Color.black;
                    _window.gameObject.SetActive(false);
                    if (t >= BlackSeconds) SetPhase(Phase.Reveal);
                    break;
                case Phase.Reveal:
                    _flash.color = Color.clear;
                    _window.gameObject.SetActive(false);
                    _black.color = Color.black;
                    _group.alpha = 1f - Mathf.Clamp01(t / _revealSeconds);
                    _audio.volume = Mathf.Lerp(_audio.volume, 0f, 0.2f);
                    if (t >= _revealSeconds) End();
                    break;
            }
        }

        // 다가오는 동안: 행성 원반이 아래에서 올라오며 커지고, 화면이 점점 흔들리고, 소리가 높아진다.
        void Apply(float k)
        {
            float ease = k * k;
            float size = Mathf.Lerp(220f, 2600f, ease);
            _planet.rectTransform.sizeDelta = new Vector2(size, size);
            _planet.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(120f, 0f, k), Mathf.Lerp(-40f, -size * 0.42f, ease));
            var uv = _stars.uvRect;
            uv.y = 0.3f + k * 0.08f;                              // 별이 위로 흘러 내려가는 느낌
            _stars.uvRect = uv;
            Shake(Mathf.Lerp(1f, 14f, ease));
            if (_audio.isPlaying)
            {
                _audio.pitch = Mathf.Lerp(0.8f, 1.35f, k);
                _audio.volume = RumbleVolume * SoundBoard.SfxVolume * Mathf.Lerp(0.6f, 1f, k);
            }
        }

        void Impact()
        {
            SetPhase(Phase.Impact);
            _flash.color = Color.white;
            SoundBoard.Play2D(SoundCue.Explosion);
            if (_audio.isPlaying) _audio.Stop();
        }

        void Shake(float amount)
        {
            if (_window == null) return;
            _window.anchoredPosition = Random.insideUnitCircle * amount;
        }

        void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseAt = Time.realtimeSinceStartup;
        }

        void End()
        {
            Playing = false;
            _skip.Disable();
            _audio.Stop();
            _canvas.SetActive(false);
            Time.timeScale = _savedTimeScale;
            if (player != null)
            {
                player.SetControlEnabled(_savedControl);
                player.HoldFireUntilReleased();             // 넘기는 클릭을 누른 채면 착지하자마자 쏘지 않게
            }
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        void Build()
        {
            if (_canvas != null)
            {
                _group.alpha = 1f;
                _black.color = HullColor;
                _flash.color = Color.clear;
                _window.gameObject.SetActive(true);
                return;
            }
            _canvas = ScreenCanvas("DropCanvas", transform, 70, clickable: false);
            _group = _canvas.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            Transform root = _canvas.transform;
            var center = new Vector2(0.5f, 0.5f);
            _black = Fill("Hull", root, HullColor);              // 강하정 안쪽 벽(나중에 검은 화면으로 쓴다)
            var frame = Box("WindowFrame", root, center, center, Vector2.zero, WindowSize + new Vector2(40f, 40f), FrameColor);
            _window = (RectTransform)frame.transform;
            var view = Rect("View", frame.transform, center, center, Vector2.zero, WindowSize);
            view.gameObject.AddComponent<RectMask2D>();
            _stars = Rect("Stars", view, center, center, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
            _stars.rectTransform.anchorMin = Vector2.zero;
            _stars.rectTransform.anchorMax = Vector2.one;
            _stars.texture = starfield;
            _stars.uvRect = new Rect(0.2f, 0.3f, 0.4f, 0.4f);
            _stars.raycastTarget = false;
            if (starfield == null) _stars.color = Color.black;
            _planet = Rect("Planet", view, center, center, Vector2.zero, new Vector2(220f, 220f)).gameObject.AddComponent<RawImage>();
            _planet.texture = planet;
            _planet.raycastTarget = false;
            if (planet == null) _planet.color = Color.clear;
            _flash = Fill("Flash", root, Color.clear);
            _canvas.SetActive(false);
        }
    }
}
