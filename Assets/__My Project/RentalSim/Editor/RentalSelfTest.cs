// Dev: checks that the plan on the phone, the signs and the lift all use the same numbers.
// Rental Sim > Dev - Self-test info consistency. Results go to Builds/selftest.txt
using System.IO;
using System.Text;
using UnityEditor;

public static class RentalSelfTest
{
    [MenuItem("Rental Sim/Dev - Self-test info consistency")]
    public static void Run()
    {
        var sb = new StringBuilder(); int fails = 0;
        void Check(bool ok, string what) { sb.AppendLine((ok ? "PASS " : "FAIL ") + what); if (!ok) fails++; }

        for (int trial = 0; trial < 50; trial++)
        {
            EditorPrefs.SetInt("RentalPreviewRun", 0);
            RentalState.NewRun(240);
            int l1 = RentalState.targetLevel; string u1 = RentalState.unit;
            string plan = RentalState.PlanText();
            bool t = trial == 0;
            if (t) sb.AppendLine("Plan: " + plan.Replace("\n", " | "));
            Check(plan.Contains("Unit " + u1 + ", Level " + l1), "plan line 1 matches the sign (Unit " + u1 + ", Level " + l1 + ")");
            Check(RentalState.Fill("Unit {UNIT}  -  Level {LEVEL}") == "Unit " + u1 + "  -  Level " + l1, "street sign text uses the same unit/level");
            Check(u1.StartsWith(l1 + "."), "unit number starts with its level (" + u1 + ")");
            Check(l1 >= 1 && l1 <= 6, "level 1 has a lift button (" + l1 + ")");
            Check(RentalState.level2 >= 1 && RentalState.level2 <= 6 && RentalState.level2 != l1, "level 2 has a lift button and differs from level 1");
            Check(System.Array.IndexOf(RentalState.StreetNumbers, RentalState.streetNumber) >= 0, "plan street number is one of the buildings (" + RentalState.streetNumber + ")");
            Check(System.Array.IndexOf(RentalState.Entrances, RentalState.requiredEntrance) >= 0, "plan entrance is one of the doors (" + RentalState.requiredEntrance + ")");
            Check(plan.Contains("No. " + RentalState.streetNumber + " Anzac St, " + RentalState.requiredEntrance + " entrance: Unit " + RentalState.unit2 + ", Level " + RentalState.level2), "plan line 2 matches street 2 + lift");
            Check(RentalState.PlanIsFree(), "plan is free before entering building 1");

            // Enter building 1 by car park, finish house 1 with 10 checks
            RentalState.entryFloor = "B";
            Check(!RentalState.PlanIsFree(), "plan costs time after entering building 1");
            RentalState.checklistTotal = 10; for (int i = 0; i < 7; i++) RentalState.inspected.Add("k" + i);
            RentalState.StartSecondListing(240);
            Check(RentalState.run1Summary.Contains("7/10"), "inspection 1 summary keeps its own total (" + RentalState.run1Summary + ")");
            Check(RentalState.targetLevel == RentalState.level2 && RentalState.unit == RentalState.unit2, "lift target for inspection 2 equals plan line 2");
            Check(!RentalState.PlanIsFree(), "plan costs time on the second street");
            Check(RentalState.PlanText().Contains("Unit " + u1 + ", Level " + l1), "plan line 1 still shows inspection 1 after it is done");
            Check(RentalState.Fill("Unit {UNIT}") == "Unit " + RentalState.unit2, "unit 2 door sign matches plan line 2");
            Check(RentalState.inspected.Count == 0 && RentalState.entryFloor == "", "inspection 2 starts with an empty checklist and no entry floor");
            // Entrance -> exit floor mapping used by the lift
            foreach (var e in RentalState.Entrances)
            {
                string exit = e == "Car park" ? "B" : "G";
                if (t) Check(exit == "B" ? e == "Car park" : e.StartsWith("Lobby"), "entrance " + e + " exits at " + exit);
            }
            if (t) sb.AppendLine("---- first trial above, remaining trials only report failures ----");
            if (!t) { var lines = sb.ToString().Split('\n'); }
        }
        // Keep the report readable: first trial in full, then only failures.
        var all = sb.ToString().Split('\n');
        var outp = new StringBuilder(); bool pastFirst = false;
        foreach (var line in all) { if (line.StartsWith("----")) { pastFirst = true; outp.AppendLine(line); continue; } if (!pastFirst || line.StartsWith("FAIL")) outp.AppendLine(line); }
        outp.AppendLine(fails == 0 ? "ALL CHECKS PASSED (50 random runs)" : fails + " FAILURES");
        Directory.CreateDirectory("Builds");
        File.WriteAllText("Builds/selftest.txt", outp.ToString());
        RentalState.NewRun(240);
    }
}

public static class RentalAutoplayMenu
{
    [MenuItem("Rental Sim/Dev - Autoplay full run")]
    public static void Go()
    {
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
        EditorPrefs.SetBool("RentalAutoplay", true);
        EditorPrefs.SetBool("RentalPlayFromStreet", true);
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/__My Project/RentalSim/Scenes/RI_Arrival.unity");
        EditorApplication.isPlaying = true;
    }
}
