// Rental Inspection Sim - a clickable marker. Needs an InteractableGeneral + Collider on the same object.
// Markers with a checklistKey are "collected": they turn grey-green and their label gets a tick.
using System.Collections.Generic;
using TMPro;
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
    [Tooltip("Optional label above the marker; gets a tick when collected.")]
    public TextMeshPro label;
    float lastClick = -10;
    bool warnedLeaving = false;

    void Awake()
    {
        var ig = GetComponent<InteractableGeneral>();
        ig.onPrimaryInteract.AddListener(Click);
        ig.onSecondaryInteract.AddListener(Click);
    }

    void Start()
    {
        if (!string.IsNullOrEmpty(checklistKey) && RentalState.inspected.Contains(checklistKey)) ShowCollected();
    }

    void ShowCollected()
    {
        var r = GetComponent<Renderer>();
        if (r != null)
        {
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.45f, 0.6f, 0.45f));
            mpb.SetColor("_Color", new Color(0.45f, 0.6f, 0.45f));
            mpb.SetColor("_EmissionColor", Color.black);
            r.SetPropertyBlock(mpb);
        }
        transform.localScale = transform.localScale * 0.7f;
        if (label != null)
        {
            var s = label.GetComponent<RentalSign>();
            if (s != null) s.template = "<color=#7CFC7C>✓</color> " + title;
            label.text = "<color=#7CFC7C>✓</color> " + title;
        }
    }

    public void Click()
    {
        if (Time.unscaledTime - lastClick < 0.3f) return;
        lastClick = Time.unscaledTime;

        if (action == RentalAction.LiftDown && !warnedLeaving)
        {
            var missing = new List<string>();
            foreach (var k in RentalHUD.I.checklistKeys) if (!RentalState.inspected.Contains(k)) missing.Add(k);
            if (missing.Count > 0)
            {
                warnedLeaving = true;
                RentalState.Log("leave_warned", string.Join(" / ", missing));
                RentalHUD.I.Show("Leaving already?", "You have not checked: " + string.Join(", ", missing) + ".\nOnce you leave you may not get another viewing. Click the lift marker again to leave anyway.", 10);
                return;
            }
        }

        bool firstCollect = !string.IsNullOrEmpty(checklistKey) && RentalState.inspected.Add(checklistKey);
        if (firstCollect) ShowCollected();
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
