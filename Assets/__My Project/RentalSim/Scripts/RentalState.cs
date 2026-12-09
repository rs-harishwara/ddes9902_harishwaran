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
                .Replace("{ENTRANCE}", requiredEntrance);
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
