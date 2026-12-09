// Makes the Play button always start the game from the street (RI_Arrival), whatever scene is open in the editor.
// To turn this off: Rental Sim > Play from street: OFF.
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class RentalPlayStart
{
    const string Start = "Assets/__My Project/RentalSim/Scenes/RI_Arrival.unity";
    const string Key = "RentalPlayFromStreet";

    static RentalPlayStart() { Apply(); }

    static void Apply()
    {
        bool on = EditorPrefs.GetBool(Key, true);
        EditorSceneManager.playModeStartScene = on ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Start) : null;
    }

    [MenuItem("Rental Sim/Play from street: ON")] static void On() { EditorPrefs.SetBool(Key, true); Apply(); }
    [MenuItem("Rental Sim/Play from street: OFF")] static void Off() { EditorPrefs.SetBool(Key, false); Apply(); }
}
