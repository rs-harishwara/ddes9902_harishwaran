// Dev only: plays the whole sim automatically in the editor and writes what happened to Builds/autoplay.txt.
// Start it with Rental Sim > Dev - Autoplay full run. Does nothing in the web build.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RentalAutoplay : MonoBehaviour
{
    StringBuilder log = new StringBuilder();
    int fails = 0;
    static string OutPath { get { return Path.Combine(Application.dataPath, "../Builds/autoplay.txt"); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!UnityEditor.EditorPrefs.GetBool("RentalAutoplay", false)) return;
        UnityEditor.EditorPrefs.SetBool("RentalAutoplay", false);
        var go = new GameObject("Rental Autoplay");
        DontDestroyOnLoad(go);
        go.AddComponent<RentalAutoplay>();
    }

    void Check(bool ok, string what) { log.AppendLine((ok ? "PASS  " : "FAIL  ") + what); if (!ok) fails++; Flush(); }
    void Note(string what) { log.AppendLine("      " + what); Flush(); }
    void Flush() { try { File.WriteAllText(OutPath, log.ToString()); } catch { } }

    IEnumerator WaitScene(string name)
    {
        float t = 0;
        while (SceneManager.GetActiveScene().name != name && t < 10) { t += Time.unscaledDeltaTime; yield return null; }
        Check(SceneManager.GetActiveScene().name == name, "reached scene " + name);
        yield return new WaitForSecondsRealtime(1.0f);
    }

    RentalHotspot Hot(System.Func<RentalHotspot, bool> f)
    {
        foreach (var h in FindObjectsByType<RentalHotspot>(FindObjectsSortMode.None)) if (h.isActiveAndEnabled && f(h)) return h;
        return null;
    }

    IEnumerator Click(RentalHotspot h) { h.Click(); yield return new WaitForSecondsRealtime(0.4f); }

    IEnumerator Press(string label)
    {
        LiftButton b = null;
        foreach (var x in FindObjectsByType<LiftButton>(FindObjectsSortMode.None)) if (x.floorLabel == label) b = x;
        Check(b != null, "lift has a button " + label);
        if (b != null) b.Press();
        yield return new WaitForSecondsRealtime(0.5f);
    }

    void CheckMarkersClear()
    {
        foreach (var h in FindObjectsByType<RentalHotspot>(FindObjectsSortMode.None))
        {
            if (!h.isActiveAndEnabled) continue;
            var col = h.GetComponent<Collider>();
            var hits = Physics.OverlapBox(col.bounds.center, col.bounds.extents * 0.8f);
            var blockers = new List<string>();
            foreach (var c in hits)
            {
                if (c == col || c.GetComponent<RentalHotspot>() != null || c.GetComponent<LiftButton>() != null) continue;
                if (c.GetComponentInParent<CharacterController>() != null) continue;
                if (c.isTrigger) continue;
                blockers.Add(c.name);
            }
            Check(blockers.Count == 0, "marker '" + h.title + "' is not buried" + (blockers.Count > 0 ? " (inside: " + string.Join(", ", blockers) + ")" : ""));
        }
    }

    IEnumerator CollectHouse(int house)
    {
        var keys = RentalHUD.I.checklistKeys;
        Check(keys.Length > 0, "house " + house + " has a checklist (" + keys.Length + " items: " + string.Join(", ", keys) + ")");
        Check(RentalState.checklistTotal == keys.Length, "checklist total is " + keys.Length);
        CheckMarkersClear();
        var intro = FindFirstObjectByType<RentalSceneIntro>();
        Check(intro != null && intro.exitGuide != null && !intro.exitGuide.activeSelf, "exit arrows hidden at the start");

        // Try to leave early: should warn, not leave
        var leave = Hot(h => h.action == RentalAction.LiftDown);
        Check(leave != null, "house " + house + " has a lift marker");
        string scene = SceneManager.GetActiveScene().name;
        yield return Click(leave);
        yield return new WaitForSecondsRealtime(0.5f);
        Check(SceneManager.GetActiveScene().name == scene, "leaving with checks missing warns instead of leaving");

        foreach (var k in keys)
        {
            var h = Hot(x => x.checklistKey == k);
            Check(h != null, "marker exists for '" + k + "'");
            if (h != null) yield return Click(h);
        }
        Check(RentalHUD.I.AllDone(), "all " + keys.Length + " checks collected");
        yield return new WaitForSecondsRealtime(0.3f);
        Check(intro.exitGuide.activeSelf, "exit arrows appear once all checks are done");
        Check(RentalState.attended, "agent sign-in recorded");
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Click(leave);
    }

    IEnumerator Start()
    {
        log.AppendLine("Autoplay " + System.DateTime.Now);
        yield return WaitScene("RI_Arrival");
        int l1 = RentalState.targetLevel; string u1 = RentalState.unit;
        Note("Plan: " + RentalState.PlanText().Replace("\n", " | "));
        var sign = FindFirstObjectByType<RentalSign>();
        yield return new WaitForSecondsRealtime(0.5f);
        var signTmp = GameObject.Find("Inspection Sign Text").GetComponent<TMPro.TextMeshPro>();
        Check(signTmp.text.Contains("Unit " + u1) && signTmp.text.Contains("Level " + l1), "street sign shows Unit " + u1 + ", Level " + l1);
        Check(RentalState.PlanIsFree(), "plan is free on the first street");
        CheckMarkersClear();

        // Enter by car park
        yield return Click(Hot(h => h.action == RentalAction.EnterFromBasement));
        yield return WaitScene("RI_Lift");
        Check(RentalState.entryFloor == "B", "entry floor recorded as B");
        float t0 = RentalState.secondsLeft;
        string wrong = l1 == 6 ? "5" : (l1 + 1).ToString();
        yield return Press(wrong);
        Check(RentalState.wrongFloorsUp == 1 && t0 - RentalState.secondsLeft >= 29, "wrong level " + wrong + " costs 30s");
        yield return Press(l1.ToString());
        yield return WaitScene("RentalInspection");
        Check(RentalState.unit == u1 && RentalState.runIndex == 1, "inside house 1, Unit " + u1);
        yield return new WaitForSecondsRealtime(0.4f);
        Check(GameObject.Find("home sign 3 (7)") == null && GameObject.Find("home sign 3 (6)") == null, "door numbers 15 and 17 are removed");
        foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
        {
            if (t.gameObject.name == "home sign 3 (9)") Check(t.text.Contains("Unit " + u1 + ", Level " + l1), "'Building to inspect' board shows Unit " + u1 + ", Level " + l1);
        }
        yield return CollectHouse(1);

        yield return WaitScene("RI_Lift");
        Check(RentalState.liftMode == LiftMode.Down, "lift going down");
        yield return Press("G");
        Check(RentalState.wrongFloorsDown == 1, "wrong exit G (came by car park) is caught");
        yield return Press("B");
        yield return WaitScene("RI_Street2");
        Check(RentalState.runIndex == 2, "now on inspection 2");
        Check(RentalState.run1Summary.Contains("/" + 10), "inspection 1 summary: " + RentalState.run1Summary);
        Check(!RentalState.PlanIsFree(), "plan costs time on the second street");
        CheckMarkersClear();
        int n = RentalState.streetNumber; string ent = RentalState.requiredEntrance;
        int wrongN = n == 19 ? 23 : 19;
        t0 = RentalState.secondsLeft;
        yield return Click(Hot(h => h.action == RentalAction.TryEntrance && h.buildingNumber == wrongN && h.entranceName == ent));
        Check(SceneManager.GetActiveScene().name == "RI_Street2" && t0 - RentalState.secondsLeft >= 29, "wrong building No. " + wrongN + " is caught and costs 30s");
        string wrongE = ent == "Lobby A" ? "Lobby B" : "Lobby A";
        yield return Click(Hot(h => h.action == RentalAction.TryEntrance && h.buildingNumber == n && h.entranceName == wrongE));
        Check(SceneManager.GetActiveScene().name == "RI_Street2", "right building, wrong entrance (" + wrongE + ") is caught");
        yield return Click(Hot(h => h.action == RentalAction.TryEntrance && h.buildingNumber == n && h.entranceName == ent));
        yield return WaitScene("RI_Lift");
        string exit2 = ent == "Car park" ? "B" : "G";
        Check(RentalState.entryFloor == exit2, "entering by " + ent + " records exit floor " + exit2);
        Check(RentalState.targetLevel == RentalState.level2, "lift target is plan level " + RentalState.level2);
        yield return Press(RentalState.level2.ToString());
        yield return WaitScene("RI_Unit2");
        var door = GameObject.Find("Unit door sign").GetComponent<TMPro.TextMeshPro>();
        Check(door.text.Contains(RentalState.unit2), "unit 2 door sign shows Unit " + RentalState.unit2 + " (plan line 2)");
        yield return CollectHouse(2);

        yield return WaitScene("RI_Lift");
        string s1 = RentalState.run1Summary, s2 = RentalState.Summary();
        string learn = RentalState.Learnings();
        Note("Learnings:\n" + learn);
        Check(learn.Contains("1 wrong building(s), 1 wrong entrance(s)"), "learnings count the wrong building and wrong entrance");
        Check(learn.Contains("Exits: 1 wrong exit floor"), "learnings count the wrong exit floor");
        Check(learn.Contains("Levels: 1 wrong level"), "learnings count the wrong level");
        Check(learn.Contains("house 1 all checked; house 2 all checked"), "learnings list checks for each house");
        Check(learn.Contains("Apply for house 1"), "learnings give the house decision");
        yield return Press(exit2);
        Check(RentalState.finished, "finished flag set after exiting building 2 at " + exit2);
        yield return WaitScene("RI_Arrival");
        Note("End summary - Inspection 1: " + s1);
        Note("End summary - Inspection 2: " + s2);
        Check(s1.Contains("10/10") && s2.Contains("9/9"), "end summary shows 10/10 and 9/9");
        Check(RentalState.targetLevel > 0 && RentalState.runIndex == 1, "a new inspection is dealt for the next round");
        log.AppendLine(fails == 0 ? "\nALL AUTOPLAY CHECKS PASSED" : "\n" + fails + " FAILURES");
        Flush();
        UnityEditor.EditorApplication.isPlaying = false;
    }
}
#endif
