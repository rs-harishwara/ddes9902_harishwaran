// Rental Inspection Sim - on-screen banner, timer, checklist and message panel. Creates itself.
using UnityEngine;

public class RentalHUD : MonoBehaviour
{
    static RentalHUD inst;
    public static RentalHUD I
    {
        get
        {
            if (inst == null)
            {
                var go = new GameObject("Rental HUD (auto)");
                inst = go.AddComponent<RentalHUD>();
                DontDestroyOnLoad(go);
            }
            return inst;
        }
    }

    public string banner = "";
    public string[] checklistKeys = new string[0];
    [Tooltip("Shown under the banner the whole time. Inside a house it is worked out from the checklist.")]
    public string nextStep = "";
    bool announcedDone = false;

    public void SetChecklist(string[] keys)
    {
        checklistKeys = keys ?? new string[0];
        // Only a house sets the total; the lift and streets clear the list but keep the house's total for the summary.
        if (checklistKeys.Length > 0) RentalState.checklistTotal = checklistKeys.Length;
        announcedDone = false;
    }

    int DoneCount()
    {
        int n = 0;
        foreach (var k in checklistKeys) if (RentalState.inspected.Contains(k)) n++;
        return n;
    }

    string CurrentStep()
    {
        if (checklistKeys != null && checklistKeys.Length > 0)
        {
            int d = DoneCount();
            if (d < checklistKeys.Length) return "Next: find the glowing markers and collect your checks (" + d + "/" + checklistKeys.Length + ")";
            return RentalState.runIndex == 1
                ? "Next: all checks done - leave by the red lift marker outside the door for inspection 2"
                : "Next: all checks done - leave by the red lift marker outside the door to finish";
        }
        return RentalState.Fill(nextStep);
    }
    string msgTitle = "", msgBody = "";
    float msgUntil = 0;
    float planUntil = 0;
    bool raised = false;
    float raiseUntil = 0;   // a new message lifts the phone only briefly
    const float RaiseSeconds = 4f;

    // ---- In-world phone (diegetic UI): a 3D phone held in front of the player's camera ----
    Transform phone;
    TMPro.TextMeshPro screen;
    Camera phoneCam;
    static readonly Vector3 LoweredPos = new Vector3(0.2f, -0.24f, 0.55f);
    static readonly Vector3 RaisedPos = new Vector3(0f, -0.03f, 0.5f);

    public bool AllDone() { return checklistKeys != null && checklistKeys.Length > 0 && DoneCount() == checklistKeys.Length; }

    // Keeps the phone up until the player presses Q (used for the end-of-sim learnings).
    public void ShowPinned(string t, string b)
    {
        Show(t, b, 600);
        raised = true;
    }

    public void Show(string t, string b, float seconds = 9)
    {
        msgTitle = RentalState.Fill(t); msgBody = RentalState.Fill(b);
        msgUntil = Time.unscaledTime + seconds;
        raiseUntil = Time.unscaledTime + Mathf.Min(seconds, RaiseSeconds);
    }

    // Shows today's plan on the phone. After the player has entered the first building it costs time.
    public void ShowPlan(bool free)
    {
        if (!free && RentalState.timerRunning && !RentalState.windowClosed)
        {
            RentalState.secondsLeft = Mathf.Max(0, RentalState.secondsLeft - 20);
            RentalState.Log("plan_recheck", "-20s");
        }
        planUntil = Time.unscaledTime + 8;
        if (!free) RentalState.planChecks++;
        raiseUntil = Time.unscaledTime + 6f;
    }

