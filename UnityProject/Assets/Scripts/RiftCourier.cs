using UnityEngine;
using Object = UnityEngine.Object;

// Flight variant of Petrel. Reuses the authored Sunward meshes, with each
// engine and wing moving relative to the simulated ship during an evasive roll.
internal sealed class RiftCourier : System.IDisposable
{
    readonly Transform hull;
    readonly Transform[] wings = new Transform[2],
        plumes = new Transform[2];
    readonly Mesh body,
        trail;
    readonly Mesh[] foils = new Mesh[2];
    readonly Material enamel,
        fire;
    float roll;

    public RiftCourier()
    {
        enamel = new Material(Resources.Load<Shader>("RoverCoachwork"));
        enamel.SetTexture("_Marks", Resources.Load<Texture2D>("WayfarerUI/FirstLightFlightMarks"));
        fire = new Material(Resources.Load<Shader>("AuroraPlume"));
        fire.SetFloat("_Air", .02f);
        hull = FirstLightVessel.Node(null, "Petrel / interceptor");
        body = SunwardPlane.Body();
        trail = AuroraFlightMesh.Plume(false);
        FirstLightVessel.Draw(hull, body, enamel);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1 : 1;
            wings[i] = FirstLightVessel.Node(hull, "Wing");
            foils[i] = SunwardPlane.Wing((int)s);
            FirstLightVessel.Draw(wings[i], foils[i], enamel);
            plumes[i] = FirstLightVessel.Node(hull, "Drive");
            FirstLightVessel.Draw(plumes[i], trail, fire);
            plumes[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine
                .Rendering
                .ShadowCastingMode
                .Off;
            plumes[i].localRotation = Quaternion.Euler(90, 0, 0);
            plumes[i].localPosition = new Vector3(1.45f * s, -.026f, -4.295f);
        }
    }

    public void Fly(Transform frame, float bank, float power, float time, float dt)
    {
        roll = Mathf.Lerp(roll, bank, 1 - Mathf.Exp(-5.4f * dt));
        hull.SetPositionAndRotation(frame.position, frame.rotation * Quaternion.Euler(0, 0, -roll));
        fire.SetFloat("_Clock", time);
        for (int i = 0; i < 2; i++)
        {
            wings[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -1 : 1) * (power * 13 + 4));
            plumes[i].localScale = new Vector3(.57f, 1.37f + power * 4.68f, .57f);
        }
    }

    public void Dispose()
    {
        if (hull)
            Object.Destroy(hull.gameObject);
        Object.Destroy(enamel);
        Object.Destroy(fire);
        Object.Destroy(body);
        Object.Destroy(trail);
        foreach (var mesh in foils)
            Object.Destroy(mesh);
    }
}
