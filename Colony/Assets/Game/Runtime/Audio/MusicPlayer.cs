using UnityEngine;

namespace Colony.Game
{
    public enum MusicTrack { None, Ship, Combat, Ending }

    // 배경 음악(수송선 "Ossuary 6 - Air", 전투 "Industrial Cinematic", 엔딩 "Lasting Hope", 모두 Kevin MacLeod CC BY 4.0).
    // 수송선·판 장면에 하나씩 있지만, 처음 생긴 것이 장면이 바뀌어도 살아남아 계속 틀고(DontDestroyOnLoad) 뒤에 생긴 것은 물러난다.
    // 그래서 장면이 바뀔 때도 곡이 끊기지 않고 1초 동안 겹치며 넘어간다. 같은 곡을 다시 부르면 그대로 둔다.
    // 겹치는 동안 두 곡의 크기 합은 Volume(음악 묶음의 크기)을 넘지 않는다. 멈춘 시간(보급품 화면)에도 넘어가도록 실제 시간으로 잰다.
    // Volume을 바꾸면(설정 화면) 틀고 있는 곡에도 다음 프레임에 바로 반영된다.
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const float FadeSeconds = 1f;

        [SerializeField] AudioClip ship;
        [SerializeField] AudioClip combat;
        [SerializeField] AudioClip ending;

        static MusicPlayer _instance;

        AudioSource _playing;
        AudioSource _fading;
        float _fadingFrom;
        float _progress = 1f;
        MusicTrack _current;

        public static MusicTrack Current => _instance != null ? _instance._current : MusicTrack.None;
        public const float FullVolume = 0.5f;                  // 음악 크기 100%일 때의 크기
        public static float Volume { get; set; } = 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            _instance = null;
            Volume = 0.5f;
        }

        public static void Play(MusicTrack track)
        {
            if (_instance != null) _instance.Switch(track);
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (transform.parent == null) DontDestroyOnLoad(gameObject);
            _playing = NewSource("A");
            _fading = NewSource("B");
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        AudioSource NewSource(string name)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        AudioClip Clip(MusicTrack track)
        {
            switch (track)
            {
                case MusicTrack.Ship: return ship;
                case MusicTrack.Combat: return combat;
                case MusicTrack.Ending: return ending;
                default: return null;
            }
        }

        void Switch(MusicTrack track)
        {
            if (track == _current) return;
            _current = track;
            _fading.Stop();                       // 겹치던 곡이 아직 있었다면 끊는다
            (_playing, _fading) = (_fading, _playing);
            _fadingFrom = _fading.volume;
            _playing.clip = Clip(track);
            _playing.volume = 0f;
            if (_playing.clip != null) _playing.Play();
            _progress = 0f;
        }

        void Update()
        {
            if (_playing == null) return;            // 물러나는 두 번째 MusicPlayer(Awake에서 지움)
            if (_progress >= 1f)
            {
                _playing.volume = Volume;
                return;
            }
            _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / FadeSeconds);
            _playing.volume = Volume * _progress;
            _fading.volume = Mathf.Min(_fadingFrom, Volume) * (1f - _progress);
            if (_progress >= 1f) _fading.Stop();
        }
    }
}
