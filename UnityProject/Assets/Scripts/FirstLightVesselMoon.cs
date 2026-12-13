using UnityEngine;

// A small impact-scarred shepherd body gives the three approach legs a fixed visual reference.
internal static class FirstLightVesselMoon
{
    const int Slices = 112,
        Rings = 58;

    struct Impact
    {
        public Vector3 direction;
        public float radius,
            depth;
    }

    public static Mesh Build()
    {
        var hits = new Impact[42];
        var rng = new System.Random(70219);
        float Next() => (float)rng.NextDouble();
        for (int i = 0; i < hits.Length; i++)
        {
            float h = 2 * Next() - 1,
                a = Next() * Mathf.PI * 2,
                span = Mathf.Sqrt(1 - h * h);
            hits[i] = new Impact
            {
                direction = new Vector3(span * Mathf.Cos(a), h, span * Mathf.Sin(a)),
                radius = .067f + .197f * Next(),
                depth = .15f + Next() * .12f,
            };
        }
        hits[0] = new Impact
        {
            direction = new Vector3(.32f, .11f, -.94f).normalized,
            radius = .33f,
            depth = .29f,
        };
        hits[1] = new Impact
        {
            direction = new Vector3(-.52f, -.24f, -.85f).normalized,
            radius = .25f,
            depth = .24f,
        };
        hits[2] = new Impact
        {
            direction = new Vector3(.05f, .73f, -.67f).normalized,
            radius = .29f,
            depth = .21f,
        };

        Vector3 Surface(Vector3 n)
        {
            float ridge =
                .026f * (Mathf.PerlinNoise(n.x * 2.3f + n.z * .8f + 4.8f, n.y * 3.4f + 2.3f) - .5f)
                + .010f * (Mathf.PerlinNoise(n.x * 14.8f - n.y * 10.3f, n.z * 12.1f + 7.3f) - .5f);
            foreach (var hit in hits)
            {
                float separation = 1 - Vector3.Dot(n, hit.direction);
                if (separation > hit.radius * hit.radius * .90f)
                    continue;
                float t = Mathf.Sqrt(Mathf.Max(0, 2 * separation)) / hit.radius;
                float bowl = t < 1 ? -(1 - t * t) * hit.depth : 0;
                float edge = (t - 1) / .15f;
                float crown = Mathf.Exp(-edge * edge) * .090f;
                float peak = hit.radius > .24f && t < .23f ? (.23f - t) * .21f : 0;
                ridge += (bowl + crown + peak) * hit.radius;
            }
            return Vector3.Scale(n, new Vector3(1.01f, .94f, 1.06f)) * (1 + ridge);
        }
        var vertices = new Vector3[2 + (Rings - 1) * Slices];
        var triangles = new int[(Rings - 1) * Slices * 6];
        int write = 0;
        void Triangle(int a, int b, int c)
        {
            triangles[write++] = a;
            triangles[write++] = b;
            triangles[write++] = c;
        }
        vertices[0] = Surface(Vector3.up);
        vertices[vertices.Length - 1] = Surface(Vector3.down);
        for (int j = 1; j < Rings; j++)
        {
            float lat = Mathf.PI * j / Rings;
            for (int k = 0; k < Slices; k++)
            {
                float lon = 2 * Mathf.PI * k / Slices;
                int current = 1 + (j - 1) * Slices + k,
                    next = 1 + (j - 1) * Slices + (k + 1) % Slices;
                vertices[current] = Surface(
                    new Vector3(
                        Mathf.Sin(lat) * Mathf.Cos(lon),
                        Mathf.Cos(lat),
                        Mathf.Sin(lat) * Mathf.Sin(lon)
                    )
                );
                if (j == 1)
                    Triangle(0, next, current);
                if (j == Rings - 1)
                    Triangle(current, next, vertices.Length - 1);
                else
                {
                    Triangle(current, next, current + Slices);
                    Triangle(next, next + Slices, current + Slices);
                }
            }
        }
        var mesh = new Mesh { name = "Spindle / impact basins and ejecta on the shepherd moonlet" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;
    }
}
