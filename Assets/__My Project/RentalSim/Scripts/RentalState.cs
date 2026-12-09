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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { targetLevel = 0; unit = ""; entryFloor = ""; liftMode = LiftMode.Up; secondsLeft = 0; timerRunning = false; windowClosed = false; wrongFloorsUp = 0; wrongFloorsDown = 0; attended = false; finished = false; inspected = new HashSet<string>(); }

    public static void NewRun(float windowSeconds)
    {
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
    }

    public static string Fill(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("{LEVEL}", targetLevel.ToString())
                .Replace("{UNIT}", unit)
                .Replace("{ENTRY}", EntryName(entryFloor));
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
