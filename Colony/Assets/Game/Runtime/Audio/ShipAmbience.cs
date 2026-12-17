using UnityEngine;

namespace Colony.Game
{
    // 수송선의 엔진 소리: 낮은 웅웅 소리가 늘 돈다(6단계: 우주선 같은 느낌). 효과음으로 치고, 크기는 설정의 효과음 크기를 따른다.
    // 소리: gmason "underwater or space engine rumble"(CC0)에서 잘라 이음매 없이 도는 EngineHum(SpaceArt.MakeEngineHum).
    [RequireComponent(typeof(AudioSource))]
    public sealed class ShipAmbience : MonoBehaviour
    {
        [SerializeField] AudioClip hum;
        [SerializeField] float baseVolume = 0.35f;

        AudioSource _source;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = hum;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = baseVolume * SoundBoard.SfxVolume;
        }

        void Start()
        {
            if (_source.clip != null) _source.Play();
        }

        void Update()
        {
            _source.volume = baseVolume * SoundBoard.SfxVolume;
        }
    }
}
