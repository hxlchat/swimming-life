using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Conbini.Editor
{
    public static class WebBuild
    {
        [MenuItem("Conbini/Build Web Preview")]
        public static void Build()
        {
            ProjectSetup.Initialize();
            ProjectSetup.EconomySmokeTests();
            const string scene = "Assets/Scenes/Conbini.unity";
            if (!File.Exists(scene)) throw new BuildFailedException("Conbini scene missing");
            string output = Path.GetFullPath("Build/Web");
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-customBuildPath");
            if (i >= 0 && i + 1 < args.Length) output = Path.GetFullPath(args[i+1]);
            if (!Application.isBatchMode)
            {
                output = EditorUtility.SaveFolderPanel("Export Unity Web preview", Path.GetFullPath("."), "Web");
                if (string.IsNullOrEmpty(output)) return;
            }
            Directory.CreateDirectory(output);
            // Gzip with decompression fallback avoids requiring custom Content-Encoding on static hosts.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Unity Web build failed: " + result.summary.result);
            Debug.Log("Unity Web preview built at " + output);
        }
    }
}