    void Update()
    {
        if (!announcedDone && AllDone())
        {
            announcedDone = true;
            RentalState.Log("checklist_complete", RentalState.runIndex.ToString());
            Show("Inspection " + RentalState.runIndex + " checked", RentalState.runIndex == 1
                ? "You collected every check. Follow the green arrows out of the front door to the red lift marker. Your second inspection is the one from this morning's plan - do you still remember the address, entrance and level?"
                : "You collected every check. Follow the green arrows to the red lift marker and get off at the floor matching the entrance you used.", 12);
        }
        if (RentalState.timerRunning && !RentalState.windowClosed)
        {
            RentalState.secondsLeft -= Time.deltaTime;
            if (RentalState.secondsLeft <= 0)
            {
                RentalState.secondsLeft = 0;
                RentalState.windowClosed = true;
                RentalState.Log("window_closed", "ran out of time");
                Show("Inspection closed", "The 15 minute open time is over and the agent has locked up. If you were not inside in time you have missed this place and must wait for the next open slot.", 15);
            }
        }

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.qKey.wasPressedThisFrame) { raised = !raised; raiseUntil = 0; if (!raised) { msgUntil = 0; planUntil = 0; } }
            // Start walking and the phone drops out of the way (unless you raised it with Q)
            if (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed) raiseUntil = 0;
            if (kb.pKey.wasPressedThisFrame) ShowPlan(RentalState.PlanIsFree());
        }
        UpdatePhone();
    }

    void BuildPhone(Camera cam)
    {
        phoneCam = cam;
        var root = new GameObject("Phone (held)");
        root.layer = 2; // Ignore Raycast, so the phone never blocks clicks
        phone = root.transform;
        phone.SetParent(cam.transform, false);
        phone.localPosition = LoweredPos;
        phone.localRotation = Quaternion.Euler(-8, 0, 0);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(body.GetComponent<Collider>());
        body.layer = 2;
        body.transform.SetParent(phone, false);
        body.transform.localScale = new Vector3(0.21f, 0.38f, 0.014f);
        body.GetComponent<Renderer>().material.color = new Color(0.05f, 0.05f, 0.07f);

        var scr = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(scr.GetComponent<Collider>());
        scr.layer = 2;
        scr.transform.SetParent(phone, false);
        scr.transform.localPosition = new Vector3(0, 0, -0.0075f);
        scr.transform.localScale = new Vector3(0.195f, 0.355f, 0.001f);
        scr.GetComponent<Renderer>().material.color = new Color(0.1f, 0.13f, 0.2f);

        var t = new GameObject("Screen text");
        t.layer = 2;
        t.transform.SetParent(phone, false);
        t.transform.localPosition = new Vector3(0, 0, -0.009f);
        screen = t.AddComponent<TMPro.TextMeshPro>();
        screen.rectTransform.sizeDelta = new Vector2(0.18f, 0.34f);
        screen.enableAutoSizing = true;
        screen.fontSizeMin = 0.05f; screen.fontSizeMax = 0.16f;
        screen.alignment = TMPro.TextAlignmentOptions.TopLeft;
        screen.textWrappingMode = TMPro.TextWrappingModes.Normal;
        screen.color = Color.white;
    }

    void UpdatePhone()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (phone == null || phoneCam != cam) { if (phone != null) Destroy(phone.gameObject); BuildPhone(cam); }

        bool showMsg = Time.unscaledTime < msgUntil;
        bool showPlan = Time.unscaledTime < planUntil;
        bool up = raised || Time.unscaledTime < raiseUntil;
        phone.localPosition = Vector3.Lerp(phone.localPosition, up ? RaisedPos : LoweredPos, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
        screen.text = ScreenText(showMsg, showPlan);
    }

    string ScreenText(bool showMsg, bool showPlan)
    {
        var sb = new System.Text.StringBuilder();
        if (RentalState.timerRunning)
        {
            int sec = Mathf.CeilToInt(RentalState.secondsLeft);
            string col = RentalState.windowClosed ? "#FF5555" : (sec < 60 ? "#FFD84D" : "#9CFF9C");
            sb.Append("<color=" + col + "><b>" + (RentalState.windowClosed ? "INSPECTION CLOSED" : "Open for " + (sec / 60) + ":" + (sec % 60).ToString("00")) + "</b></color>\n");
        }
        if (!string.IsNullOrEmpty(banner)) sb.Append("<size=80%>" + RentalState.Fill(banner) + "</size>\n");
        sb.Append("<size=75%><color=#FFD27A>" + CurrentStep() + "</color></size>\n\n");

        if (showPlan)
        {
            sb.Append("<b>TODAY'S PLAN</b>\n<size=85%>" + RentalState.PlanText() + "</size>");
        }
        else if (showMsg)
        {
            sb.Append("<b>" + msgTitle + "</b>\n<size=85%>" + msgBody + "</size>");
        }
        else if (checklistKeys != null && checklistKeys.Length > 0)
        {
            sb.Append("<b>House " + RentalState.runIndex + " checklist</b>\n<size=85%>");
            foreach (var k in checklistKeys)
                sb.Append(RentalState.inspected.Contains(k) ? "<color=#7CFC7C>[x] " + k + "</color>\n" : "[  ] " + k + "\n");
            sb.Append("</size>");
        }
        sb.Append("\n<size=60%><color=#AAAAAA>Q phone up/down   P plan" + (RentalState.PlanIsFree() ? "" : " (-20s)") + "</color></size>");
        return sb.ToString();
    }
}
