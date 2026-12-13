// 성능 측정용 Mac 실행 파일을 만든다. COLONY_BENCH를 정의해 Assets/Game/Bench의 측정 코드를 넣는다.
// 실행: unity command script run --file AgentScripts/BenchBuild.cs --entry BenchBuild.Build --timeout 900 --project-path <프로젝트>
// 결과: Builds/Bench/Colony.app (git에서 제외되는 폴더). 측정은 AgentScripts/bench.sh가 한다.
using UnityEditor;

public static class BenchBuild
{
    public static string Build()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Game/Scenes/Arena.unity" },
            locationPathName = "Builds/Bench/Colony.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
            extraScriptingDefines = new[] { "COLONY_BENCH" },
        });
        var s = report.summary;
        return $"{s.result} {s.totalTime.TotalSeconds:F0}s errors={s.totalErrors} warnings={s.totalWarnings} size={s.totalSize / 1048576}MB {s.outputPath}";
    }
}
