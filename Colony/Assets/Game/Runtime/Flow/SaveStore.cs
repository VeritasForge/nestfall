using System;
using System.IO;
using Colony.Core;
using UnityEngine;

namespace Colony.Game
{
    // 진행을 이 컴퓨터의 파일 하나(JSON)에 읽고 쓴다.
    // 쓸 때는 임시 파일에 다 쓴 뒤 바꿔 넣어, 저장 도중에 꺼져도 옛 파일이 남는다.
    // 파일이 없으면 처음 상태. 내용이 깨졌으면 처음 상태로 시작하고 깨진 파일은 이름을 바꿔 남긴다.
    // 파일을 열 수 없으면(잠김, 권한) 또는 깨진 파일의 이름을 바꿀 수 없으면, 처음 상태로 시작하되 그 파일은 그대로 두고
    // 이번에는 저장하지 않는다(덮어써서 진행을 잃지 않게).
    public sealed class SaveStore
    {
        public const string FileName = "progress.json";
        const string TempSuffix = ".tmp";

        static SaveStore _default;
        bool _locked;   // 읽지 못한 파일이 그 자리에 있어 덮어쓰지 않는다

        public SaveStore(string path)
        {
            Path = path;
        }

        // 게임이 쓰는 저장 위치. 확인 스크립트는 임시 위치로 바꿔 쓴다.
        public static SaveStore Default
        {
            get => _default ??= new SaveStore(System.IO.Path.Combine(Application.persistentDataPath, FileName));
            set => _default = value;
        }

        public string Path { get; }

        // 이 프로젝트는 재생할 때 정적 값을 초기화하지 않는다(도메인 다시 불러오기 꺼짐).
        // 확인 스크립트가 바꿔 둔 저장 위치가 다음 재생(Jay의 플레이)으로 넘어가지 않게, 재생을 시작할 때마다 되돌린다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetOnPlay()
        {
            _default = null;
        }

        public Progress Load()
        {
            _locked = false;
            if (!File.Exists(Path)) return new Progress();
            string text;
            try
            {
                text = File.ReadAllText(Path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _locked = true;
                Debug.LogWarning("저장 파일을 열 수 없어 처음 상태로 시작한다. 파일은 그대로 두고 덮어쓰지 않는다: " + e.Message);
                return new Progress();
            }
            ProgressData data = null;
            try
            {
                data = JsonUtility.FromJson<ProgressData>(text);
            }
            catch (Exception)
            {
                data = null;
            }
            if (data != null) return Progress.FromData(data);
            if (!KeepBrokenFile()) _locked = true;
            return new Progress();
        }

        public void Save(Progress progress)
        {
            if (_locked)
            {
                Debug.LogWarning("읽지 못한 저장 파일이 있어 이번에는 저장하지 않는다: " + Path);
                return;
            }
            string folder = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            string temp = Path + TempSuffix;
            File.WriteAllText(temp, JsonUtility.ToJson(progress.ToData(), true));
            if (File.Exists(Path)) File.Replace(temp, Path, null);
            else File.Move(temp, Path);
        }

        // 지금 파일을 같은 폴더에 progress.backup-<날짜와 시각>.json으로 복사해 두고 그 경로를 돌려준다(처음부터 다시 전에).
        // 같은 초에 또 만들면 -2, -3 …을 붙인다. 파일이 없으면 null.
        public string Backup(DateTime at)
        {
            if (!File.Exists(Path)) return null;
            string folder = System.IO.Path.GetDirectoryName(Path) ?? "";
            string name = System.IO.Path.GetFileNameWithoutExtension(Path);
            string extension = System.IO.Path.GetExtension(Path);
            string stamp = at.ToString("yyyyMMdd-HHmmss");
            string target = System.IO.Path.Combine(folder, $"{name}.backup-{stamp}{extension}");
            for (int i = 2; File.Exists(target); i++)
                target = System.IO.Path.Combine(folder, $"{name}.backup-{stamp}-{i}{extension}");
            File.Copy(Path, target);
            return target;
        }

        // 깨진 파일의 이름을 바꿔 남긴다. 바꿀 수 없으면 false.
        bool KeepBrokenFile()
        {
            string folder = System.IO.Path.GetDirectoryName(Path) ?? "";
            string name = System.IO.Path.GetFileNameWithoutExtension(Path);
            string extension = System.IO.Path.GetExtension(Path);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string target = System.IO.Path.Combine(folder, $"{name}.broken-{stamp}{extension}");
            for (int i = 2; File.Exists(target); i++)
                target = System.IO.Path.Combine(folder, $"{name}.broken-{stamp}-{i}{extension}");
            try
            {
                File.Move(Path, target);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("깨진 저장 파일의 이름을 바꿀 수 없어 그대로 두고 덮어쓰지 않는다: " + e.Message);
                return false;
            }
            Debug.LogWarning("저장 파일이 깨져 처음 상태로 시작한다. 깨진 파일: " + target);
            return true;
        }
    }
}
