#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Genera el ejecutable de Windows en la carpeta Builds/Windows (Git la ignora).</summary>
public static class BuildMenu
{
    private const string Folder = "Builds/Windows";

    [MenuItem("Tools/WizardArena/Generar build de Windows")]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(Folder, PlayerSettings.productName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        string result = $"Build {summary.result}: {summary.totalErrors} errores, {summary.totalWarnings} advertencias, " +
                        $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0} s -> {Path.GetFullPath(options.locationPathName)}";
        Debug.Log(result);
        File.WriteAllText(Path.Combine(Folder, "ultimo_build.txt"), result);
    }
}
#endif
