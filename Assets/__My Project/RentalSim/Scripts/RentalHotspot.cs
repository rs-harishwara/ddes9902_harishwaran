// Rental Inspection Sim - a clickable marker. Needs an InteractableGeneral + Collider on the same object.
// Markers with a checklistKey are "collected": they turn grey-green and their label gets a tick.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RentalAction { None, EnterFromGround, EnterFromBasement, LiftDown, LoadScene, MarkAttended, TryEntrance }

[RequireComponent(typeof(InteractableGeneral))]
public class RentalHotspot : MonoBehaviour
{
    public string title = "Hotspot";
    [TextArea(3, 8)] public string body = "";
    [Tooltip("If set, ticks this line on the checklist.")]
    public string checklistKey = "";
    public RentalAction action = RentalAction.None;
    public string sceneToLoad = "";
    [Header("TryEntrance only")]
    public int buildingNumber = 0;
    public string entranceName = "";
    public float wrongPenalty = 30;
    [Tooltip("Optional label above the marker; gets a tick when collected.")]
    public TextMeshPro label;
    [Tooltip("0 = always. 1 or 2 = only during that inspection.")]
    public int onlyRun = 0;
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
        if (onlyRun != 0 && onlyRun != RentalState.runIndex) { transform.parent.gameObject.SetActive(false); return; }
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
            if (s != null) s.template = "<color=#7CFC7C>[done]</color> " + title;
            label.text = "<color=#7CFC7C>[done]</color> " + title;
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

        if (action == RentalAction.LiftDown)
        {
            RentalState.lastHouseMissing.Clear();
            foreach (var k in RentalHUD.I.checklistKeys) if (!RentalState.inspected.Contains(k)) RentalState.lastHouseMissing.Add(k);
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
            case RentalAction.TryEntrance:
                TryEntrance(); break;
            case RentalAction.LoadScene:
                SceneManager.LoadScene(sceneToLoad); break;
        }
    }

    void TryEntrance()
    {
        if (buildingNumber != RentalState.streetNumber)
        {
            RentalState.wrongBuilding++;
            Penalty();
            RentalState.Log("wrong_building", buildingNumber.ToString());
            RentalHUD.I.Show("Wrong building: No. " + buildingNumber, "This is not the address the agent sent. You walk in, find the wrong units, and walk back out. You lost " + Mathf.RoundToInt(wrongPenalty) + " seconds.", 9);
            return;
        }
        if (entranceName != RentalState.requiredEntrance)
        {
            RentalState.wrongEntrance++;
            Penalty();
            RentalState.Log("wrong_entrance", entranceName);
            string why = entranceName == "Car park" ? "The car park lifts here only serve the other tower." : "The " + entranceName + " lifts do not reach Unit " + RentalState.unit + ".";
            RentalHUD.I.Show("Right building, wrong entrance", why + " You lost " + Mathf.RoundToInt(wrongPenalty) + " seconds going back round.", 9);
            return;
        }
        RentalState.entryFloor = entranceName == "Car park" ? "B" : "G";
        RentalState.run2Entrance = entranceName;
        RentalState.liftMode = LiftMode.Up;
        RentalState.Log("entered_building2", buildingNumber + " " + entranceName);
        SceneManager.LoadScene(sceneToLoad);
    }

    void Penalty()
    {
        if (RentalState.timerRunning) RentalState.secondsLeft = Mathf.Max(0, RentalState.secondsLeft - wrongPenalty);
    }
}
