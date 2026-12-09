// Dev helpers: open a scene and press Play, to check where the player starts.
using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class RentalPreview
{
    const string R = "Assets/__My Project/RentalSim/Scenes/";
    static void Play(string path, int runIndex)
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        EditorPrefs.SetInt("RentalPreviewRun", runIndex);
        EditorSceneManager.playModeStartScene = null; // preview the scene itself, not the street
        EditorApplication.playModeStateChanged += Restore;
        EditorApplication.isPlaying = true;
    }
    static void Restore(PlayModeStateChange s)
    {
        if (s != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= Restore;
        if (EditorPrefs.GetBool("RentalPlayFromStreet", true))
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(R + "RI_Arrival.unity");
    }

    [MenuItem("Rental Sim/Preview/Street 1 (game start)")] static void A() { Play(R + "RI_Arrival.unity", 1); }
    [MenuItem("Rental Sim/Preview/Lift")] static void B() { Play(R + "RI_Lift.unity", 1); }
    [MenuItem("Rental Sim/Preview/Street 2")] static void C() { Play(R + "RI_Street2.unity", 2); }
    [MenuItem("Rental Sim/Preview/House 1 arrival")] static void D() { Play("Assets/RentalInspection.unity", 1); }
    [MenuItem("Rental Sim/Preview/House 2 arrival")] static void E() { Play("Assets/RentalInspection.unity", 2); }
    [MenuItem("Rental Sim/Preview/Unit 2 (new layout)")] static void F() { Play(R + "RI_Unit2.unity", 2); }
    [MenuItem("Rental Sim/Preview/Stop")] static void S() { EditorApplication.isPlaying = false; }
}
