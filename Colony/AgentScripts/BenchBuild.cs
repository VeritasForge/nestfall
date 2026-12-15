// 성능 측정용 Mac 실행 파일을 만든다. COLONY_BENCH를 정의해 Assets/Game/Bench의 측정 코드를 넣는다.
// 실행: unity command script run --file AgentScripts/BenchBuild.cs --entry BenchBuild.Build --timeout 900 --project-path <프로젝트>
// 결과: Builds/Bench/Colony.app (git에서 제외되는 폴더). 측정은 AgentScripts/bench.sh가 한다.
// 측정 앱은 배포 앱(Nestfall)과 다른 이름·번들 식별자(NestfallBench)로 만든다: 같으면 측정이 넘긴 창 크기(1920×1080 창)가
// 배포 앱의 설정 파일에 남고, 저장 폴더도 Jay의 진행과 같아진다. 빌드 뒤 프로젝트 설정은 되돌린다.
using UnityEditor;
using UnityEditor.Build;

public static class BenchBuild
{
    const string BenchName = "NestfallBench";
    const string BenchId = "com.DefaultCompany.NestfallBench";

    public static string Build()
    {
        string name = PlayerSettings.productName;
        string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
        var preloaded = PlayerSettings.GetPreloadedAssets();
        PlayerSettings.productName = BenchName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BenchId);
        try
        {
            return BuildBench();
        }
        finally
        {
            PlayerSettings.productName = name;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id);
            PlayerSettings.SetPreloadedAssets(preloaded);   // 빌드가 넣는 입력 설정 파일을 빼 둔다(전과 같게)
            AssetDatabase.SaveAssets();
        }
    }

    static string BuildBench()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Game/Scenes/Run.unity" },
            locationPathName = "Builds/Bench/Colony.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
            extraScriptingDefines = new[] { "COLONY_BENCH" },
        });
        var s = report.summary;
        return $"{s.result} {s.totalTime.TotalSeconds:F0}s errors={s.totalErrors} warnings={s.totalWarnings} size={s.totalSize / 1048576}MB {s.outputPath}";
    }
}
