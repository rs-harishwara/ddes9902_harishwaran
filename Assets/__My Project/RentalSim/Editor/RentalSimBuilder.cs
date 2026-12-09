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
    const string Street2Scene = Root + "/Scenes/RI_Street2.unity";
    const string Unit2Scene = Root + "/Scenes/RI_Unit2.unity";
    const string GroupName = "==== RENTAL SIM (move these markers) ====";

    static readonly string[] Checklist = { "Attached bathroom", "Kitchen", "Mould", "Lights", "Mirror", "Windows", "Beds", "Your needs", "Availability", "Signed in with agent" };
    static readonly string[] Checklist2 = { "Bathroom", "Shared kitchen", "Storage", "Windows", "View", "Beds", "Noise", "Availability", "Signed in with agent" };

    [MenuItem("Rental Sim/Build everything")]
    public static void BuildEverything()
    {
        if (EditorApplication.isPlaying) { Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/builder_log.txt", "SKIPPED (Play mode is on) " + System.DateTime.Now); Debug.LogError("Rental Sim: stop Play mode first."); return; }
        try { BuildEverythingInner(); File.WriteAllText("Builds/builder_log.txt", "OK " + System.DateTime.Now); }
        catch (System.Exception e) { Directory.CreateDirectory("Builds"); File.WriteAllText("Builds/builder_log.txt", "FAILED " + e); Debug.LogException(e); }
    }

    static void BuildEverythingInner()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Rental Sim: stop Play mode first."); return; }
        const string UnitScene = "Assets/RentalInspection.unity";
        string original = UnitScene;
        if (SceneManager.GetActiveScene().path == UnitScene) EditorSceneManager.SaveOpenScenes();
        EditorSceneManager.OpenScene(UnitScene, OpenSceneMode.Single);
        AddHotspotsToOpenScene();
        EditorSceneManager.SaveOpenScenes();
        BuildArrival();
        BuildLift();
        BuildStreet2();
        BuildUnit2();
        AddToBuildSettings(original, ArrivalScene, LiftScene, Street2Scene, Unit2Scene);
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
        Debug.Log("Rental Sim: build finished OK. Scenes: " + ArrivalScene + " and " + LiftScene);
    }

    // ----- Unit layout (RentalInspection scene, right-hand house: x 1.1 to 16.5, z -1.9 to 12.1, floor y 2.65) -----
    // Every marker sits on the thing it is about. Change a Vector3 here and run the menu again to move one.
    const float FloorY = 2.65f;
    const string AgentPrefab = "Assets/EZPZ Interaction Toolkit/Prefabs/Props/Characters/Person Standin Dummy - Basic.prefab";

    [MenuItem("Rental Sim/1 Place inspection checks in the unit rooms")]
    public static void AddHotspotsToOpenScene()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Rental Sim: stop Play mode first."); return; }
        var old = GameObject.Find(GroupName);
        if (old != null) Object.DestroyImmediate(old);

        // Player arrives from the lift in the hallway, facing the unit's front door (door gap at x 13.9-16.5, z 12.1).
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name.StartsWith("EZPZ Player"))
            {
                Undo.RecordObject(go.transform, "Move player");
                go.transform.position = new Vector3(15.2f, FloorY + 0.05f, 16.5f);
                go.transform.rotation = Quaternion.Euler(0, 180, 0);
                break;
            }
        }

        var group = new GameObject(GroupName).transform;

        var intro = new GameObject("Rental Scene Intro").AddComponent<RentalSceneIntro>();
        intro.transform.SetParent(group, false);
        intro.banner = "Unit {UNIT}, Level {LEVEL} - open inspection";
        intro.introTitle = "You made it to Level {LEVEL}";
        intro.introBody = "Unit {UNIT} is through the door in front of you. You and your partner need an attached bathroom and a kitchen. Walk through every room and click the glowing markers to collect each check on your list before the open time runs out.";
        intro.checklistKeys = Checklist;
        intro.startsNewRun = false;
        intro.run2IntroTitle = "Second inspection - Unit {UNIT}, Level {LEVEL}";
        intro.run2IntroBody = "You found the right building and entrance. Unit {UNIT} is the door in front of you. Same must-haves: attached bathroom and kitchen. Collect every check before the time runs out, then leave by the floor matching the entrance you used ({ENTRANCE}).";
        var spawn2 = new GameObject("Run 2 Spawn (house 2 hallway)").transform;
        spawn2.SetParent(group, false);
        spawn2.position = new Vector3(-6.5f, FloorY + 0.05f, 16.5f);
        spawn2.rotation = Quaternion.Euler(0, 180, 0);
        intro.run2Spawn = spawn2;
        intro.run2ChecklistKeys = Checklist2;
        intro.run2IntroBody = "You found the right building and entrance. Unit {UNIT} is the door in front of you. This house has a different checklist. Collect every check before the time runs out, then leave by the floor matching the entrance you used.";

        Color must = new Color(1f, 0.5f, 0.8f), check = new Color(0.2f, 0.7f, 1f), warn = new Color(0.55f, 0.75f, 0.25f), go2 = new Color(1f, 0.4f, 0.3f), agent = new Color(0.3f, 0.9f, 0.4f);
        float y = FloorY;

        // Hallway, outside the door
        Hotspot(group, new Vector3(16.3f, y + 1.6f, 15.0f), "What is this?", "A rental inspection sim. Real open inspections often run only 10 to 15 minutes. Miss the slot and you may not see the place, and agents rarely move an application forward for someone who did not turn up.", "", RentalAction.None, "", new Color(1f, 0.85f, 0.1f), 0.35f);
        Hotspot(group, new Vector3(14.0f, y + 1.4f, 15.6f), "Leave - take the lift down", "Remember which floor you came in from.", "", RentalAction.LiftDown, "RI_Lift", go2, 0.4f);

        // Just inside the front door: the agent
        var ap = AssetDatabase.LoadAssetAtPath<GameObject>(AgentPrefab);
        if (ap != null)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(ap);
            a.name = "Agent (stand-in)";
            a.transform.SetParent(group, true);
            a.transform.position = new Vector3(15.6f, y, 9.6f);
            a.transform.rotation = Quaternion.Euler(0, 0, 0);
        }
        Hotspot(group, new Vector3(14.6f, y + 1.3f, 10.2f), "Agent - sign in", "You are now recorded as attending. Agents rarely book a place for you just because you liked the listing. They want to see you came to look.", "Signed in with agent", RentalAction.MarkAttended, "", agent, 0.35f);
        Hotspot(group, new Vector3(14.6f, y + 0.6f, 10.2f), "Availability", "Ask the agent: when can you move in, how long is the lease, how many other groups came today?", "Availability", RentalAction.None, "", check, 0.3f);

        // Back strip: kitchen corner with the stove, bathroom corner with the mirror
        Hotspot(group, new Vector3(14.9f, y + 1.5f, 1.8f), "Kitchen", "Must-have 2 for you and your partner. This unit has its own kitchen bench. Check the stove works, the fridge space and the cupboards.", "Kitchen", RentalAction.None, "", must, 0.35f);
        Hotspot(group, new Vector3(4.7f, y + 1.8f, 10.1f), "Mirror", "Look in the mirror and around it: cracks, loose fixing, steam damage behind it. Bathroom mirrors hide damp.", "Mirror", RentalAction.None, "", check, 0.3f);
        Hotspot(group, new Vector3(2.8f, y + 1.1f, 9.0f), "Attached bathroom", "Must-have 1 for you and your partner. Is it attached to the bedroom or shared down the hall? Run the shower, check the water pressure and the fan.", "Attached bathroom", RentalAction.None, "", must, 0.35f);
        Block("Mould patch", new Vector3(1.23f, y + 2.6f, 11.6f), new Vector3(0.03f, 0.9f, 0.7f), new Color(0.12f, 0.16f, 0.1f)).transform.SetParent(group, true);
        Hotspot(group, new Vector3(1.6f, y + 2.6f, 11.3f), "Mould", "Black spots high in the corner. Check ceilings, window frames and behind furniture. Mould means damp, and damp is a health risk. Ask what has been done about it.", "Mould", RentalAction.None, "", warn, 0.3f);

        // Bedroom (bed 1)
        Hotspot(group, new Vector3(3.4f, y + 0.9f, 4.6f), "Beds", "Does a double bed fit with room to walk round it? Is there storage, does the door close, is it quiet?", "Beds", RentalAction.None, "", check, 0.35f);
        Block("Window - bedroom", new Vector3(3.4f, y + 2.0f, -1.77f), new Vector3(1.8f, 1.2f, 0.05f), new Color(0.6f, 0.85f, 1f)).transform.SetParent(group, true);
        Hotspot(group, new Vector3(3.4f, y + 2.0f, -1.4f), "Windows", "Do they open and lock? Any drafts, condensation or broken seals? Are there screens and blinds?", "Windows", RentalAction.None, "", check, 0.3f);

        // Living room (TV, dining table)
        Block("Window - living", new Vector3(14.6f, y + 2.0f, -1.77f), new Vector3(2.2f, 1.4f, 0.05f), new Color(0.6f, 0.85f, 1f)).transform.SetParent(group, true);
        // (View is checked in house 2)
        Hotspot(group, new Vector3(11.5f, y + 3.3f, 1.0f), "Lights", "Flick every switch. Do all the lights work? Is there enough daylight, or will you need lamps on all day?", "Lights", RentalAction.None, "", new Color(1f, 0.95f, 0.6f), 0.3f);
        Hotspot(group, new Vector3(12.0f, y + 1.5f, 2.7f), "Your needs", "Does it fit how the two of you live? Laundry, internet, heating and cooling, transport, and the total weekly cost.", "Your needs", RentalAction.None, "", check, 0.35f);

        foreach (var hs in group.GetComponentsInChildren<RentalHotspot>(true))
            if (hs.title != "What is this?") hs.onlyRun = 1;
        // Your door boards: link them to the game so they always match the plan and the lift.
        HideBoard("home sign 3 (7)");   // number "15" above house 1's door - removed, it clashed with the plan
        HideBoard("home sign 3 (6)");   // number "17" above house 2's door - removed
        LinkBoard("home sign 3 (9)", "Building to inspect:\nUnit {UNIT}, Level {LEVEL}");

        // Second inspection now happens in its own scene (RI_Unit2) with a different layout.
        // Green arrows from the living room to the lift marker, shown when done or time is short.
        intro.exitGuide = ExitGuide(group, new[] {
            new Vector3(12f, y, 3.5f), new Vector3(15.2f, y, 5.2f), new Vector3(15.2f, y, 9.0f),
            new Vector3(15.2f, y, 12.8f), new Vector3(14.4f, y, 15.0f) });

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Rental Sim: checks placed in the unit rooms.");
    }


    // Left-hand house: x -19 to -5.3, door gap about x -7.6 to -5.3 at z 12.1. Same checks as the right-hand house.
    static void PlaceHouseTwo(Transform group, float y, Color must, Color check, Color warn, Color agent)
    {
        var h2 = new GameObject("House 2 checks").transform;
        h2.SetParent(group, false);

        var ap = AssetDatabase.LoadAssetAtPath<GameObject>(AgentPrefab);
        if (ap != null)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(ap);
            a.name = "Agent (stand-in) - house 2";
            a.transform.SetParent(h2, true);
            a.transform.position = new Vector3(-6.2f, y, 9.6f);
            a.transform.rotation = Quaternion.Euler(0, 0, 0);
        }
        Hotspot(h2, new Vector3(-7.2f, y + 1.3f, 10.2f), "Agent - sign in", "You are now recorded as attending this second inspection. Turning up to both is what gets your application looked at.", "Signed in with agent", RentalAction.MarkAttended, "", agent, 0.35f);
        Hotspot(h2, new Vector3(-7.2f, y + 0.6f, 10.2f), "Availability", "Ask the agent: when can you move in, and is the price the same as the first place?", "Availability", RentalAction.None, "", check, 0.3f);
        Hotspot(h2, new Vector3(-17.3f, y + 1.1f, 9.0f), "Bathroom", "Is this bathroom attached to the bedroom, or do you walk through the living room to get here? Check the shower and the fan.", "Bathroom", RentalAction.None, "", must, 0.35f);
        Hotspot(h2, new Vector3(-4.3f, y + 1.5f, 6.8f), "Shared kitchen", "This unit has no kitchen of its own: this is the kitchen shared between the units. That fails one of your must-haves. How clean is it, and how many people share it?", "Shared kitchen", RentalAction.None, "", must, 0.35f);
        Hotspot(h2, new Vector3(-10.5f, y + 1.6f, 9.3f), "Storage", "Open the wardrobe. Is there room for two people's clothes, a suitcase and a vacuum?", "Storage", RentalAction.None, "", check, 0.3f);
        Hotspot(h2, new Vector3(-17.2f, y + 0.9f, 2.8f), "Beds", "Does a double bed fit with room to walk round it? Is the bedroom away from the shared kitchen noise?", "Beds", RentalAction.None, "", check, 0.35f);
        Block("Window - bedroom - house 2", new Vector3(-16.6f, y + 2.0f, -1.77f), new Vector3(1.8f, 1.2f, 0.05f), new Color(0.6f, 0.85f, 1f)).transform.SetParent(h2, true);
        Hotspot(h2, new Vector3(-16.6f, y + 2.0f, -1.4f), "Windows", "Do they open and lock? Any drafts, condensation or broken seals?", "Windows", RentalAction.None, "", check, 0.3f);
        Block("Window - living - house 2", new Vector3(-7.0f, y + 2.0f, -1.77f), new Vector3(2.2f, 1.4f, 0.05f), new Color(0.6f, 0.85f, 1f)).transform.SetParent(h2, true);
        Hotspot(h2, new Vector3(-7.0f, y + 2.0f, -1.4f), "View", "What do you look out on? Which way does it face for sun? Compare it with the first place.", "View", RentalAction.None, "", check, 0.35f);
        Hotspot(h2, new Vector3(-5.8f, y + 1.6f, 3.0f), "Noise", "Put your ear to this wall: the shared kitchen is right behind it. Can you hear people cooking and talking?", "Noise", RentalAction.None, "", warn, 0.3f);
        Hotspot(h2, new Vector3(-8.5f, y + 1.4f, 15.6f), "Leave - take the lift down", "Get out at the floor that matches the entrance you used.", "", RentalAction.LiftDown, "RI_Lift", new Color(1f, 0.4f, 0.3f), 0.4f);
        foreach (var hs in h2.GetComponentsInChildren<RentalHotspot>(true)) hs.onlyRun = 2;
    }

    [MenuItem("Rental Sim/4 Build second street scene")]
    public static void BuildStreet2()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.2f, 0), 0);
        Block("Ground", new Vector3(0, -0.25f, 10), new Vector3(60, 0.5f, 44), new Color(0.35f, 0.37f, 0.4f));
        Block("Footpath", new Vector3(0, 0.02f, 11), new Vector3(60, 0.06f, 3), new Color(0.55f, 0.55f, 0.55f));
        var st = Text("Street Name", new Vector3(0, 3.2f, 6), 3f, new Vector2(8, 1), "ANZAC STREET", Color.white);
        Block("Street Sign Board", new Vector3(0, 3.2f, 6.1f), new Vector3(6.5f, 0.9f, 0.1f), new Color(0.1f, 0.35f, 0.2f));
        Block("Street Sign Post", new Vector3(3.4f, 1.4f, 6.1f), new Vector3(0.15f, 2.8f, 0.15f), new Color(0.2f, 0.2f, 0.2f));

        int[] nums = RentalState.StreetNumbers;
        float[] xs = { -17f, 0f, 17f };
        Color[] cols = { new Color(0.78f, 0.7f, 0.62f), new Color(0.7f, 0.74f, 0.78f), new Color(0.76f, 0.72f, 0.7f) };
        for (int i = 0; i < 3; i++)
        {
            float x = xs[i]; int n = nums[i];
            Block("Building " + n, new Vector3(x, 7, 18), new Vector3(14, 14, 8), cols[i]);
            Block("Number Plate " + n, new Vector3(x, 4.6f, 13.95f), new Vector3(2.4f, 1.3f, 0.05f), new Color(0.08f, 0.08f, 0.1f));
            Text("Number " + n, new Vector3(x, 4.6f, 13.9f), 7f, new Vector2(2.4f, 1.3f), n.ToString(), Color.white);

            Block("Lobby A door " + n, new Vector3(x - 4.5f, 1.25f, 13.95f), new Vector3(2f, 2.5f, 0.1f), new Color(0.15f, 0.3f, 0.5f));
            Block("Lobby B door " + n, new Vector3(x, 1.25f, 13.95f), new Vector3(2f, 2.5f, 0.1f), new Color(0.15f, 0.3f, 0.5f));
            Block("Car park door " + n, new Vector3(x + 4.5f, 1.25f, 13.95f), new Vector3(3f, 2.5f, 0.1f), new Color(0.2f, 0.2f, 0.2f));

            string[] ents = { "Lobby A", "Lobby B", "Car park" };
            float[] ex = { x - 4.5f, x, x + 4.5f };
            for (int e = 0; e < 3; e++)
            {
                var h = Hotspot(null, new Vector3(ex[e], 1.3f, 13.4f), ents[e], "", "", RentalAction.TryEntrance, "RI_Lift",
                    ents[e] == "Car park" ? new Color(1f, 0.6f, 0.2f) : new Color(0.2f, 0.7f, 1f), 0.4f);
                h.buildingNumber = n; h.entranceName = ents[e];
                h.title = "No. " + n + " - " + ents[e];
                h.body = "Trying No. " + n + " Anzac St, " + ents[e] + "...";
                h.GetComponent<InteractableGeneral>().hoverText = "Enter: No. " + n + " " + ents[e];
                h.label.text = ents[e];
                var rsg = h.label.GetComponent<RentalSign>(); if (rsg != null) rsg.template = ents[e];
                h.transform.parent.name = "Entrance - No. " + n + " - " + ents[e];
            }
        }

        var intro = new GameObject("Rental Scene Intro").AddComponent<RentalSceneIntro>();
        intro.banner = "Second inspection - find the building and the entrance";
        intro.introTitle = "Inspection 2 is open now";
        intro.introBody = "You are on Anzac Street. Find the building number and the entrance from this morning's plan. Wrong building or wrong entrance costs you time.";
        intro.nextStep = "Next: find the building number and entrance from this morning's plan";
        intro.startsNewRun = false;
        EditorSceneManager.SaveScene(scene, Street2Scene);
    }


    // ----- Second inspection: a different unit with its own floor layout -----
    static readonly string[] Unit2Checklist = { "Bathroom", "Shared kitchen", "Storage", "Windows", "View", "Beds", "Noise", "Availability", "Signed in with agent" };

    [MenuItem("Rental Sim/6 Build second unit (new layout)")]
    public static void BuildUnit2()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.1f, -7.6f), 0);
        Color wall = new Color(0.78f, 0.76f, 0.72f), floorC = new Color(0.45f, 0.38f, 0.3f), corr = new Color(0.4f, 0.42f, 0.45f);
        float H = 3f, T = 0.2f;
        GameObject W(string n, float x0, float x1, float z0, float z1) { return Block(n, new Vector3((x0 + x1) / 2, H / 2, (z0 + z1) / 2), new Vector3(Mathf.Max(T, x1 - x0), H, Mathf.Max(T, z1 - z0)), wall); }

        // Floors
        Block("Corridor floor", new Vector3(4, -0.05f, -6), new Vector3(16, 0.1f, 6), corr);
        Block("Unit floor", new Vector3(0, -0.05f, 3), new Vector3(12, 0.1f, 12), floorC);
        // Corridor + shared kitchen walls
        W("Corridor back", -4, 12, -9, -9);
        W("Corridor left", -4, -4, -9, -3);
        W("Corridor right", 12, 12, -9, -3);
        W("Kitchen divider A", 6, 6, -9, -6.8f);
        W("Kitchen divider B", 6, 6, -5.2f, -3);
        W("Front wall left", -6, -0.8f, -3, -3);
        W("Front wall right", 0.8f, 12, -3, -3);
        Block("Lift doors", new Vector3(0, 1.2f, -8.85f), new Vector3(1.6f, 2.4f, 0.1f), new Color(0.3f, 0.3f, 0.33f));
        Text("Lift sign", new Vector3(0, 2.6f, -8.75f), 2f, new Vector2(2, 0.5f), "LIFT", Color.white).transform.rotation = Quaternion.Euler(0, 180, 0);
        var us = Text("Unit door sign", new Vector3(0, 2.5f, -3.15f), 2f, new Vector2(2, 0.5f), "", Color.white);
        us.gameObject.AddComponent<RentalSign>().template = "Unit {UNIT}";
        var ks = Text("Kitchen sign", new Vector3(5.85f, 2.4f, -6f), 1.6f, new Vector2(2.4f, 0.5f), "SHARED KITCHEN", Color.white);
        ks.transform.rotation = Quaternion.Euler(0, 90, 0);
        // Shared kitchen fittings
        Block("Shared bench", new Vector3(9, 0.45f, -3.45f), new Vector3(5, 0.9f, 0.6f), new Color(0.85f, 0.85f, 0.85f));
        Block("Shared stove", new Vector3(10.5f, 0.92f, -3.45f), new Vector3(0.7f, 0.05f, 0.55f), new Color(0.1f, 0.1f, 0.1f));
        Block("Shared fridge", new Vector3(11.5f, 0.9f, -8.5f), new Vector3(0.8f, 1.8f, 0.8f), new Color(0.9f, 0.9f, 0.92f));

        // Unit outer walls
        W("Unit left", -6, -6, -3, 9);
        W("Unit right", 6, 6, -3, 9);
        W("Unit back", -6, 6, 9, 9);
        // Bathroom (off the living room, not attached to the bedroom)
        W("Bathroom wall side A", 2, 2, -3, -1.0f);
        W("Bathroom wall side B", 2, 2, 0.0f, 1);
        W("Bathroom wall top", 2, 6, 1, 1);
        Block("Shower", new Vector3(5.3f, 1f, -2.3f), new Vector3(1.1f, 2f, 1.1f), new Color(0.6f, 0.8f, 0.95f));
        Block("Basin", new Vector3(2.6f, 0.8f, 0.5f), new Vector3(0.6f, 0.15f, 0.45f), Color.white);
        // Bedroom
        W("Bedroom wall front A", 2, 2.3f, 4, 4);
        W("Bedroom wall front B", 3.3f, 6, 4, 4);
        W("Bedroom wall side", 2, 2, 4, 9);
        Block("Bed", new Vector3(3.8f, 0.3f, 7.2f), new Vector3(2.2f, 0.6f, 2f), new Color(0.75f, 0.75f, 0.9f));
        Block("Wardrobe", new Vector3(5.55f, 1f, 5.2f), new Vector3(0.7f, 2f, 1.6f), new Color(0.55f, 0.4f, 0.3f));
        // Living room
        Block("Sofa", new Vector3(-2.5f, 0.4f, 4.8f), new Vector3(2.2f, 0.8f, 0.9f), new Color(0.35f, 0.45f, 0.4f));
        Block("Coffee table", new Vector3(-2.5f, 0.25f, 6.2f), new Vector3(1.2f, 0.5f, 0.6f), new Color(0.5f, 0.35f, 0.25f));
        // Windows
        Block("Window - living (view)", new Vector3(-2.5f, 1.6f, 8.88f), new Vector3(3f, 1.5f, 0.05f), new Color(0.6f, 0.85f, 1f));
        Block("Window - bedroom", new Vector3(4f, 1.6f, 8.88f), new Vector3(1.6f, 1.2f, 0.05f), new Color(0.6f, 0.85f, 1f));
        Block("Window - side (road)", new Vector3(-5.88f, 1.6f, 4f), new Vector3(0.05f, 1.2f, 1.6f), new Color(0.6f, 0.85f, 1f));
        // Something to look at outside: a busy road and towers
        Block("Main road", new Vector3(-14, -6, 4), new Vector3(6, 0.1f, 60), new Color(0.2f, 0.2f, 0.22f));
        for (int i = 0; i < 5; i++) Block("Tower " + i, new Vector3(-12 + i * 7, 8 + (i % 2) * 6, 26), new Vector3(5, 30 + (i % 3) * 8, 5), new Color(0.55f, 0.58f, 0.62f));

        // Agent near the door
        var ap = AssetDatabase.LoadAssetAtPath<GameObject>(AgentPrefab);
        if (ap != null)
        {
            var a = (GameObject)PrefabUtility.InstantiatePrefab(ap);
            a.name = "Agent (stand-in)";
            a.transform.position = new Vector3(-1.8f, 0, -1.6f);
            a.transform.rotation = Quaternion.Euler(0, 180, 0);
        }

        Color must = new Color(1f, 0.5f, 0.8f), check = new Color(0.2f, 0.7f, 1f), warn = new Color(0.55f, 0.75f, 0.25f), agentC = new Color(0.3f, 0.9f, 0.4f);
        Hotspot(null, new Vector3(-1.0f, 1.3f, -1.2f), "Agent - sign in", "You are now recorded as attending this second inspection. Turning up to both is what gets your application looked at.", "Signed in with agent", RentalAction.MarkAttended, "", agentC, 0.35f);
        Hotspot(null, new Vector3(-1.0f, 0.6f, -1.2f), "Availability", "Ask the agent: when can you move in, and is the rent the same as the first place?", "Availability", RentalAction.None, "", check, 0.3f);
        Hotspot(null, new Vector3(4.0f, 1.3f, -0.8f), "Bathroom", "To reach this bathroom from the bedroom you walk through the living room. It is not attached - that fails must-have 1. Check the shower and the fan anyway.", "Bathroom", RentalAction.None, "", must, 0.35f);
        Hotspot(null, new Vector3(9.0f, 1.4f, -4.1f), "Shared kitchen", "This unit has no kitchen of its own. This one is shared by the whole floor - that fails must-have 2. How clean is it, and how many people share it?", "Shared kitchen", RentalAction.None, "", must, 0.35f);
        Hotspot(null, new Vector3(5.0f, 1.4f, 5.2f), "Storage", "Open the wardrobe. Is there room for two people's clothes, a suitcase and a vacuum?", "Storage", RentalAction.None, "", check, 0.3f);
        Hotspot(null, new Vector3(3.8f, 1.0f, 7.2f), "Beds", "Does a double bed fit with room to walk round it? Is the bedroom quiet?", "Beds", RentalAction.None, "", check, 0.35f);
        Hotspot(null, new Vector3(4.0f, 1.6f, 8.5f), "Windows", "Do they open and lock? Any drafts, condensation or broken seals?", "Windows", RentalAction.None, "", check, 0.3f);
        Hotspot(null, new Vector3(-2.5f, 1.6f, 8.5f), "View", "Towers across the street. Which way does it face for sun? Compare it with the first place.", "View", RentalAction.None, "", check, 0.35f);
        Hotspot(null, new Vector3(-5.5f, 1.6f, 4f), "Noise", "This side window looks straight down onto a main road. Imagine it at 6am with the window open.", "Noise", RentalAction.None, "", warn, 0.3f);
        Hotspot(null, new Vector3(-1.7f, 1.4f, -8.3f), "Leave - take the lift down", "Get out at the floor that matches the entrance you used.", "", RentalAction.LiftDown, "RI_Lift", new Color(1f, 0.4f, 0.3f), 0.4f);

        var intro = new GameObject("Rental Scene Intro").AddComponent<RentalSceneIntro>();
        intro.banner = "Unit {UNIT}, Level {LEVEL} - second inspection";
        intro.introTitle = "Second inspection - Unit {UNIT}";
        intro.introBody = "A different building and a different layout. The unit door is in front of you; the shared kitchen is down the corridor. This place has its own checklist. Collect every check, then take the lift and get off at the floor matching the entrance you used ({ENTRANCE}).";
        intro.checklistKeys = Unit2Checklist;
        intro.startsNewRun = false;
        intro.exitGuide = ExitGuide(null, new[] { new Vector3(0, 0, 4), new Vector3(0, 0, 0.5f), new Vector3(0, 0, -3.5f), new Vector3(0, 0, -6.2f), new Vector3(-1.4f, 0, -7.8f) });
        EditorSceneManager.SaveScene(scene, Unit2Scene);
    }

    static void HideBoard(string name)
    {
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.gameObject.name != name || t.gameObject.scene != SceneManager.GetActiveScene()) continue;
            var s = t.GetComponent<RentalSign>(); if (s != null) Object.DestroyImmediate(s);
            t.gameObject.SetActive(false);
            EditorUtility.SetDirty(t.gameObject);
            Debug.Log("Rental Sim: board '" + name + "' hidden");
            return;
        }
    }

    static void LinkBoard(string name, string template)
    {
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.gameObject.name != name || t.gameObject.scene != SceneManager.GetActiveScene()) continue;
            var s = t.GetComponent<RentalSign>();
            if (s == null) s = t.gameObject.AddComponent<RentalSign>();
            s.template = template;
            EditorUtility.SetDirty(t.gameObject);
            Debug.Log("Rental Sim: board '" + name + "' now shows " + template);
            return;
        }
        Debug.LogWarning("Rental Sim: board '" + name + "' not found");
    }

    // Flat green chevrons on the floor, each pointing to the next point, with a LIFT label at the end.
    static GameObject ExitGuide(Transform parent, Vector3[] pts)
    {
        var g = new GameObject("Exit guide (arrows to lift)");
        if (parent != null) g.transform.SetParent(parent, true);
        var mat = Mat(new Color(0.2f, 1f, 0.4f), true);
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1];
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.2f));
            Quaternion rot = Quaternion.LookRotation((b - a).normalized, Vector3.up);
            for (int k = 0; k < n; k++)
            {
                Vector3 p = Vector3.Lerp(a, b, (k + 0.5f) / n) + Vector3.up * 0.04f;
                var arrow = new GameObject("Arrow");
                arrow.transform.SetParent(g.transform, true);
                arrow.transform.SetPositionAndRotation(p, rot);
                foreach (int side in new[] { -1, 1 })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(bar.GetComponent<Collider>());
                    bar.transform.SetParent(arrow.transform, false);
                    bar.transform.localScale = new Vector3(0.08f, 0.02f, 0.45f);
                    bar.transform.localPosition = new Vector3(side * 0.13f, 0, -0.05f);
                    bar.transform.localRotation = Quaternion.Euler(0, -side * 40, 0);
                    bar.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
        }
        var end = Text("Lift label", pts[pts.Length - 1] + Vector3.up * 2.3f, 1.6f, new Vector2(1.6f, 0.5f), "TO LIFT", new Color(0.3f, 1f, 0.5f));
        end.transform.SetParent(g.transform, true);
        end.gameObject.AddComponent<RentalSign>().template = "TO LIFT";
        end.GetComponent<RentalSign>().faceCamera = true;
        return g;
    }

    [MenuItem("Rental Sim/2 Build Arrival scene")]
    public static void BuildArrival()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.2f, 0), 0);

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
        intro.introTitle = "Today's plan - memorise it";
        intro.introSeconds = 30;
        intro.nextStep = "Next: choose how you enter this building - street door (Ground) or car park (Basement)";
        intro.introBody = "You and your partner need a home with an ATTACHED BATHROOM and its own KITCHEN. You have two inspections today, each open for 15 minutes only.\n\n1) NOW - this building: Unit {UNIT}, Level {LEVEL}. Enter by the street door (Ground) or the car park (Basement), and remember which.\n\n2) NEXT - No. {STREET} Anzac St, use the {ENTRANCE} entrance: Unit {UNIT2}, Level {LEVEL2}.\n\nThis plan will not be shown again.";
        intro.startsNewRun = true;
        intro.windowSeconds = 240;
        intro.showPlanAtStart = false;

        Hotspot(null, new Vector3(-4, 1.3f, 11.4f), "Street entrance - Ground floor", "You walk in from the street. Remember: you came in at GROUND.", "", RentalAction.EnterFromGround, "RI_Lift", new Color(0.2f, 0.7f, 1f));
        Hotspot(null, new Vector3(4, 1.3f, 11.4f), "Car park entrance - Basement", "You drive in and park. Remember: you came in at BASEMENT.", "", RentalAction.EnterFromBasement, "RI_Lift", new Color(1f, 0.6f, 0.2f));

        EditorSceneManager.SaveScene(scene, ArrivalScene);
    }

    [MenuItem("Rental Sim/3 Build Lift scene")]
    public static void BuildLift()
    {
        var scene = NewScene();
        Player(new Vector3(0, 0.2f, -0.9f), 0);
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

    static void Player(Vector3 pos) { Player(pos, 0); }

    // yaw 0 = looking along +Z. The EZPZ prefab is saved facing backwards (180), so always set it.
    static GameObject Player(Vector3 pos, float yaw)
    {
        var pp = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (pp == null) { Debug.LogError("Rental Sim: player prefab not found at " + PlayerPrefab); return null; }
        var p = (GameObject)PrefabUtility.InstantiatePrefab(pp);
        p.transform.position = pos;
        p.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return p;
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

    static RentalHotspot Hotspot(Transform parent, Vector3 pos, string title, string body, string key, RentalAction action, string scene, Color c)
    { return Hotspot(parent, pos, title, body, key, action, scene, c, 0.45f); }

    static RentalHotspot Hotspot(Transform parent, Vector3 pos, string title, string body, string key, RentalAction action, string scene, Color c, float size)
    {
        var holder = new GameObject("Hotspot - " + title);
        if (parent != null) holder.transform.SetParent(parent, true);
        holder.transform.position = pos;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Click Target";
        cube.transform.SetParent(holder.transform, false);
        cube.transform.localScale = Vector3.one * size;
        cube.transform.localRotation = Quaternion.Euler(0, 45, 0);
        cube.GetComponent<Renderer>().sharedMaterial = Mat(c, true);
        var ig = cube.AddComponent<InteractableGeneral>();
        ig.hoverText = "Click: " + title;
        ig.customTouchDistance = 5;
        var h = cube.AddComponent<RentalHotspot>();
        h.title = title; h.body = body; h.checklistKey = key; h.action = action; h.sceneToLoad = scene;

        var t = Text("Label", Vector3.zero, size < 0.4f ? 1.1f : 1.6f, new Vector2(1.4f, 0.6f), title, Color.white);
        t.transform.SetParent(holder.transform, false);
        t.transform.localPosition = new Vector3(0, size * 0.5f + 0.3f, 0);
        h.label = t;
        var s = t.gameObject.AddComponent<RentalSign>();
        s.template = title; s.faceCamera = true;
        return h;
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
