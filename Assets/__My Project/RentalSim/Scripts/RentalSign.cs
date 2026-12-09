// Rental Inspection Sim - fills {UNIT} {LEVEL} {ENTRY} into a world text label at runtime.
using TMPro;
using UnityEngine;

public class RentalSign : MonoBehaviour
{
    [TextArea(3, 8)] public string template = "Unit {UNIT} - Level {LEVEL}";
    public bool faceCamera = false;
    TextMeshPro tmp;

    void Start() { tmp = GetComponent<TextMeshPro>(); Refresh(); }
    public void Refresh() { if (tmp != null) tmp.text = RentalState.Fill(template); }

    void LateUpdate()
    {
        if (!faceCamera || Camera.main == null) return;
        Vector3 d = transform.position - Camera.main.transform.position; d.y = 0;
        if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
    }
}
