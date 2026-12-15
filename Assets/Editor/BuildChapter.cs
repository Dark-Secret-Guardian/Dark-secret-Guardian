using UnityEditor;
using UnityEditor.Build.Reporting;
using System;
using System.Linq;
using UnityEngine;

// 在 macOS 上从命令行调用 -executeMethod BuildChapter.Mac，输出路径由 AESHERIA_APP 指定。
public static class BuildChapter
{
    public static void Mac()
    {
        var path = Environment.GetEnvironmentVariable("AESHERIA_APP");
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".app")) throw new ArgumentException("AESHERIA_APP");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length != 4 || !scenes[0].EndsWith("/Tavern.unity")) throw new Exception("请检查场景列表");
        var report = BuildPipeline.BuildPlayer(scenes, path, BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        Debug.Log("CHAPTER BUILD OK: " + report.summary.totalSize);
    }
}
