using UnityEngine;

namespace Colony.Game
{
    // 설정 화면의 값: 효과음·음악 크기(0~1, 기본 1 = 지금 소리 그대로), 화면 모드(기본 전체 화면), 마우스 감도의 저장 키.
    // PlayerPrefs에 둔다(진행 파일과 따로 — 처음부터 다시 해도 남는다). 크기를 바꾸면 소리 장치에 바로 넣는다.
    // 검사는 다른 접두사로 만들어 Jay의 설정을 건드리지 않는다.
    public sealed class GameSettings
    {
        public const string DefaultPrefix = "Colony.";
        const int WindowWidth = 1600;
        const int WindowHeight = 900;

        static GameSettings _default;
        readonly string _prefix;

        public GameSettings(string prefix)
        {
            _prefix = prefix;
        }

        public static GameSettings Default
        {
            get => _default ??= new GameSettings(DefaultPrefix);
            set => _default = value;
        }

        // 도메인 다시 읽기가 꺼져 있어 재생마다 되돌린다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay()
        {
            _default = null;
        }

        string SfxKey => _prefix + "SfxVolume";
        string MusicKey => _prefix + "MusicVolume";
        string FullscreenKey => _prefix + "Fullscreen";
        public string SensitivityKey => _prefix + "MouseSensitivity";   // 기본은 Player가 읽는 "Colony.MouseSensitivity"

        public float SfxPercent
        {
            get => PlayerPrefs.GetFloat(SfxKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                SoundBoard.SfxVolume = SfxPercent;
            }
        }

        public float MusicPercent
        {
            get => PlayerPrefs.GetFloat(MusicKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                MusicPlayer.Volume = MusicPlayer.FullVolume * MusicPercent;
            }
        }

        public bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public void SaveSensitivity(float value)
        {
            PlayerPrefs.SetFloat(SensitivityKey, value);
            PlayerPrefs.Save();
        }

        // 저장된 크기를 소리 장치에 넣는다(게임을 켤 때).
        public void Apply()
        {
            SoundBoard.SfxVolume = SfxPercent;
            MusicPlayer.Volume = MusicPlayer.FullVolume * MusicPercent;
        }

        // 고른 화면 모드로 바꾼다. 에디터에서는 바꾸지 않고, 한 번도 고른 적이 없으면 Unity가 기억한 모드를 그대로 둔다.
        public void ApplyScreen()
        {
            if (Application.isEditor || !PlayerPrefs.HasKey(FullscreenKey)) return;
            if (Fullscreen)
            {
                var display = Screen.currentResolution;
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(WindowWidth, WindowHeight, FullScreenMode.Windowed);
            }
        }

        public void DeleteAll()
        {
            PlayerPrefs.DeleteKey(SfxKey);
            PlayerPrefs.DeleteKey(MusicKey);
            PlayerPrefs.DeleteKey(FullscreenKey);
            PlayerPrefs.DeleteKey(SensitivityKey);
        }
    }
}
