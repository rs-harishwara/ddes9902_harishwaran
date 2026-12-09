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
    string msgTitle = "", msgBody = "";
    float msgUntil = 0;
    GUIStyle box, title, body, small;

    public void Show(string t, string b, float seconds = 9)
    {
        msgTitle = RentalState.Fill(t); msgBody = RentalState.Fill(b);
        msgUntil = Time.unscaledTime + seconds;
    }

    void Update()
    {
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
    }

    void Styles()
    {
        if (box != null) return;
        var tex = new Texture2D(1, 1); tex.SetPixel(0, 0, new Color(0, 0, 0, 0.78f)); tex.Apply();
        box = new GUIStyle(GUI.skin.box); box.normal.background = tex;
        title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = true };
        title.normal.textColor = Color.white;
        body = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
        body.normal.textColor = Color.white;
        small = new GUIStyle(body) { fontSize = 17 };
    }

    void OnGUI()
    {
        Styles();
        float s = Screen.height / 720f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float w = Screen.width / s;

        if (!string.IsNullOrEmpty(banner))
        {
            GUI.Box(new Rect(10, 10, 560, 44), GUIContent.none, box);
            GUI.Label(new Rect(20, 16, 540, 34), RentalState.Fill(banner), small);
        }

        if (RentalState.timerRunning)
        {
            int sec = Mathf.CeilToInt(RentalState.secondsLeft);
            GUI.Box(new Rect(w - 250, 10, 240, 44), GUIContent.none, box);
            var c = small.normal.textColor;
            small.normal.textColor = RentalState.windowClosed ? Color.red : (sec < 30 ? Color.yellow : Color.white);
            GUI.Label(new Rect(w - 240, 16, 230, 34), RentalState.windowClosed ? "Inspection CLOSED" : "Open for " + (sec / 60) + ":" + (sec % 60).ToString("00"), small);
            small.normal.textColor = c;
        }

        if (checklistKeys != null && checklistKeys.Length > 0)
        {
            float h = 34 + checklistKeys.Length * 26;
            GUI.Box(new Rect(10, 64, 250, h), GUIContent.none, box);
            GUI.Label(new Rect(20, 68, 230, 26), "Inspection checklist", small);
            for (int i = 0; i < checklistKeys.Length; i++)
                GUI.Label(new Rect(20, 96 + i * 26, 230, 26), (RentalState.inspected.Contains(checklistKeys[i]) ? "[x] " : "[  ] ") + checklistKeys[i], small);
        }

        if (Time.unscaledTime < msgUntil)
        {
            float pw = Mathf.Min(900, w - 40);
            var r = new Rect((w - pw) / 2, 720 - 250, pw, 230);
            GUI.Box(r, GUIContent.none, box);
            GUI.Label(new Rect(r.x + 20, r.y + 12, pw - 40, 40), msgTitle, title);
            GUI.Label(new Rect(r.x + 20, r.y + 56, pw - 40, 170), msgBody, body);
        }
    }
}
