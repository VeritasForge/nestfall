using System;
using System.IO;
using UnityEngine;

namespace Colony.Game
{
    // 판 기록 파일: 저장 파일과 같은 폴더의 runs.log에 판마다 한 줄을 덧붙인다(Jay의 Mac 안에만, 밖으로 보내지 않는다).
    // 저장 위치를 임시 파일로 바꾼 확인 스크립트·검사는 그 옆에 쓰므로 Jay의 기록에 섞이지 않는다.
    // 쓰지 못해도 게임은 멈추지 않는다(경고만 남긴다).
    public static class RunLog
    {
        public const string FileName = "runs.log";

        public static void Append(SaveStore store, string line)
        {
            if (store == null) return;
            try
            {
                string folder = Path.GetDirectoryName(store.Path) ?? "";
                if (folder.Length > 0) Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, FileName), line + "\n");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("판 기록을 쓰지 못했다: " + e.Message);
            }
        }
    }
}
