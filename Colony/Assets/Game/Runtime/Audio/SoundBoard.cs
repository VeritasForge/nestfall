using System;
using UnityEngine;

namespace Colony.Game
{
    // 효과음을 내는 곳(장면마다 하나: 수송선, 판). AudioSource 24개를 돌려 쓰고, 모두 울리는 중이면 가장 먼저 시작한 소리를 끊는다.
    // 같은 소리는 한 프레임에 maxPerFrame번까지만 난다(떼 20마리가 한꺼번에 죽거나 산탄 알갱이가 많아도 귀가 터지지 않게).
    // Play는 그 자리의 3D 소리(2m까지 그대로, 30m까지 줄어듦), Play2D는 플레이어 자신의 소리(사격, 피격, 발소리, 화면).
    // 효과음·음악 두 묶음은 AudioMixer 대신 크기 값으로 나눈다: 효과음은 SfxVolume, 음악은 MusicPlayer.
    // (AudioMixer는 만들 공개 방법이 없어 에디터의 Audio Mixer 창에서 한 번 만들어야 한다 — 만들면 이 AudioSource들을 그 묶음으로 보낼 수 있다.)
    public sealed class SoundBoard : MonoBehaviour
    {
        public const int Voices = 24;
        const float NearDistance = 2f;
        const float FarDistance = 30f;
        static readonly int CueCount = Enum.GetValues(typeof(SoundCue)).Length;

        [SerializeField] SoundBank bank;

        static SoundBoard _active;
        public static float SfxVolume { get; set; } = 1f;
        public static event Action<SoundCue> Played;   // 실제로 낸 소리(검사·확인용)

        AudioSource[] _voices;
        float[] _startedAt;
        int[] _thisFrame;
        int _frame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _active = null;
            Played = null;
            SfxVolume = 1f;
        }

        public static void Play(SoundCue cue, Vector3 at)
        {
            if (_active != null) _active.Emit(cue, at, true);
        }

        public static void Play2D(SoundCue cue)
        {
            if (_active != null) _active.Emit(cue, Vector3.zero, false);
        }

        void OnEnable() => _active = this;

        void OnDisable()
        {
            if (_active == this) _active = null;
        }

        void Emit(SoundCue cue, Vector3 at, bool spatial)
        {
            var entry = bank != null ? bank.Get(cue) : null;
            if (entry == null || entry.clips.Length == 0) return;
            if (_voices == null) Build();
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                Array.Clear(_thisFrame, 0, _thisFrame.Length);
            }
            if (_thisFrame[(int)cue] >= Mathf.Max(1, entry.maxPerFrame)) return;
            _thisFrame[(int)cue]++;

            int voice = 0;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying)
                {
                    voice = i;
                    break;
                }
                if (_startedAt[i] < _startedAt[voice]) voice = i;
            }
            var source = _voices[voice];
            source.Stop();
            source.transform.position = at;
            source.spatialBlend = spatial ? 1f : 0f;
            source.maxDistance = Mathf.Max(NearDistance + 1f, entry.maxDistance);
            source.clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
            source.volume = entry.volume * SfxVolume;
            source.pitch = entry.pitch * (1f + UnityEngine.Random.Range(-entry.pitchJitter, entry.pitchJitter));
            source.Play();
            _startedAt[voice] = Time.unscaledTime;
            Played?.Invoke(cue);
        }

        void Build()
        {
            _voices = new AudioSource[Voices];
            _startedAt = new float[Voices];
            _thisFrame = new int[CueCount];
            for (int i = 0; i < Voices; i++)
            {
                var source = new GameObject("Voice " + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = NearDistance;
                source.maxDistance = FarDistance;
                source.dopplerLevel = 0f;
                _voices[i] = source;
            }
        }
    }
}
