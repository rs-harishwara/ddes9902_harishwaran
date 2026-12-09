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
    [Header("Second building (optional)")]
    public string run2IntroTitle = "";
    [TextArea(3, 8)] public string run2IntroBody = "";
    [Tooltip("Where the player starts on the second inspection, e.g. outside house 2.")]
    public Transform run2Spawn;

    void Start()
    {
        bool showResult = RentalState.finished;
        string result = "";
        if (showResult)
        {
            result = (string.IsNullOrEmpty(RentalState.run1Summary) ? "" : "Inspection 1: " + RentalState.run1Summary + "\n") +
                     "Inspection 2: " + RentalState.Summary() +
                     "\nA new inspection has been posted on the sign.";
        }
        if (startsNewRun || RentalState.targetLevel == 0) RentalState.NewRun(windowSeconds);
        if (RentalState.runIndex == 2 && run2Spawn != null) MovePlayer(run2Spawn);

        var hud = RentalHUD.I;
        hud.banner = banner;
        hud.checklistKeys = checklistKeys;
        if (showResult) hud.Show("Inspection run complete", result, 20);
        else if (RentalState.runIndex == 2 && !string.IsNullOrEmpty(run2IntroTitle)) hud.Show(run2IntroTitle, run2IntroBody, 18);
        else if (!string.IsNullOrEmpty(introTitle)) hud.Show(introTitle, introBody, 14);
        RentalState.Log("scene_start", gameObject.scene.name);
    }

    static void MovePlayer(Transform to)
    {
        foreach (var go in gameObjectsRoot())
        {
            if (!go.name.StartsWith("EZPZ Player")) continue;
            var cc = go.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            go.transform.SetPositionAndRotation(to.position, to.rotation);
            if (cc != null) cc.enabled = true;
            return;
        }
    }

    static GameObject[] gameObjectsRoot()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
    }
}
