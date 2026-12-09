// Rental Inspection Sim - one-click web build: Rental Sim > 5 Build web version
// Output goes to <project>/Builds/RentalSimWeb. Status is written to Builds/web_build_status.txt
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RentalSimWebBuild
{
    const string OutDir = "Builds/RentalSimWeb";
    const string Status = "Builds/web_build_status.txt";

    [MenuItem("Rental Sim/5 Build web version")]
    public static void Build()
    {
        Directory.CreateDirectory("Builds");
        if (EditorApplication.isPlaying) { File.WriteAllText(Status, "FAILED: stop Play mode first"); return; }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            File.WriteAllText(Status, "UNSUPPORTED: Web build module is not installed for this Unity version");
            Debug.LogError("Rental Sim: Web build module is not installed. Add it in Unity Hub > Installs > Add modules > Web Build Support.");
            return;
        }
        File.WriteAllText(Status, "STARTED " + System.DateTime.Now);
        EditorSceneManager.SaveOpenScenes();
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        try
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // works on itch.io and GitHub Pages without server setup
            var opts = new BuildPlayerOptions
            {
                scenes = new[]
                {
                    "Assets/__My Project/RentalSim/Scenes/RI_Arrival.unity",
                    "Assets/__My Project/RentalSim/Scenes/RI_Lift.unity",
                    "Assets/__My Project/RentalSim/Scenes/RI_Street2.unity",
                    "Assets/__My Project/RentalSim/Scenes/RI_Unit2.unity",
                    "Assets/RentalInspection.unity"
                },
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport r = BuildPipeline.BuildPlayer(opts);
            File.WriteAllText(Status, r.summary.result + " errors=" + r.summary.totalErrors + " sizeMB=" + (r.summary.totalSize / 1048576) + " finished " + System.DateTime.Now);
        }
        catch (System.Exception e)
        {
            File.WriteAllText(Status, "FAILED: " + e.Message);
        }
    }
}
