using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Compila la versión jugable para Windows, comprimida para que pese poco.
//   Menú: Bushido/Compilar versión jugable (Windows)
//   Lotes: Unity -batchmode -quit -projectPath <proyecto> -executeMethod BushidoBuild.Windows
// Sale en ../Builds/Bushido-Windows/ (fuera del proyecto, para no meterla en el repositorio).
public static class BushidoBuild
{
    [MenuItem("Bushido/Compilar versión jugable (Windows)")]
    public static void Windows()
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Bushido-Windows"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = Path.Combine(folder, "Bushido.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.CompressWithLz4HC,
        };
        Finish(BuildPipeline.BuildPlayer(options), folder);
    }

    // APK de prueba para teléfono: horizontal, ARM64 (los móviles nuevos ya no ejecutan apps de 32 bits) e IL2CPP, que ARM64 exige.
    //   Lotes: Unity -batchmode -quit -projectPath <proyecto> -executeMethod BushidoBuild.Android
    [MenuItem("Bushido/Compilar APK de prueba (Android)")]
    public static void Android()
    {
        var android = UnityEditor.Build.NamedBuildTarget.Android;
        // The project still carried the URP template's package name; a phone needs a stable, own identifier.
        if (PlayerSettings.GetApplicationIdentifier(android).Contains("template")) PlayerSettings.SetApplicationIdentifier(android, "com.bushido.juego");
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        EditorUserBuildSettings.buildAppBundle = false;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds"));
        Directory.CreateDirectory(folder);
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = Path.Combine(folder, "Bushido-prueba.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.CompressWithLz4HC,
        };
        Finish(BuildPipeline.BuildPlayer(options), options.locationPathName);
    }

    static void Finish(BuildReport report, string output)
    {
        Debug.Log("BUSHIDO_BUILD " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB -> " + output);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
