using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VersaillesUXUM.EditorTools
{
    /// <summary>
    /// S4 — Arthur : build WebGL compatible GitHub Pages (gzip + decompressionFallback, noms de fichiers hachés).
    ///   Menu : Versailles UXUM > S4 Build > 1. Build WebGL (sortie : Build/WebGL, ignoré par git)
    ///   Batch : Unity -batchmode -quit -projectPath . -executeMethod VersaillesUXUM.EditorTools.BuildWebGL.BuildBatch
    /// Build/ est ignoré par .gitignore : la publication passe par la branche gh-pages (Tools/publier_gh_pages.*).
    /// </summary>
    public static class BuildWebGL
    {
        public const string OutputDir = "Build/WebGL";
        public const string PagesUrl = "https://alexxoxx.github.io/Versailles_UXUM/";

        public static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Versailles UXUM — Les Grandes Eaux";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;   // GitHub Pages n'envoie pas Content-Encoding: gzip
            PlayerSettings.WebGL.nameFilesAsHashes = true;       // exigé par la ROADMAP (cache navigateur)
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
        }

        [MenuItem("Versailles UXUM/S4 Build/1. Build WebGL")]
        public static void Build()
        {
            ConfigurePlayer();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || !scenes[0].EndsWith("Versailles_Domaine.unity"))
                Debug.LogWarning("[Versailles_UXUM][S4 Build] La première scène du build devrait être Assets/Scenes/Versailles_Domaine.unity (menu Intégration).");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[Versailles_UXUM][S4 Build] WebGL : {s.result}, {DirSize(OutputDir) / (1024f * 1024f):0.0} Mo, {s.totalErrors} erreur(s), {s.totalTime.TotalMinutes:0.0} min → {OutputDir}. " +
                      $"Publier : Tools/publier_gh_pages.ps1 (ou .sh) puis ouvrir {PagesUrl}");
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static void BuildBatch() => Build();

        /// <summary>Taille réelle du dossier de sortie (BuildReport.totalSize vaut 0 pour WebGL).</summary>
        static long DirSize(string dir) =>
            System.IO.Directory.Exists(dir)
                ? System.Linq.Enumerable.Sum(System.IO.Directory.GetFiles(dir, "*", System.IO.SearchOption.AllDirectories), f => new System.IO.FileInfo(f).Length)
                : 0;
    }
}
