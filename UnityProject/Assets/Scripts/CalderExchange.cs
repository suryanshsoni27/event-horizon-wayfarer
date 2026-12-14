using UnityEngine;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    // The charter exchange, two crescent office wings surrounding the signal bell.
    // A 32 m gap between them leaves a high route into the western docks.
    void BuildBellTower()
    {
        Vector2 site = new Vector2(-540, 562);
        float level = Mathf.Max(5.1f, Terrain(site) + 0.9f);
        Vector3 origin = Local(site, level);
        var frame = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(origin.normalized, DawnportLayout.Right),
            origin.normalized
        );
        var m = new RoverMesh();
        var filigree = new RoverMesh();
        var hull = M.Coat(0x193443, 0.55f, 0.82f, 9);
        var trim = M.Coat(0xdec2a1, 0.47f, 0.65f);
        var amber = M.Coat(0xff9f43, 0.14f, 0.49f, 0, 1.89f);
        void Body(Vector3 basePoint, float x, float z, float high) =>
            RegisterAirBlock(origin + frame * basePoint, frame, x, z, high);

        for (int s = -1; s <= 1; s += 2)
        {
            var pier = X * 24 * s;
            m.Turned(
                pier,
                new[]
                {
                    new Vector2(18.1f, -24),
                    new Vector2(19, -4),
                    new Vector2(22, -0.35f),
                    new Vector2(22, 0),
                    new Vector2(0.01f, 0),
                },
                36,
                beam
            );
            Body(pier - Y * 18, 19, 18, 18);
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.PI * 2 * i / 24;
                var light = pier + V(21.1f * Mathf.Cos(a), 0, 21.1f * Mathf.Sin(a));
                m.Bar(light, light + Y * 0.82f, 0.175f, bronze);
                m.Bar(light + Y * 0.82f, light + Y * 1.27f, 0.134f, i % 3 == 0 ? amber : M.White);
            }
            float Height(float t) => t * (s > 0 ? 212 : 185);
            float Offset(float t) => s * (20 + 12 * Mathf.Sin(t * 3.69f) + 10 * t);
            float Width(float t) => 12.3f - 5 * t;
            Vector3 Ring(float t, float a, float lip = 0)
            {
                float oval = 13.7f - 3 * t;
                return V(
                    Offset(t) + (Width(t) + lip) * Mathf.Cos(a),
                    Height(t),
                    (oval + lip) * Mathf.Sin(a) - 2 * t * t
                );
            }
            const int decks = 26;
            for (int j = 0; j < decks; j++)
            {
                float a = j / (float)decks;
                float b = (j + 1f) / decks;
                var c = V(Offset((a + b) * 0.5f), Height(a), -2 * a * a);
                Body(c, Width(a) + 0.03f, 13.6f - 3 * a, Height(b) - Height(a));
                for (int k = 0; k < 20; k++)
                {
                    float u = k * Mathf.PI / 10,
                        v = (k + 1) * Mathf.PI / 10;
                    Vector3 n = V(Mathf.Cos(u + 0.157f), 0, Mathf.Sin(u + 0.157f));
                    m.Face(
                        Ring(a, u),
                        Ring(a, v),
                        Ring(b, v),
                        Ring(b, u),
                        n,
                        k % 5 == 0 ? trim : hull
                    );
                    m.Face(
                        Ring(a, u, 0.48f),
                        Ring(a, v, 0.48f),
                        Ring(a + 0.002f, v, 0.48f),
                        Ring(a + 0.002f, u, 0.48f),
                        n,
                        j % 7 == 0 ? amber : bronze
                    );
                    if (k % 4 == 0)
                        m.Bar(Ring(a, u, 0.29f), Ring(b, u, 0.29f), 0.47f, trim, 6);
                    if (j == decks - 1)
                        m.Face(
                            Ring(b, u),
                            Ring(b, v),
                            V(Offset(b), Height(b), -2),
                            V(Offset(b), Height(b), -2),
                            Y,
                            beam
                        );
                }
            }
            // A thin inclined crown and a pair of aviation marker lights.
            Vector3 foot = V(Offset(1), Height(1), -2);
            m.Bar(foot, foot + Y * 3.7f, 5.11f, bronze, 18);
            m.Bar(foot + Y * 3.7f, foot + Y * 16.2f, 0.35f, trim);
            m.Bar(foot + Y * 16.2f, foot + Y * 16.94f, 0.51f, M.Run);
            for (int j = -1; j <= 1; j += 2)
                m.Bar(foot + X * (6 * s) + Z * 4 * j, foot + Y * 12, 0.41f, trim, 6);
            for (int j = 0; j < 13; j++)
            {
                float t = j / 13f;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI / 2 + t * 2.63f;
                    filigree.Bar(
                        Ring(t, a, 0.76f),
                        Ring(t + 1 / 13f, a + 2.63f / 13, 0.76f),
                        0.26f,
                        gold
                    );
                }
            }
        }
        foreach (float h in new[] { 7.4f, 131.2f, 137.8f })
        {
            var p = Y * h;
            float w = h < 20 ? 53 : 69;
            m.Box(p, V(w, 5.1f, 13.5f), h < 20 ? boutique : offices);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(p + Y * 2.7f * s, V(w, 0.5f, 14.2f), trim);
                m.Box(p + Y * 2.23f * s, V(w, 0.13f, 13.84f), amber);
            }
            Body(p - Y * 2.97f, w / 2, 7.1f, 5.94f);
        }
        // The bell is a suspended annular observatory; its centre is open sky.
        Vector3 ring = Y * 100;
        BellRoute[4] = origin + frame * ring;
        for (int i = 0; i < 64; i++)
        {
            Vector3 Point(int k, float rad) =>
                ring + V(Mathf.Cos(k * Mathf.PI / 32) * rad, Mathf.Sin(k * Mathf.PI / 32) * rad, 0);
            var a = Point(i, 16);
            var b = Point(i + 1, 16);
            m.Bar(a, b, 1.1f, gold, 8);
            m.Bar(Point(i, 14.53f), Point(i + 1, 14.53f), 0.29f, amber, 6);
            if (i % 4 == 0)
                m.Bar(a, Point(i, 13.43f), 0.47f, beam);
            Body((a + b) * 0.5f - Y * 1.44f, 1.44f, 1.12f, 2.88f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            m.Bar(ring + V(s * 10, 12.5f, 0), V(s * 15, 129, 0), 0.34f, gold);
            m.Bar(ring + X * s * 16, ring + X * s * 32, 0.48f, trim);
        }
        Fit(root, "Calder Exchange / the bell", m, origin, frame);
        var close = Child(root, "Tension braces");
        close.localPosition = origin;
        close.localRotation = frame;
        visibility.Include(close);
        Fit(close, "Helical bracing", filigree, Vector3.zero);
    }
}
