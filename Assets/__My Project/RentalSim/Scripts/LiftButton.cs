// Rental Inspection Sim - one button on the lift panel.
using UnityEngine;

[RequireComponent(typeof(InteractableGeneral))]
public class LiftButton : MonoBehaviour
{
    public string floorLabel = "G";
    public LiftController lift;
    float last = -10;

    void Awake()
    {
        var ig = GetComponent<InteractableGeneral>();
        ig.onPrimaryInteract.AddListener(Press);
        ig.onSecondaryInteract.AddListener(Press);
    }

    public void Press()
    {
        if (Time.unscaledTime - last < 0.3f) return;
        last = Time.unscaledTime;
        if (lift != null) lift.Press(floorLabel);
    }
}
