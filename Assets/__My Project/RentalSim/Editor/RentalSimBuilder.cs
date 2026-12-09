// Rental Inspection Sim - builds the hotspots and the extra scenes from the menu: Rental Sim > ...
// Safe to run again: it removes what it made last time and rebuilds it.
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class RentalSimBuilder
{
    const string Root = "Assets/__My Project/RentalSim";
    const string PlayerPrefab = "Assets/EZPZ Interaction Toolkit/Prefabs/Flat Screen Specific/EZPZ Player Flat Screen WASD.prefab";
    const string LightPrefab = "Assets/EZPZ Interaction Toolkit/Prefabs/Props/Lighting/EZPZ Scene Lighting Rig 0.prefab";
    const string ArrivalScene = Root + "/Scenes/RI_Arrival.unity";
    const string LiftScene = Root + "/Scenes/RI_Lift.unity";
    const string GroupName = "==== RENTAL SIM (move these markers) ====";

    static readonly string[] Checklist = { "Attached bathroom", "Kitchen", "View", "Beds", "Your needs", "Availability", "Signed in with agent" };

    [MenuItem("Rental Sim/Build everything")]
    public static void BuildEverything()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Rental Sim: stop Play mode first."); return; }
        string original = SceneManager.GetActiveScene().path;
        AddHotspotsToOpenScene();
        EditorSceneManager.SaveOpenScenes();
        BuildArrival();
        BuildLift();
        AddToBuildSettings(original, ArrivalScene, LiftScene);
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        Debug.Log("Rental Sim: build finished OK. Scenes: " + ArrivalScene + " and " + LiftScene);
    }

    [MenuItem("Rental Sim/1 Add inspection hotspots to the open scene")]
    public static void AddHotspotsToOpenScene()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Rental Sim: stop Play mode first."); return; }
        var old = GameObject.Find(GroupName);
        if (old != null) Object.DestroyImmediate(old);

        Vector3 origin = Vector3.zero, fwd = Vector3.forward, right = Vector3.right;
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name.StartsWith("EZPZ Player"))
            {
                origin = go.transform.position;
                fwd = go.transform.forward; fwd.y = 0; fwd.Normalize();
                right = go.transform.right; right.y = 0; right.Normalize();
                break;
            }
        }

        var group = new GameObject(GroupName);
        group.transform.position = origin;

        var intro = new GameObject("Rental Scene Intro").AddComponent<RentalSceneIntro>();
        intro.transform.SetParent(group.transform, false);
        intro.banner = "Rental inspection sim - Unit {UNIT}, Level {LEVEL}";
        intro.introTitle = "Open rental inspection";
        intro.introBody = "This is a simulation of a rental property inspection. You and your partner need an attached bathroom and a kitchen. You are inside Unit {UNIT} on Level {LEVEL}. The place is open for a short window only. Look at the glowing markers and click them to inspect the things that matter before the time runs out.";
        intro.checklistKeys = Checklist;
        intro.startsNewRun = false;

        Vector3 p = origin + fwd * 3f + Vector3.up * 1.1f;
        float gap = 1.6f;
        Hotspot(group.transform, p - right * gap * 3.5f, "START HERE - what is this?", "A rental inspection sim. Real open inspections often run only 10 to 15 minutes a day. If you miss the slot you may not see the place at all, and agents rarely progress an application from someone who did not turn up in person.", "", RentalAction.None, "", new Color(1f, 0.85f, 0.1f));
        Hotspot(group.transform, p - right * gap * 2.5f, "View", "Check the view and the light. Which way do the windows face? What do you look out on? Can you hear the street?", "View", RentalAction.None, "", new Color(0.2f, 0.7f, 1f));
        Hotspot(group.transform, p - right * gap * 1.5f, "Beds", "Bedrooms: how many are there, does a bed and a desk fit, does the door close, is there storage?", "Beds", RentalAction.None, "", new Color(0.2f, 0.7f, 1f));
        Hotspot(group.transform, p - right * gap * 0.5f, "Your needs", "Does it fit how you live? Kitchen or shared kitchen, laundry, internet, heating and cooling, transport, total cost.", "Your needs", RentalAction.None, "", new Color(0.2f, 0.7f, 1f));
        Hotspot(group.transform, p + right * gap * 0.5f, "Availability", "Ask before you leave: when can you move in, how long is the lease, how many other groups came today?", "Availability", RentalAction.None, "", new Color(0.2f, 0.7f, 1f));
        Hotspot(group.transform, p + right * gap * 1.5f, "Agent - sign in", "You are now recorded as attending. Agents usually will not book a place for you just because you like the listing. They want to see you came to look.", "Signed in with agent", RentalAction.MarkAttended, "", new Color(0.3f, 0.9f, 0.4f));
        BriefHotspots(group.transform, p + fwd * 1.6f, right, gap);
        Hotspot(group.transform, p + right * gap * 2.5f, "Leave - take the lift down", "Remember which floor you came in from.", "", RentalAction.LiftDown, "RI_Lift", new Color(1f, 0.4f, 0.3f));
        Hotspot(group.transform, p + right * gap * 3.5f, "Restart from the street (floor memory quiz)", "Going back to the building entrance.", "", RentalAction.LoadScene, "RI_Arrival", new Color(0.8f, 0.4f, 1f));

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Rental Sim: hotspots added in front of the player. Drag them to the right rooms.");
    }

    [MenuItem("Rental Sim/2 Build Arrival scene")]
    public static void BuildArrival()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.2f, 0));

        Block("Ground", new Vector3(0, -0.25f, 8), new Vector3(40, 0.5f, 40), new Color(0.35f, 0.37f, 0.4f));
        Block("Building", new Vector3(0, 6, 16), new Vector3(24, 12, 8), new Color(0.75f, 0.72f, 0.68f));
        Block("Street Door", new Vector3(-4, 1.25f, 11.9f), new Vector3(2, 2.5f, 0.2f), new Color(0.15f, 0.3f, 0.5f));
        Block("Car Park Ramp Door", new Vector3(4, 1.25f, 11.9f), new Vector3(3, 2.5f, 0.2f), new Color(0.2f, 0.2f, 0.2f));
        Block("Sign Board", new Vector3(0, 1.6f, 6.1f), new Vector3(4.2f, 2.2f, 0.15f), new Color(0.05f, 0.05f, 0.08f));
        Block("Sign Post", new Vector3(0, 0.3f, 6.1f), new Vector3(0.2f, 0.6f, 0.2f), new Color(0.2f, 0.2f, 0.2f));

        var sign = Text("Inspection Sign Text", new Vector3(0, 1.6f, 6.0f), 2.4f, new Vector2(4, 2), "", Color.white);
        sign.transform.rotation = Quaternion.identity;
        var rs = sign.gameObject.AddComponent<RentalSign>();
        rs.template = "OPEN INSPECTION TODAY\n<b>Unit {UNIT}  -  Level {LEVEL}</b>\nAttached bath - Kitchen\nOpen 15 minutes only\nRemember your LEVEL and your DOOR";

        var intro = new GameObject("Rental Scene Intro").AddComponent<RentalSceneIntro>();
        intro.banner = "Arriving at the building";
        intro.introTitle = "You and your partner need a place";
        intro.introBody = "You and your partner are looking for a home together. You both agreed on two must-haves: an ATTACHED BATHROOM and its own KITCHEN. Read the sign in front of you. The inspection is open for a short window only. Choose how you arrived: the street door (Ground) or the car park (Basement). You will need to remember the level going up and your entry floor coming back down.";
        intro.startsNewRun = true;
        intro.windowSeconds = 240;

        Hotspot(null, new Vector3(-4, 1.3f, 11.4f), "Street entrance - Ground floor", "You walk in from the street. Remember: you came in at GROUND.", "", RentalAction.EnterFromGround, "RI_Lift", new Color(0.2f, 0.7f, 1f));
        Hotspot(null, new Vector3(4, 1.3f, 11.4f), "Car park entrance - Basement", "You drive in and park. Remember: you came in at BASEMENT.", "", RentalAction.EnterFromBasement, "RI_Lift", new Color(1f, 0.6f, 0.2f));

        EditorSceneManager.SaveScene(scene, ArrivalScene);
    }

    [MenuItem("Rental Sim/3 Build Lift scene")]
    public static void BuildLift()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.2f, -0.9f));
        Color wall = new Color(0.6f, 0.62f, 0.65f);
        Block("Lift Floor", new Vector3(0, -0.1f, 0), new Vector3(3.2f, 0.2f, 3.2f), new Color(0.25f, 0.25f, 0.28f));
        Block("Lift Wall Front", new Vector3(0, 1.5f, 1.6f), new Vector3(3.2f, 3, 0.2f), wall);
        Block("Lift Wall Back", new Vector3(0, 1.5f, -1.6f), new Vector3(3.2f, 3, 0.2f), wall);
        Block("Lift Wall Left", new Vector3(-1.6f, 1.5f, 0), new Vector3(0.2f, 3, 3.2f), wall);
        Block("Lift Wall Right", new Vector3(1.6f, 1.5f, 0), new Vector3(0.2f, 3, 3.2f), wall);
        Block("Panel", new Vector3(0, 1.35f, 1.47f), new Vector3(1.3f, 1.9f, 0.06f), new Color(0.12f, 0.12f, 0.14f));

        var lift = new GameObject("Lift Controller").AddComponent<LiftController>();
        lift.display = Text("Lift Display", new Vector3(0, 2.55f, 1.42f), 1.3f, new Vector2(2.6f, 0.7f), "LIFT", new Color(1f, 0.6f, 0.1f));

        string[] labels = { "6", "5", "4", "3", "2", "1", "G", "B" };
        for (int i = 0; i < labels.Length; i++)
        {
            int col = i % 2, row = i / 2;
            Vector3 pos = new Vector3(col == 0 ? -0.28f : 0.28f, 2.0f - row * 0.42f, 1.4f);
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "Lift Button " + labels[i];
            b.transform.position = pos;
            b.transform.localScale = new Vector3(0.3f, 0.3f, 0.08f);
            b.GetComponent<Renderer>().sharedMaterial = Mat(labels[i] == "G" || labels[i] == "B" ? new Color(0.9f, 0.75f, 0.2f) : new Color(0.85f, 0.85f, 0.9f));
            var ig = b.AddComponent<InteractableGeneral>();
            ig.hoverText = "Press " + (labels[i] == "G" ? "Ground" : labels[i] == "B" ? "Basement" : "Level " + labels[i]);
            ig.customTouchDistance = 4;
            var lb = b.AddComponent<LiftButton>();
            lb.floorLabel = labels[i]; lb.lift = lift;
            Text("Label " + labels[i], pos + new Vector3(0, 0, -0.05f), 1.6f, new Vector2(0.3f, 0.3f), labels[i], Color.black);
        }
        EditorSceneManager.SaveScene(scene, LiftScene);
    }

    const string BathTitle = "Attached bathroom";
    const string KitchenTitle = "Kitchen";

    static void BriefHotspots(Transform group, Vector3 p, Vector3 right, float gap)
    {
        Hotspot(group, p - right * gap * 0.5f, BathTitle, "Must-have 1 for you and your partner. Is the bathroom attached to the bedroom or shared down the hall? Check the shower, the water pressure and the ventilation.", "Attached bathroom", RentalAction.None, "", new Color(1f, 0.5f, 0.8f));
        Hotspot(group, p + right * gap * 0.5f, KitchenTitle, "Must-have 2 for you and your partner. Is this kitchen yours or a common kitchen? Check the stove, the fridge space and the storage.", "Kitchen", RentalAction.None, "", new Color(1f, 0.5f, 0.8f));
    }

    // Adds the partner brief (bathroom + kitchen) without moving any marker you already placed.
    [MenuItem("Rental Sim/4 Update story - partner brief (keeps your marker positions)")]
    public static void UpdateStory()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Rental Sim: stop Play mode first."); return; }
        EditorSceneManager.SaveOpenScenes();
        string original = SceneManager.GetActiveScene().path;
        var group = GameObject.Find(GroupName);
        if (group == null) { AddHotspotsToOpenScene(); }
        else
        {
            var intro = group.GetComponentInChildren<RentalSceneIntro>(true);
            if (intro != null)
            {
                intro.checklistKeys = Checklist;
                intro.introBody = "This is a simulation of a rental property inspection. You and your partner need an attached bathroom and a kitchen. You are inside Unit {UNIT} on Level {LEVEL}. The place is open for a short window only. Click the glowing markers to inspect what matters before the time runs out.";
                EditorUtility.SetDirty(intro);
            }
            if (group.transform.Find("Hotspot - " + BathTitle) == null)
            {
                Vector3 fwd = Vector3.forward, right = Vector3.right;
                foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                    if (go.name.StartsWith("EZPZ Player")) { fwd = go.transform.forward; fwd.y = 0; fwd.Normalize(); right = go.transform.right; right.y = 0; right.Normalize(); break; }
                BriefHotspots(group.transform, group.transform.position + fwd * 4.6f + Vector3.up * 1.1f, right, 1.6f);
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        EditorSceneManager.SaveOpenScenes();
        BuildArrival();
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        Debug.Log("Rental Sim: story updated OK.");
    }

    // ---------- helpers ----------

    static Scene NewScene()
    {
        Directory.CreateDirectory(Root + "/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.62f, 0.66f);
        var lp = AssetDatabase.LoadAssetAtPath<GameObject>(LightPrefab);
        if (lp != null) PrefabUtility.InstantiatePrefab(lp);
        else
        {
            var l = new GameObject("Sun").AddComponent<Light>();
            l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        return scene;
    }

    static void Player(Vector3 pos)
    {
        var pp = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (pp == null) { Debug.LogError("Rental Sim: player prefab not found at " + PlayerPrefab); return; }
        var p = (GameObject)PrefabUtility.InstantiatePrefab(pp);
        p.transform.position = pos;
    }

    static GameObject Block(string name, Vector3 pos, Vector3 scale, Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.position = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        return g;
    }

    static TextMeshPro Text(string name, Vector3 pos, float size, Vector2 box, string text, Color c)
    {
        var g = new GameObject(name);
        g.transform.position = pos;
        var t = g.AddComponent<TextMeshPro>();
        t.rectTransform.sizeDelta = box;
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.color = c; t.text = text;
        return t;
    }

    static void Hotspot(Transform parent, Vector3 pos, string title, string body, string key, RentalAction action, string scene, Color c)
    {
        var holder = new GameObject("Hotspot - " + title);
        if (parent != null) holder.transform.SetParent(parent, true);
        holder.transform.position = pos;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Click Target";
        cube.transform.SetParent(holder.transform, false);
        cube.transform.localScale = Vector3.one * 0.45f;
        cube.transform.localRotation = Quaternion.Euler(0, 45, 0);
        cube.GetComponent<Renderer>().sharedMaterial = Mat(c, true);
        var ig = cube.AddComponent<InteractableGeneral>();
        ig.hoverText = "Click: " + title;
        ig.customTouchDistance = 5;
        var h = cube.AddComponent<RentalHotspot>();
        h.title = title; h.body = body; h.checklistKey = key; h.action = action; h.sceneToLoad = scene;

        var t = Text("Label", Vector3.zero, 1.6f, new Vector2(1.5f, 0.8f), title, Color.white);
        t.transform.SetParent(holder.transform, false);
        t.transform.localPosition = new Vector3(0, 0.65f, 0);
        var s = t.gameObject.AddComponent<RentalSign>();
        s.template = title; s.faceCamera = true;
    }

    static Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Material Mat(Color c, bool glow = false)
    {
        string name = "RS_" + ColorUtility.ToHtmlStringRGB(c) + (glow ? "_glow" : "");
        string path = Root + "/Materials/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Directory.CreateDirectory(Root + "/Materials");
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 0.6f);
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void AddToBuildSettings(params string[] paths)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var p in paths)
        {
            if (string.IsNullOrEmpty(p)) continue;
            int i = list.FindIndex(s => s.path == p);
            if (i >= 0) list[i] = new EditorBuildSettingsScene(p, true);
            else list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }
}
