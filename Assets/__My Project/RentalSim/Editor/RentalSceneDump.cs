// Writes every object's name, path and world bounds to Builds/scene_dump.txt so placement can be planned.
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public static class RentalSceneDump
{
    [MenuItem("Rental Sim/Dev - Dump open scene layout")]
    public static void Dump()
    {
        var sb = new StringBuilder();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            Walk(root.transform, "", sb, 0);
        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/scene_dump_" + SceneManager.GetActiveScene().name + ".txt", sb.ToString());
        Debug.Log("Rental Sim: dump written");
    }

    [MenuItem("Rental Sim/Dev - Dump main + arrival scenes")]
    public static void DumpBoth()
    {
        EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene("Assets/__My Project/RentalSim/Scenes/RI_Arrival.unity", OpenSceneMode.Single);
        Dump();
        EditorSceneManager.OpenScene("Assets/RentalInspection.unity", OpenSceneMode.Single);
        Dump();
    }

    static void Walk(Transform t, string path, StringBuilder sb, int depth)
    {
        string p = path + "/" + t.name;
        var r = t.GetComponent<Renderer>();
        var c = t.GetComponent<Collider>();
        var cam = t.GetComponent<Camera>();
        string b = "";
        if (r != null) b = " R c=" + V(r.bounds.center) + " s=" + V(r.bounds.size);
        else if (c != null) b = " C c=" + V(c.bounds.center) + " s=" + V(c.bounds.size);
        sb.AppendLine(new string(' ', depth) + (t.gameObject.activeInHierarchy ? "" : "[off] ") + t.name + " pos=" + V(t.position) + " rotY=" + t.eulerAngles.y.ToString("0") + b + (cam != null ? " CAMERA" : ""));
        if (depth < 7) foreach (Transform ch in t) Walk(ch, p, sb, depth + 1);
    }

    static string V(Vector3 v) { return "(" + v.x.ToString("0.0") + "," + v.y.ToString("0.0") + "," + v.z.ToString("0.0") + ")"; }
}
