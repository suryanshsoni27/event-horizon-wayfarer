using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class RallyDistrict
{
    readonly DawnportCrowd.Rig[] marshals = new DawnportCrowd.Rig[10];
    readonly Vector3[] marshalSpots = new Vector3[10],
        watching = new Vector3[10];

    struct Banner
    {
        public Vector3 at,
            forward,
            side;
        public int tile;
        public float width,
            height;
    }

    readonly Banner[] banners = new Banner[6];
    int nBanners;
    Vector3[] flagVertices;
    Mesh flagMesh;
    float flagClock,
        flagInterval;
    public int MarshalCount => marshals.Length;
    public int FlagCount => nBanners;

    void BuildPaddock(FrontierArt.Batch b)
    {
        float s = 26;
        Vector3 along = Forward(s),
            right = Vector3.Cross(Vector3.up, along);
        Quaternion q = Quaternion.LookRotation(along);
        Vector3 bay = Road(s, -DawnportRallyCourse.HalfWidth(s) - 8.1f);
        // Scrutineering and the marshals use an open-sided, cantilevered workshop.
        b.Box(bay + Vector3.up * .12f, new Vector3(6.1f, .50f, 15), Ivory, q);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 p = bay + along * i * 6.4f;
            b.Beam(
                p - right * 2.8f + Vector3.up * .24f,
                p - right * 2.8f + Vector3.up * 4.25f,
                .27f,
                Steel
            );
            b.Beam(
                p - right * 2.8f + Vector3.up * 3.1f,
                p + right * 2.63f + Vector3.up * 4.05f,
                .22f,
                Orange
            );
            b.Beam(
                p - right * 2.8f + Vector3.up * 4.22f,
                p + right * 3.03f + Vector3.up * 4.10f,
                .18f,
                Charcoal
            );
        }
        b.Box(bay + Vector3.up * 4.19f, new Vector3(6.64f, .23f, 15.60f), Blue, q);
        b.Box(bay + right * 3.16f + Vector3.up * 4.05f, new Vector3(.17f, .31f, 15.61f), Orange, q);
        b.Box(bay - right * 2.87f + Vector3.up * 1.39f, new Vector3(.18f, 2.51f, 14.2f), Ivory, q);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = bay - right * 1.45f + along * (i * 2.16f - 4.73f);
            b.Box(
                p + Vector3.up * .54f,
                new Vector3(1.10f, .70f, 1.55f),
                i % 2 == 0 ? Orange : Steel,
                q
            );
            for (int j = 0; j < 3; j++)
                b.Box(
                    p + right * .56f + Vector3.up * (.34f + j * .20f),
                    new Vector3(.04f, .04f, 1.22f),
                    Ivory,
                    q
                );
        }
        Obstacle(bay - right * 2.8f - along * 7.0f, bay - right * 2.8f + along * 7.0f, .25f, 4.4f);
        Vector3 terrace = Road(s, DawnportRallyCourse.HalfWidth(s) + 6.7f);
        for (int tier = 0; tier < 2; tier++)
        {
            Vector3 wr = terrace + right * tier * 1.12f;
            b.Box(wr + Vector3.up * (.46f + tier * .58f), new Vector3(.82f, .19f, 11.1f), Ivory, q);
            b.Box(
                wr + right * .41f + Vector3.up * (.67f + tier * .58f),
                new Vector3(.12f, .41f, 11.0f),
                Blue,
                q
            );
            for (int j = -2; j <= 2; j++)
                b.Box(
                    wr + along * j * 2.15f + Vector3.up * (.22f + tier * .28f),
                    new Vector3(.61f, .55f + tier * .55f, .17f),
                    Steel,
                    q
                );
        }
        Obstacle(terrace - along * 5.5f, terrace + along * 5.5f, .50f, .78f);
        for (int i = 0; i < 6; i++)
        {
            marshalSpots[i] =
                i < 2 ? terrace + along * (i * 1.85f - 2.0f) - right * .16f
                : i < 4 ? bay + right * 1.72f + along * (i - 2.6f) * 3.32f + Vector3.up * .38f
                : terrace + right * 1.82f + along * (i - 4.5f) * 4.25f;
            watching[i] = Road(s + (i - 2) * 2.5f);
        }
        for (int i = 6; i < 10; i++)
        {
            float at = DawnportRallyCourse.GateDistance(i < 8 ? 2 : 6) + (i % 2 == 0 ? -5f : 3f);
            marshalSpots[i] = Road(at, DawnportRallyCourse.HalfWidth(at) + 4.2f);
            watching[i] = Road(at + 3);
        }
        Flag(b, Road(14, 13.2f), along, right, 8, 5.55f);
        Flag(b, Road(38, 13.3f), along, right, 9, 5.65f);
        Flag(b, Road(4, -13.8f), along, right, 8, 5.0f);
        Flag(b, Road(62, -12.6f), along, right, 9, 4.6f);
        Flag(
            b,
            Road(DawnportRallyCourse.GateDistance(2) - 6, 11.4f),
            Forward(188),
            right,
            10,
            4.8f
        );
        Flag(
            b,
            Road(DawnportRallyCourse.GateDistance(6) + 4, 12.7f),
            Forward(582),
            right,
            11,
            4.7f
        );
        BakeBanners();
        var library = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var eyes = Own(new Material(lit));
        eyes.SetTexture("_BaseMap", library.eyes);
        var hair = Own(new Material(lit));
        hair.SetTexture("_BaseMap", library.hairColor);
        hair.SetColor("_BaseColor", new Color(.19f, .14f, .10f));
        var male = Own(new Material(lit));
        male.SetTexture("_BaseMap", library.skinMale);
        male.SetTexture("_BumpMap", library.normalMale);
        male.EnableKeyword("_NORMALMAP");
        var female = Own(new Material(male));
        female.SetTexture("_BaseMap", library.skinFemale);
        female.SetTexture("_BumpMap", library.normalFemale);
        var cloth = Own(
            ProductionMaterials.Create(new Color(.65f, .24f, .055f), .06f, .3f, fabric: true)
        );
        var sea = Own(
            ProductionMaterials.Create(new Color(.12f, .31f, .32f), .05f, .3f, fabric: true)
        );
        var trim = Own(
            ProductionMaterials.Create(new Color(.09f, .12f, .10f), .06f, .32f, fabric: true)
        );
        for (int i = 0; i < marshals.Length; i++)
        {
            marshals[i] = new DawnportCrowd.Rig(
                Root,
                13 + i,
                i % 3 == 0 ? cloth : sea,
                DawnportWorkwear.Female(13 + i) ? female : male,
                trim,
                eyes,
                hair,
                seated: i < 2
            );
            marshals[i].Root.name =
                i < 2 ? "Pit terrace / race watcher" : "Course volunteer / harbour marshal";
            Vector3 face = (watching[i] - marshalSpots[i]).normalized;
            face.y = 0;
            marshals[i].Root.localRotation = Quaternion.LookRotation(face);
            marshals[i].Root.localPosition = marshalSpots[i];
        }
        BuildAccessSpur();
    }

    void Flag(
        FrontierArt.Batch b,
        Vector3 footing,
        Vector3 forward,
        Vector3 side,
        int tile,
        float height
    )
    {
        b.Cylinder(footing + Vector3.up * (height * .5f), .083f, height, Steel);
        b.Cylinder(footing + Vector3.up * .16f, .28f, .32f, Ivory);
        b.Orb(footing + Vector3.up * height, new Vector3(.19f, .23f, .19f), Orange);
        Vector3 fly = (forward * .70f - side * .35f).normalized;
        banners[nBanners++] = new Banner
        {
            at = footing + Vector3.up * (height - .2f),
            forward = fly,
            side = Vector3.Cross(Vector3.up, fly),
            tile = tile,
            width = 2.65f,
            height = .93f,
        };
    }

    void BakeBanners()
    {
        const int columns = 9;
        flagVertices = new Vector3[nBanners * columns * 3];
        var uv = new Vector2[flagVertices.Length];
        var faces = new int[nBanners * 8 * 2 * 6];
        int write = 0;
        for (int i = 0; i < nBanners; i++)
        for (int col = 0; col < columns; col++)
        for (int row = 0; row < 3; row++)
        {
            int n = i * columns * 3 + col * 3 + row;
            var b = banners[i];
            float t = col / 8f,
                h = row * .5f;
            uv[n] = new Vector2(
                (b.tile % 2) * .5f + .002f + t * .496f,
                1 - (b.tile / 2) / 6f - .0016f - h * (1f / 6f - .0032f)
            );
            if (col == 8 || row == 2)
                continue;
            faces[write++] = n;
            faces[write++] = n + 1;
            faces[write++] = n + 3;
            faces[write++] = n + 1;
            faces[write++] = n + 4;
            faces[write++] = n + 3;
        }
        flagMesh = Own(new Mesh { name = "Woven coastal pennants / wind-driven hems" });
        flagMesh.MarkDynamic();
        flagMesh.vertices = flagVertices;
        flagMesh.uv = uv;
        flagMesh.triangles = faces;
        var mat = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        mat.SetFloat("_Cull", 0);
        var image = Resources.Load<Texture2D>("WayfarerUI/CoastalRallySigns");
        mat.SetTexture("_BaseMap", image);
        mat.SetTexture("_EmissionMap", image);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.white * .18f);
        mat.SetFloat("_Smoothness", .17f);
        Surface(Root, flagMesh, mat, "Signal flags / moving woven cloth", false);
        MoveBanners(.3f);
        flagMesh.RecalculateBounds();
    }

    void MoveBanners(float gust)
    {
        for (int n = 0; n < nBanners; n++)
        for (int col = 0; col < 9; col++)
        for (int row = 0; row < 3; row++)
        {
            var b = banners[n];
            float t = col * .125f,
                h = row * .5f;
            float ripple =
                (
                    Mathf.Sin(t * 7.5f - flagClock * (3.6f + gust) + n * .79f)
                    + .29f * Mathf.Sin(t * 15 - flagClock * 6.2f + h)
                ) * (.18f + .16f * gust);
            flagVertices[n * 27 + col * 3 + row] =
                b.at
                + b.forward * (b.width * t * (.92f + .05f * Mathf.Cos(ripple)))
                - Vector3.up * (b.height * h + .23f * t * t * (1 - gust * .50f))
                + b.side * (t * ripple);
        }
        flagMesh.SetVertices(flagVertices);
        flagMesh.RecalculateNormals();
    }

    void TickPaddock(Vector3 focus, float dt, int quality, bool racing, float weather)
    {
        flagClock += dt;
        flagInterval -= dt;
        if (flagInterval <= 0 && dt > 0)
        {
            flagInterval = quality == 0 ? .10f : .045f;
            MoveBanners(weather);
        }
        Vector3 local = Root.InverseTransformPoint(focus);
        for (int i = 0; i < marshals.Length; i++)
        {
            if (marshals[i] == null)
                continue;
            float distance = Vector3.Distance(local, marshalSpots[i]);
            Vector3 attention = racing && distance < 23 ? local : watching[i];
            Vector3 heading = attention - marshalSpots[i];
            bool talk =
                Mathf.Sin(flagClock * .78f + i * .97f) > -.19f && (!racing || distance < 27);
            marshals[i]
                .Render(
                    marshalSpots[i],
                    new Vector2(heading.x, heading.z),
                    0,
                    i * .15f,
                    talk,
                    dt,
                    quality == 0 ? distance * 1.48f : distance
                );
        }
    }

    void DisposePaddock()
    {
        foreach (var marshal in marshals)
            marshal?.Dispose();
    }

    void BuildAccessSpur()
    {
        const int rows = 23;
        var vs = new Vector3[rows * 4];
        var uv = new Vector2[vs.Length];
        var widths = new Vector2[vs.Length];
        var faces = new int[(rows - 1) * 18];
        int k = 0;
        for (int j = 0; j < rows; j++)
        for (int x = 0; x < 4; x++)
        {
            float t = j / (rows - 1f),
                along = Mathf.Lerp(-39, -72, t),
                side = x == 0 ? -4.6f
                : x == 1 ? -3.45f
                : x == 2 ? 3.45f
                : 4.6f;
            Vector2 at = new Vector2(Mathf.Sin(t * Mathf.PI * .72f) * 3.8f + side, along);
            Vector3 p = Ground(at, .085f);
            float s = DawnportRallyCourse.Nearest(at, out float lateral);
            if (
                Mathf.Abs(lateral)
                < DawnportRallyCourse.HalfWidth(s) + DawnportRallyCourse.Shoulder
            )
                p = Vector3.Lerp(
                    p,
                    Road(s, lateral, .008f),
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, .96f, t))
                );
            int n = j * 4 + x;
            vs[n] = p;
            uv[n] = new Vector2(side, 80 + t * 36);
            widths[n] = new Vector2(3.47f, 0);
            if (j == rows - 1 || x == 3)
                continue;
            faces[k++] = n;
            faces[k++] = n + 4;
            faces[k++] = n + 1;
            faces[k++] = n + 1;
            faces[k++] = n + 4;
            faces[k++] = n + 5;
        }
        var mesh = Own(new Mesh { name = "City service spur / connection to Dry Dock" });
        mesh.vertices = vs;
        mesh.uv = uv;
        mesh.uv2 = widths;
        mesh.triangles = faces;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        // The access lane runs towards -Z, opposite the survey's forward winding.
        var indices = mesh.triangles;
        System.Array.Reverse(indices);
        mesh.triangles = indices;
        mesh.RecalculateNormals();
        var mat = Own(new Material(Resources.Load<Shader>("RallyRoad")));
        mat.SetTexture("_Surface", Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1"));
        Surface(Root, mesh, mat, "Dawnport service road / open approach", false);
    }
}
