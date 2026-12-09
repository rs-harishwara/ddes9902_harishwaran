// Rental Inspection Sim - shared state that survives scene loads.
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum LiftMode { Up, Down }

public static class RentalState
{
    public static int targetLevel = 0;          // level the inspection is on
    public static string unit = "";
    public static string entryFloor = "";       // "G" or "B" - where the player came in
    public static LiftMode liftMode = LiftMode.Up;
    public static float secondsLeft = 0;
    public static bool timerRunning = false;
    public static bool windowClosed = false;
    public static int wrongFloorsUp = 0;
    public static int wrongFloorsDown = 0;
    public static bool attended = false;
    public static bool finished = false;
    public static HashSet<string> inspected = new HashSet<string>();
    public static int runIndex = 1;                 // 1 = first building, 2 = second building
    public static int streetNumber = 0;            // second listing: building number
    public static string requiredEntrance = "";    // second listing: "Lobby A", "Lobby B" or "Car park"
    public static string run1Summary = "";
    public static int level2 = 0;      // second inspection, planned at the start
    public static string unit2 = "";
    public static int checklistTotal = 0;
    // ---- What happened, for the end-of-sim learnings ----
    public static int wrongBuilding = 0, wrongEntrance = 0, planChecks = 0;
    public static int run1WrongUp = 0, run1WrongDown = 0;
    public static string run1Entry = "", run2Entrance = "";
    public static List<string> lastHouseMissing = new List<string>();
    public static List<string> run1Missing = new List<string>();
    public static bool run1Closed = false;
    public static int planLevel1 = 0;      // first inspection, kept for the plan after run 2 starts
    public static string planUnit1 = "";
    public static readonly int[] StreetNumbers = { 19, 23, 27 };
    public static readonly string[] Entrances = { "Lobby A", "Lobby B", "Car park" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { targetLevel = 0; unit = ""; entryFloor = ""; liftMode = LiftMode.Up; secondsLeft = 0; timerRunning = false; windowClosed = false; wrongFloorsUp = 0; wrongFloorsDown = 0; attended = false; finished = false; inspected = new HashSet<string>(); runIndex = 1; streetNumber = 0; requiredEntrance = ""; run1Summary = ""; }

    public static void NewRun(float windowSeconds)
    {
#if UNITY_EDITOR
        int pr = UnityEditor.EditorPrefs.GetInt("RentalPreviewRun", 0);
        UnityEditor.EditorPrefs.SetInt("RentalPreviewRun", 0);
#endif
        targetLevel = Random.Range(2, 7);
        unit = targetLevel + ".0" + Random.Range(1, 5);
        entryFloor = "";
        liftMode = LiftMode.Up;
        secondsLeft = windowSeconds;
        timerRunning = windowSeconds > 0;
        windowClosed = false;
        wrongFloorsUp = 0; wrongFloorsDown = 0;
        attended = false; finished = false;
        inspected.Clear();
        runIndex = 1; run1Summary = "";
        wrongBuilding = 0; wrongEntrance = 0; planChecks = 0; run1WrongUp = 0; run1WrongDown = 0;
        run1Entry = ""; run2Entrance = ""; lastHouseMissing.Clear(); run1Missing.Clear(); run1Closed = false;
        do { level2 = Random.Range(2, 7); } while (level2 == targetLevel);
        unit2 = level2 + ".0" + Random.Range(1, 5);
        streetNumber = StreetNumbers[Random.Range(0, StreetNumbers.Length)];
        requiredEntrance = Entrances[Random.Range(0, Entrances.Length)];
#if UNITY_EDITOR
        if (pr == 2) { runIndex = 2; targetLevel = level2; unit = unit2; }
#endif
    }

    public static string Summary()
    {
        return "Wrong floors up: " + wrongFloorsUp + "   down: " + wrongFloorsDown +
               "   Checks: " + inspected.Count + "/" + checklistTotal + "   Signed in: " + (attended ? "yes" : "NO") +
               "   Time left: " + Mathf.CeilToInt(secondsLeft) + "s";
    }

    // Called when the player gets out of the first building correctly.
    public static void StartSecondListing(float windowSeconds)
    {
        run1Summary = Summary();
        planLevel1 = targetLevel; planUnit1 = unit;
        run1WrongUp = wrongFloorsUp; run1WrongDown = wrongFloorsDown; run1Entry = entryFloor;
        run1Missing = new List<string>(lastHouseMissing); run1Closed = windowClosed;
        Log("run1_complete", run1Summary);
        runIndex = 2;
        targetLevel = level2;
        unit = unit2;
        entryFloor = "";
        liftMode = LiftMode.Up;
        secondsLeft = windowSeconds; timerRunning = windowSeconds > 0; windowClosed = false;
        wrongFloorsUp = 0; wrongFloorsDown = 0; attended = false; finished = false;
        inspected.Clear();
    }

    public static string Fill(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("{LEVEL}", targetLevel.ToString())
                .Replace("{UNIT}", unit)
                .Replace("{ENTRY}", EntryName(entryFloor))
                .Replace("{UNIT2}", unit2)
                .Replace("{LEVEL2}", level2.ToString())
                .Replace("{STREET}", streetNumber.ToString())
                .Replace("{ENTRANCE}", requiredEntrance)
                .Replace("{NEIGHBOUR}", Neighbour());
    }

    // The plan can be read for free only on the first street, before entering building 1.
    public static bool PlanIsFree() { return runIndex == 1 && string.IsNullOrEmpty(entryFloor); }

    public static string PlanText()
    {
        int l1 = runIndex == 1 ? targetLevel : planLevel1;
        string u1 = runIndex == 1 ? unit : planUnit1;
        return "1) This building: Unit " + u1 + ", Level " + l1 + ". Enter by street door (G) or car park (B) - remember which.\n" +
               "2) No. " + streetNumber + " Anzac St, " + requiredEntrance + " entrance: Unit " + unit2 + ", Level " + level2 + ".\n" +
               "Must-haves: attached bathroom + own kitchen.";
    }

    // The other unit on the same floor (house 2 next door), so its door board never clashes with the plan.
    public static string Neighbour()
    {
        int dot = unit.LastIndexOf('.');
        int n = 1; if (dot >= 0) int.TryParse(unit.Substring(dot + 1), out n);
        return targetLevel + ".0" + (n % 4 + 1);
    }

    // Compiles what the player learned from how they actually played both inspections.
    public static string Learnings()
    {
        var L = new List<string>();
        // Entrances and exit floors
        if (run1WrongDown == 0 && wrongFloorsDown == 0)
            L.Add("Exits: you left both buildings by the floor you came in on. Habit to keep: note your entry floor the moment you walk in.");
        else
            L.Add("Exits: " + (run1WrongDown + wrongFloorsDown) + " wrong exit floor(s). Lifts stop at G and B - say your entry floor out loud as you enter (" + EntryName(run1Entry) + " in building 1, " + EntryName(entryFloor) + " in building 2).");
        if (wrongBuilding + wrongEntrance == 0)
            L.Add("Entrances: you matched the right building and the " + run2Entrance + " entrance first time.");
        else
            L.Add("Entrances: " + wrongBuilding + " wrong building(s), " + wrongEntrance + " wrong entrance(s). Big blocks have several lobbies - only one lift reaches your unit, so write the entrance down with the address.");
        // Levels
        int up = run1WrongUp + wrongFloorsUp;
        L.Add(up == 0 ? "Levels: you remembered both levels." : "Levels: " + up + " wrong level(s) in the lift. Keep the level with the unit number - Unit 4.02 is on Level 4.");
        // Plan
        L.Add(planChecks == 0 ? "Plan: you worked from memory all day." : "Plan: you rechecked the plan " + planChecks + " time(s) (-20s each). In real life, screenshot the listing before you leave home.");
        // Checks
        string m1 = run1Missing.Count == 0 ? "all checked" : "missed " + string.Join(", ", run1Missing);
        string m2 = lastHouseMissing.Count == 0 ? "all checked" : "missed " + string.Join(", ", lastHouseMissing);
        L.Add("Checks: house 1 " + m1 + "; house 2 " + m2 + ".");
        // Time
        if (run1Closed || windowClosed) L.Add("Time: an inspection closed on you. Real open homes run 10-15 minutes - arrive early.");
        // Decision
        L.Add("Decision: house 1 has an attached bathroom and its own kitchen. House 2 fails both (bathroom off the living room, shared kitchen). Apply for house 1.");
        return "- " + string.Join("\n- ", L);
    }

    public static string EntryName(string f)
    {
        if (f == "G") return "Ground (street door)";
        if (f == "B") return "Basement (car park)";
        return "not chosen";
    }

    public static string LogPath { get { return Path.Combine(Application.persistentDataPath, "rental_sim_log.csv"); } }

    // One line per event, so each 5 minute user test leaves data behind.
    public static void Log(string evt, string detail)
    {
        try
        {
            bool isNew = !File.Exists(LogPath);
            using (var w = new StreamWriter(LogPath, true))
            {
                if (isNew) w.WriteLine("time,event,detail,unit,level,entry,secondsLeft,wrongUp,wrongDown,inspectedCount");
                w.WriteLine(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "," + evt + "," + detail.Replace(",", ";") + "," + unit + "," + targetLevel + "," + entryFloor + "," + Mathf.RoundToInt(secondsLeft) + "," + wrongFloorsUp + "," + wrongFloorsDown + "," + inspected.Count);
            }
        }
        catch (System.Exception e) { Debug.LogWarning("RentalState log failed: " + e.Message); }
    }
}
