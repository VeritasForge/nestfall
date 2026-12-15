// 배포용 Mac 앱을 만든다: 이름 "Nestfall"(창 제목도), 번들 식별자 com.DefaultCompany.Nestfall, Universal(Apple 칩 + Intel), 개발용 표시 없음,
// 장면 [Ship, Run], 출력 Builds/Nestfall/Nestfall.app(git에서 빠진 폴더). 앱 옆에 열기 안내 파일을 복사한다
// (원본은 저장소의 docs/release/). 받은 사람은 처음 한 번 "그래도 열기"를 눌러야 한다(Apple 공증 없음 — 설계 6절).
// 실행: unity command script run --file AgentScripts/ReleaseBuild.cs --entry ReleaseBuild.Build --timeout 1200 --project-path <프로젝트>
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuild
{
    const string ProductName = "Nestfall";
    const string BundleId = "com.DefaultCompany.Nestfall";   // 템플릿이 남긴 com.Unity-Technologies.URP-Blank 대신
    const string OutputFolder = "Builds/Nestfall";
    const string AppPath = OutputFolder + "/Nestfall.app";
    const string GuidePath = "../docs/release/열기 전에 읽어 주세요.txt";

    public static string Build()
    {
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, BundleId);
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Game/Scenes/Ship.unity", "Assets/Game/Scenes/Run.unity" },
            locationPathName = AppPath,
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        });
        RemovePreloadedInputActions();
        var summary = report.summary;
        if (summary.result != BuildResult.Succeeded)
            return $"빌드 실패: {summary.result}, 오류 {summary.totalErrors}";
        File.Copy(GuidePath, Path.Combine(OutputFolder, Path.GetFileName(GuidePath)), true);
        return $"빌드 성공: {AppPath}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0}초";
    }

    // 빌드가 템플릿의 입력 설정 파일(InputSystem_Actions)을 미리 읽을 자산 목록에 넣는다. 게임은 이 파일을 쓰지 않으므로
    // (입력은 코드로 만든다) 빌드 뒤에 빼서 프로젝트 설정이 빌드마다 바뀌지 않게 한다.
    static void RemovePreloadedInputActions()
    {
        var list = new System.Collections.Generic.List<Object>(PlayerSettings.GetPreloadedAssets());
        list.RemoveAll(o => o == null || AssetDatabase.GetAssetPath(o) == "Assets/InputSystem_Actions.inputactions");
        PlayerSettings.SetPreloadedAssets(list.ToArray());
        AssetDatabase.SaveAssets();
    }
}
