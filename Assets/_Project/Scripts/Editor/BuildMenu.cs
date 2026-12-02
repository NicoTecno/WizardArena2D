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

    private const string IconPath = "Assets/_Project/Sprites/Art/GameIcon.png";

    /// <summary>Pone el ícono del juego (Player Settings > Icon) para todas las plataformas.</summary>
    [MenuItem("Tools/WizardArena/Aplicar ícono del juego")]
    public static void ApplyIcon()
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
        importer.textureType = TextureImporterType.Default;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("Ícono del juego aplicado: " + IconPath);
    }

    [MenuItem("Tools/WizardArena/Generar build de Windows")]
    public static void BuildWindows()
    {
        ApplyIcon();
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
