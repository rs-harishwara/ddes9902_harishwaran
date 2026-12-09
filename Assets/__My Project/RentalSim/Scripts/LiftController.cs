// Rental Inspection Sim - the floor memory quiz inside the lift.
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LiftController : MonoBehaviour
{
    public TextMeshPro display;
    public string unitScene = "RentalInspection";
    public string unit2Scene = "RI_Unit2";
    public string arrivalScene = "RI_Arrival";
    public string secondStreetScene = "RI_Street2";
    public float secondWindowSeconds = 240;
    [Tooltip("Seconds lost from the inspection window for each wrong floor.")]
    public float wrongFloorPenalty = 30;
    bool leaving = false;

    void Start()
    {
        if (RentalState.targetLevel == 0) RentalState.NewRun(240);
        if (string.IsNullOrEmpty(RentalState.entryFloor)) RentalState.entryFloor = "G";
        RentalHUD.I.banner = "Lift - floor memory check";
        RentalHUD.I.SetChecklist(new string[0]);
        RentalHUD.I.nextStep = RentalState.liftMode == LiftMode.Up ? "Next: press the level of inspection " + RentalState.runIndex : "Next: get out at the floor you came in from";
        if (RentalState.liftMode == LiftMode.Up)
        {
            SetDisplay("GOING UP\nWhich level is the inspection on?");
            RentalHUD.I.Show("In the lift", RentalState.runIndex == 2 ? "Today's plan told you the level for inspection 2. Nobody in the lift will remind you. (P shows the plan again, but costs 20 seconds.)" : "The sign outside told you the level. Nobody in the lift will remind you. Press the level you need.", 10);
        }
        else
        {
            SetDisplay("GOING DOWN\nThis lift stops at G and B.\nWhere did you come in?");
            RentalHUD.I.Show("Leaving the building", "Even a modern lift stops at both Ground and Basement to pick up people and parked guests. Get out on the floor you came in from.", 10);
        }
    }

    void SetDisplay(string s) { if (display != null) display.text = s; }

    public void Press(string label)
    {
        if (leaving) return;
        RentalState.Log("lift_press_" + RentalState.liftMode, label);
        if (RentalState.liftMode == LiftMode.Up)
        {
            if (label == RentalState.targetLevel.ToString())
            {
                leaving = true;
                SetDisplay("LEVEL " + label + "\nDoors opening");
                RentalHUD.I.Show("Level " + label + " - correct", "Unit {UNIT} is on this floor. Head in before the open time ends.", 6);
                Invoke("GoUnit", 1.5f);
            }
            else Wrong(label, true);
        }
        else
        {
            if (label == RentalState.entryFloor)
            {
                leaving = true;
                SetDisplay((label == "G" ? "GROUND" : "BASEMENT") + "\nDoors opening");
                RentalState.Log("run_complete", "exit " + label);
                if (RentalState.runIndex == 1)
                {
                    RentalState.StartSecondListing(secondWindowSeconds);
                    Invoke("GoStreet2", 1.5f);
                }
                else
                {
                    RentalState.finished = true;
                    Invoke("GoArrival", 1.5f);
                }
            }
            else Wrong(label, false);
        }
    }

    void Wrong(string label, bool up)
    {
        if (up) RentalState.wrongFloorsUp++; else RentalState.wrongFloorsDown++;
        if (RentalState.timerRunning) RentalState.secondsLeft = Mathf.Max(0, RentalState.secondsLeft - wrongFloorPenalty);
        string where = label == "G" ? "Ground - the street lobby" : label == "B" ? "Basement - the car park" : "Level " + label;
        string why;
        if (up) why = (label == "G" || label == "B") ? "That is a way into the building, not where the unit is." : "No open inspection sign on this floor.";
        else why = label == "G" ? "You came in through the car park. Your car is not on this floor."
                 : label == "B" ? "You came in from the street. The car park exit does not lead back to the street door."
                 : "You are still upstairs.";
        SetDisplay("WRONG FLOOR\n" + where + "\nTry again");
        RentalHUD.I.Show("Wrong floor: " + where, why + " You lost " + Mathf.RoundToInt(wrongFloorPenalty) + " seconds of the inspection window going back.", 8);
    }

    void GoUnit() { SceneManager.LoadScene(RentalState.runIndex == 2 ? unit2Scene : unitScene); }
    void GoArrival() { SceneManager.LoadScene(arrivalScene); }
    void GoStreet2() { SceneManager.LoadScene(secondStreetScene); }
}
