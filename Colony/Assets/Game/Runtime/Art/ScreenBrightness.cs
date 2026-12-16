using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Colony.Game
{
    // 화면 밝기(설정의 "화면 밝기" 막대): 코드로 만든 전역 Volume 하나가 밝기 보정(postExposure)만 덮어쓴다.
    // 우선순위가 높아 장면의 분위기 Volume(판 장면의 +0.5)을 이기고, 분위기 자산은 건드리지 않는다.
    // 장면이 바뀌어도 남고(DontDestroyOnLoad), 다시 부르면 값만 바꾼다. 수송선과 판 모두에 적용된다.
    public static class ScreenBrightness
    {
        public const string ObjectName = "Screen Brightness";
        const float Priority = 10f;

        static Volume _volume;
        static VolumeProfile _profile;
        static ColorAdjustments _color;

        public static float Exposure => _color != null ? _color.postExposure.value : float.NaN;
        public static bool Overrides => _volume != null && _volume.isGlobal && _color != null && _color.postExposure.overrideState;

        public static int VolumeCount
        {
            get
            {
                int count = 0;
                foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                    if (volume.name == ObjectName) count++;
                return count;
            }
        }

        public static void Apply(float exposure)
        {
            if (_volume == null) Create();
            _color.postExposure.Override(exposure);
        }

        static void Create()
        {
            var holder = new GameObject(ObjectName);
            if (Application.isPlaying) Object.DontDestroyOnLoad(holder);
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _color = _profile.Add<ColorAdjustments>();
            _volume = holder.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = Priority;
            _volume.sharedProfile = _profile;
        }

        // 도메인 다시 읽기가 꺼져 있어 재생마다 비운다(앞 재생에서 만든 것은 재생이 끝날 때 사라졌다). 검사는 이걸로 치운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay()
        {
            if (_volume != null) Object.DestroyImmediate(_volume.gameObject);
            if (_profile != null) Object.DestroyImmediate(_profile);
            _volume = null;
            _profile = null;
            _color = null;
        }
    }
}
