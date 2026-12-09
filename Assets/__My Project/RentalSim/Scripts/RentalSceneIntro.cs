// Rental Inspection Sim - put one in each scene. Sets the banner, checklist, timer and opening message.
using UnityEngine;

public class RentalSceneIntro : MonoBehaviour
{
    public string banner = "Rental inspection sim";
    public string introTitle = "";
    [TextArea(3, 8)] public string introBody = "";
    [Tooltip("Start a fresh run here (new unit, new level, timer restarts).")]
    public bool startsNewRun = false;
    [Tooltip("Real inspections are open 10-15 minutes. This is the compressed length in seconds.")]
    public float windowSeconds = 240;
    public string[] checklistKeys = new string[0];

    void Start()
    {
        bool showResult = RentalState.finished;
        string result = "";
        if (showResult)
        {
            result = "You got back out through the right door.\nWrong floors going up: " + RentalState.wrongFloorsUp +
                     "   Wrong floors going down: " + RentalState.wrongFloorsDown +
                     "\nThings inspected: " + RentalState.inspected.Count +
                     "   Attendance recorded: " + (RentalState.attended ? "yes" : "NO") +
                     "\nTime left in the window: " + Mathf.CeilToInt(RentalState.secondsLeft) + "s" +
                     "\nA new inspection has been posted on the sign.";
        }
        if (startsNewRun || RentalState.targetLevel == 0) RentalState.NewRun(windowSeconds);
        if (string.IsNullOrEmpty(RentalState.entryFloor) && !startsNewRun) RentalState.entryFloor = "G";

        var hud = RentalHUD.I;
        hud.banner = banner;
        hud.checklistKeys = checklistKeys;
        if (showResult) hud.Show("Inspection run complete", result, 20);
        else if (!string.IsNullOrEmpty(introTitle)) hud.Show(introTitle, introBody, 14);
        RentalState.Log("scene_start", gameObject.scene.name);
    }
}
