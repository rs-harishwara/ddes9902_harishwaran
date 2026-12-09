// Rental Inspection Sim - a clickable marker. Needs an InteractableGeneral + Collider on the same object.
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RentalAction { None, EnterFromGround, EnterFromBasement, LiftDown, LoadScene, MarkAttended }

[RequireComponent(typeof(InteractableGeneral))]
public class RentalHotspot : MonoBehaviour
{
    public string title = "Hotspot";
    [TextArea(3, 8)] public string body = "";
    [Tooltip("If set, ticks this line on the checklist.")]
    public string checklistKey = "";
    public RentalAction action = RentalAction.None;
    public string sceneToLoad = "";
    float lastClick = -10;

    void Awake()
    {
        var ig = GetComponent<InteractableGeneral>();
        ig.onPrimaryInteract.AddListener(Click);
        ig.onSecondaryInteract.AddListener(Click);
    }

    public void Click()
    {
        if (Time.unscaledTime - lastClick < 0.3f) return;
        lastClick = Time.unscaledTime;
        if (!string.IsNullOrEmpty(checklistKey)) RentalState.inspected.Add(checklistKey);
        RentalState.Log("hotspot", title);
        RentalHUD.I.Show(title, body);

        switch (action)
        {
            case RentalAction.MarkAttended:
                RentalState.attended = true; break;
            case RentalAction.EnterFromGround:
                RentalState.entryFloor = "G"; RentalState.liftMode = LiftMode.Up; SceneManager.LoadScene(sceneToLoad); break;
            case RentalAction.EnterFromBasement:
                RentalState.entryFloor = "B"; RentalState.liftMode = LiftMode.Up; SceneManager.LoadScene(sceneToLoad); break;
            case RentalAction.LiftDown:
                RentalState.liftMode = LiftMode.Down; SceneManager.LoadScene(sceneToLoad); break;
            case RentalAction.LoadScene:
                SceneManager.LoadScene(sceneToLoad); break;
        }
    }
}
