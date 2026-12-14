using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class FirstLightQuay
{
    static Vector3 BarrierPoint(float x) =>
        V(x, 6.4f + 3.5f * Mathf.Cos((x - 35) * 0.014f), 260 - 11 * Mathf.Sin(0.011f * x));

    static Vector3 BarrierCable(float x, int sign)
    {
        var pt = BarrierPoint(x);
        float u = Mathf.Abs(x - 32) / 106f;
        return pt + U * (2.15f + 24 * Mathf.Pow(u, 2)) + Z * sign * 3.8f;
    }

    static void Aqueduct(RoverMesh m)
    {
        for (int i = -28; i < 28; i++)
        {
            float x = 32 + i * 5;
            var p = BarrierPoint(x);
            var q = BarrierPoint(x + 5);
            var cross = Z * 4.8f;
            m.Face(p - cross, p + cross, q + cross, q - cross, U, DeepHull);
            for (int s = -1; s <= 1; s += 2)
            {
                var a = p + cross * s;
                var b = q + cross * s;
                m.Face(a, b, b - U * 1.52f, a - U * 1.52f, Z * s, Pearl);
                m.Bar(a + U * 0.64f, b + U * 0.64f, 0.16f, Iron, 4);
                m.Bar(a - U * 0.81f, b - U * 0.81f, 0.094f, WalkLight, 4);
                if (i >= -21 && i < 21)
                {
                    var t = BarrierCable(x, s);
                    m.Bar(t, BarrierCable(x + 5, s), 0.16f, Cement, 6);
                    m.Bar(a, t, 0.067f, DeepHull, 4);
                }
                if (i % 7 == 0)
                {
                    var knee = p - U * 6 + Z * (s * 1.85f);
                    m.Bar(knee, a, 0.75f, Cement, 7);
                    m.Bar(knee - U * 44, knee, 1.12f, DeepHull, 8);
                }
                if (i == -21 || i == 21)
                {
                    var top = p + U * 29 + Z * (s * 3.7f);
                    m.Bar(p + Z * s * 5 - U * 11, top, 1.4f, Cement, 7);
                    m.Bar(top, top + U * 2, 0.43f, Aviation, 6);
                    if (s == 1)
                        m.Bar(top - U * 1.75f, top - U * 1.75f - Z * 7.4f, 0.84f, Iron, 6);
                }
            }
        }
    }

    static void LaunchShuttle(RoverMesh m, bool carrier)
    {
        var body = carrier ? Pearl : DryCopper;
        m.Shell(
            new[]
            {
                new Vector4(0.79f, 0.13f, 1.27f, -4.7f),
                new Vector4(1.32f, 0, 1.69f, -3.1f),
                new Vector4(1.2f, -0.24f, 1.92f, 1.27f),
                new Vector4(0.78f, 0.02f, 1.25f, 3.4f),
                new Vector4(0.48f, 0.27f, 0.70f, 4.11f),
            },
            body,
            0.32f
        );
        m.Shell(
            new[]
            {
                new Vector4(0.99f, 1.33f, 1.89f, 1.17f),
                new Vector4(1.04f, 1.18f, 1.96f, 1.65f),
                new Vector4(0.68f, 0.83f, 1.01f, 3.89f),
            },
            DeepHull,
            0.28f
        );
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 5; i++)
            {
                var window = V(s * (1.3f - i * 0.023f), 1.15f, -2.82f + i * 0.73f);
                m.Box(window, V(0.17f, 0.54f, 0.59f), DeepHull);
                m.Box(window + X * s * 0.091f, V(0.018f, 0.36f, 0.45f), WalkLight);
            }
            m.Bar(V(s, 0.7f, -0.1f), V(3.7f * s, 0.85f, -2.18f), 0.4f, DeepHull, 6);
            var engine = V(2.74f * s, 0.66f, -1.4f);
            m.Bar(engine - Z * 1.88f, engine + Z * 1.42f, 0.65f, body, 10);
            m.Bar(engine - Z * 2.02f, engine - Z * 1.53f, 0.59f, Iron, 10);
            m.Lens(engine - Z * 2.04f, -Z, 0.46f, Ion, 12);
            m.Lens(engine + Z * 1.44f, Z, 0.5f, DeepHull, 12);
            m.Bar(V(s, 0.64f, -3.7f), V(1.66f * s, 2.74f, -4.6f), 0.24f, body, 5);
            m.Bar(engine + X * s * 0.6f, engine + X * s * 0.83f, 0.16f, s > 0 ? Aviation : Ion, 5);
            if (carrier)
                m.Box(V(0.68f * s, -0.31f, -0.52f), V(1.18f, 0.65f, 4.42f), Iron);
        }
    }

    Transform FlyCopy(Transform master)
    {
        var tr = Node(Root, master.name, Vector3.zero);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh = master
            .GetComponent<MeshFilter>()
            .sharedMesh;
        var r = tr.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = strait;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return tr;
    }

    void BuildStraitTraffic()
    {
        shuttles = new Transform[7];
        causewayPods = new Transform[9];
        for (int k = 0; k < 2; k++)
        {
            var mesh = new RoverMesh();
            LaunchShuttle(mesh, k == 0);
            var src = StraitMesh(
                mesh,
                k == 0 ? "Bay airfreight / courier" : "Nine / coast shuttle"
            );
            for (int i = k; i < shuttles.Length; i += 2)
                shuttles[i] = i == k ? src : FlyCopy(src);
        }
        var tram = new RoverMesh();
        tram.Shell(
            new[]
            {
                new Vector4(0.81f, 0.22f, 1.22f, -4.6f),
                new Vector4(1.03f, 0.18f, 1.65f, -3.95f),
                new Vector4(1.03f, 0.18f, 1.66f, 3.6f),
                new Vector4(0.71f, 0.24f, 0.94f, 4.85f),
            },
            Pearl
        );
        for (int j = -1; j <= 1; j += 2)
        {
            tram.Box(V(1.03f * j, 1, 0), V(0.07f, 0.63f, 7.6f), DeepHull);
            tram.Box(V(1.078f * j, 1, 0), V(0.018f, 0.43f, 7.5f), WalkLight);
        }
        tram.Box(V(0, 0.55f, 4.89f), V(1.2f, 0.16f, 0.03f), Ion);
        var train = StraitMesh(tram, "Flood barrier / express");
        for (int k = 0; k < causewayPods.Length; k++)
            causewayPods[k] = k == 0 ? train : FlyCopy(train);
    }

    void AnimateStrait(float dt, float time, float weather)
    {
        if (!crown)
            return;
        crown.localRotation = Quaternion.Euler(9, -14, 18) * Quaternion.AngleAxis(time * 0.95f, U);
        for (int i = 0; i < shuttles.Length; i++)
        {
            float a = time * (0.086f - 0.0045f * i) + i * 2.41f - 0.18f;
            float s = Mathf.Sin(a),
                c = Mathf.Cos(a);
            float r = 141 + i * 11;
            float x = 12 + s * r;
            float z = 43 + c * (28 + i * 2);
            var p = V(x, 26 + 5.8f * i + 5 * Mathf.Sin(a * 2), z);
            var tr = shuttles[i];
            tr.localPosition = p;
            tr.localRotation =
                Quaternion.LookRotation(V(c * r, 10 * Mathf.Cos(2 * a), -s * (28 + i * 2)), U)
                * Quaternion.Euler(0, 0, -11 * s);
        }
        for (int i = 0; i < causewayPods.Length; i++)
        {
            int s = i % 2 == 0 ? 1 : -1;
            var pod = causewayPods[i];
            float x = 32 + Mathf.Repeat(140 + 66 * i + s * time * (15 + i * 0.27f), 280) - 140;
            pod.localPosition = BarrierPoint(x) + Z * s * 2;
            pod.localRotation = Quaternion.LookRotation(
                (BarrierPoint(x + 1) - BarrierPoint(x)) * s,
                U
            );
        }
    }
}
