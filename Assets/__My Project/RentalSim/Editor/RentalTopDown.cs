// Dev: renders a top-down picture of the unit scene (both houses) to Builds/topdown.png
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RentalTopDown
{
    [MenuItem("Rental Sim/Dev - Top-down picture")]
    public static void Shot()
    {
        var go = new GameObject("TopDownCam");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 12f;
        cam.transform.position = new Vector3(-2f, 30f, 6f);
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 27.25f; // cuts walls at ~5m above floor so we see inside rooms
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        int w = 2400, h = 1000;
        cam.aspect = (float)w / h;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory("Builds");
        File.WriteAllBytes("Builds/topdown.png", tex.EncodeToPNG());
        cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
        Debug.Log("Rental Sim: top-down written");
    }
}
