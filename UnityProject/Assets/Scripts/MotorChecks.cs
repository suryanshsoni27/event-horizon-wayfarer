using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class DefenseGame
{
    // Anchor each photograph to an active vehicle in the campaign. The driver,
    // deployed suspension, weather, headlamps and the rest of the world stay live.
    IEnumerator MotorFrame(string label, Transform subject, Vector3 eye, Vector3 aim, float fov)
    {
        Vector3 oldPosition = cam.transform.position;
        Quaternion oldRotation = cam.transform.rotation;
        float prior = cam.fieldOfView;
        firstLightClean = true;
        for (int i = 0; i < 5; i++)
        {
            yield return null;
            Vector3 p = subject.TransformPoint(eye);
            cam.transform.SetPositionAndRotation(
                p,
                Quaternion.LookRotation(subject.TransformPoint(aim) - p, subject.up)
            );
            cam.fieldOfView = fov;
            yield return new WaitForEndOfFrame();
        }
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(
            Path.Combine(EvidenceDir(), "motor-" + label + ".jpg"),
            texture.EncodeToJPG(96)
        );
        Destroy(texture);
        cam.transform.SetPositionAndRotation(oldPosition, oldRotation);
        cam.fieldOfView = prior;
        firstLightClean = false;
    }

    bool FleetAssembled()
    {
        var models = new System.Collections.Generic.HashSet<Mesh>();
        for (int i = 0; i < 6; i++)
        {
            var t = i < 4 ? dawnport.LaneVehicle(i) : dawnport.Civic.Furniture.Carrier(i - 4);
            if (!t || !t.gameObject.activeInHierarchy)
                return false;
            var body = i < 4 ? t.Find("Body isolators") : t;
            if (!body || !models.Add(body.GetComponent<MeshFilter>().sharedMesh))
                return false;
            int wheels = 0;
            foreach (Transform part in t)
                if (part.name == "Dawnport / hub" || part.name == "Articulated wheel")
                    wheels++;
            if (wheels != (i == 1 ? 0 : 4))
                return false;
            foreach (var renderer in t.GetComponentsInChildren<MeshRenderer>())
                if (!renderer.sharedMaterial || !renderer.sharedMaterial.shader.isSupported)
                    return false;
        }
        return models.Count == 6;
    }

    IEnumerator MotorFleet()
    {
        for (int i = 0; i < 4; i++)
            yield return MotorFrame(
                "lane-" + i,
                dawnport.LaneVehicle(i),
                new Vector3(-3.6f, 1.25f, 4.05f),
                new Vector3(0, .63f, .12f),
                45
            );
        for (int i = 0; i < 2; i++)
            yield return MotorFrame(
                "quay-" + i,
                dawnport.Civic.Furniture.Carrier(i),
                new Vector3(-2.43f, 1.16f, 2.63f),
                new Vector3(0, .67f, 0),
                46
            );
    }

    IEnumerator MotorBody()
    {
        var subject = roverView.transform;
        Debug.Log(
            $"MOTOR shots triangles={roverView.VehicleTriangles} contact={roverView.ContactWheels}"
        );
        var target = new Vector3(0, .59f, 0);
        yield return MotorFrame("bow", subject, new Vector3(-5.7f, 1.63f, 6.88f), target, 39);
        yield return MotorFrame("lights", subject, new Vector3(-.12f, .81f, 6.82f), target, 41);
        yield return MotorFrame("stern", subject, new Vector3(5.3f, 2.1f, -6.86f), target, 40);
        yield return MotorFrame("profile", subject, new Vector3(7.4f, 1, .12f), target, 40);
        yield return MotorFrame(
            "tire",
            subject,
            new Vector3(3.55f, -.12f, 2.12f),
            new Vector3(1.78f, -.17f, 1.27f),
            49
        );
    }
}
