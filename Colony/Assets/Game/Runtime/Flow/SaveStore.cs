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
    // 에디터의 ▶와 만든 앱이 같은 파일을 쓴다. 둘이 함께 켜져 있어도 서로의 저장을 지우지 않게, 판의 끝과 해금은
    // 이쪽에서 바뀐 것만 파일에 더한다(SaveChanges). 전체를 덮어쓰는 Save는 처음부터 다시에만 쓴다.
    public sealed class SaveStore
    {
        public const string FileName = "progress.json";
        const string TempSuffix = ".tmp";

        static SaveStore _default;
        bool _locked;   // 읽지 못한 파일이 그 자리에 있어 덮어쓰지 않는다
        ProgressData _synced;   // 이쪽이 마지막으로 읽거나 쓴 진행. 그 뒤로 이쪽에서 바뀐 것을 가려내는 기준(없으면 처음 상태)

        public SaveStore(string path)
        {
            Path = path;
        }

        // 게임이 쓰는 저장 위치. 확인 스크립트는 임시 위치로 바꿔 쓴다.
        // 처음 쓸 때, 앱 이름을 Nestfall로 바꾸기 전의 진행(…/DefaultCompany/Colony/progress.json)이 있고 새 위치에 없으면 복사해 온다.
        public static SaveStore Default
        {
            get => _default ??= CreateDefault();
            set => _default = value;
        }

        // 진행 파일을 두는 폴더. Mac에서는 에디터의 ▶와 만든 앱이 같은 진행을 쓰도록 ~/Library/Application Support/<회사>/<제품>
        // (DefaultCompany/Nestfall)으로 정한다 — Unity 6의 Mac 앱은 기본 저장 폴더(persistentDataPath)가 번들 식별자 이름이라 에디터와 다르다.
        public static string DefaultFolder()
        {
            bool mac = Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor;
            string home = Environment.GetEnvironmentVariable("HOME");
            if (mac && !string.IsNullOrEmpty(home))
                return System.IO.Path.Combine(home, "Library", "Application Support", Application.companyName, Application.productName);
            return Application.persistentDataPath;
        }

        static SaveStore CreateDefault()
        {
            string folder = DefaultFolder();
            string path = System.IO.Path.Combine(folder, FileName);
            string legacy = LegacyPath(folder);
            if (legacy != path)
            {
                try
                {
                    if (CopyIfMissing(legacy, path)) Debug.Log("옛 이름(Colony)의 진행을 옮겨 왔다: " + legacy + " → " + path);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning("옛 이름(Colony)의 진행을 옮기지 못했다: " + e.Message);
                }
            }
            return new SaveStore(path);
        }

        public string Path { get; }

        // 앱 이름이 Colony였을 때의 저장 파일: 지금 저장 폴더(…/DefaultCompany/Nestfall)의 옆 폴더 Colony 안.
        public static string LegacyPath(string persistentDataPath)
        {
            string parent = System.IO.Path.GetDirectoryName(persistentDataPath.TrimEnd('/', '\\')) ?? "";
            return System.IO.Path.Combine(parent, "Colony", FileName);
        }

        // to가 없고 from이 있을 때만 복사한다(폴더도 만든다). 복사했으면 true. from은 지우지 않는다(되돌릴 수 있게).
        public static bool CopyIfMissing(string from, string to)
        {
            if (File.Exists(to) || !File.Exists(from)) return false;
            string folder = System.IO.Path.GetDirectoryName(to);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.Copy(from, to);
            return true;
        }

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
            _synced = null;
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
            if (data != null)
            {
                var progress = Progress.FromData(data);
                _synced = progress.ToData();
                return progress;
            }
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
            _synced = progress.ToData();
            Write(_synced);
        }

        void Write(ProgressData data)
        {
            string folder = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            string temp = Path + TempSuffix;
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(Path)) File.Replace(temp, Path, null);
            else File.Move(temp, Path);
        }

        // 이쪽에서 바뀐 것만 파일에 더해 저장한다(판의 끝, 해금). 파일 전체를 덮어쓰는 Save와 달리,
        // 그 사이 다른 쪽(에디터의 ▶ ↔ 만든 앱)이 저장한 것을 지우지 않는다.
        // 파일이 없거나 읽을 수 없으면 가진 진행을 그대로 쓴다.
        public void SaveChanges(Progress progress)
        {
            if (_locked)
            {
                Debug.LogWarning("읽지 못한 저장 파일이 있어 이번에는 저장하지 않는다: " + Path);
                return;
            }
            ProgressData now = progress.ToData();
            ProgressData onDisk = ReadOrNull();
            Write(onDisk == null ? now : Progress.Merge(onDisk, _synced ?? new ProgressData(), now));
            _synced = now;
        }

        ProgressData ReadOrNull()
        {
            try
            {
                return File.Exists(Path) ? JsonUtility.FromJson<ProgressData>(File.ReadAllText(Path)) : null;
            }
            catch (Exception)
            {
                return null;
            }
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
