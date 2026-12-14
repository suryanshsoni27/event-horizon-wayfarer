using System.Collections.Generic;
using UnityEngine;

public sealed partial class FirstLightQuay
{
    Mesh curtainMesh;
    Vector3[] curtainPoints,
        curtainNormals;
    const int Drops = 77,
        Rows = 11;
    float curtainTime = -100,
        previousCurtain = -10;
    Transform launch;
    Vector3 berth;

    // The bar tracks the moving car. Five stops and a lower landing are
    // engraved around the mast, with a brass index aligned to the current level.
    void FitLift(RoverMesh car)
    {
        var pendant = V(8.24f, 2.616f, -2.40f);
        Moulding(car, pendant, .868f, .828f, .117f, .084f, SmokedAsh);
        Moulding(car, pendant - U * .009f, .89f, .85f, .061f, .029f, Frosted);
        Moulding(car, pendant, .77f, .73f, .021f, .083f, AgedGold);
        for (int side = -1; side <= 1; side += 2)
        {
            float z = -2.4f + 1.392f * side;
            car.Box(V(8.18f, .45f, z), V(2.69f, .785f, .054f), BlueStone);
            car.Box(V(8.18f, .06f, z - side * .027f), V(2.72f, .044f, .04f), AgedGold);
            car.Box(V(8.18f, .831f, z - side * .027f), V(2.72f, .056f, .04f), Brass);
            for (int j = 0; j < 11; j++)
                car.Box(
                    V(6.96f + .244f * j, .459f, z - side * .037f),
                    V(.038f, .678f, .036f),
                    Walnut
                );
            for (int j = 0; j < 4; j++)
            {
                var handhold = V(7.21f + .709f * j, .979f, z);
                Shaft(
                    car,
                    handhold + Z * (side * .082f),
                    handhold - Z * (side * .089f),
                    .022f,
                    Brass
                );
            }
            car.Box(V(9.58f, 1.48f, -2.40f + side * .542f), V(.135f, 2.29f, .05f), AgedGold);
        }
        var panel = V(9.587f, 1.693f, -1.613f);
        car.Box(panel, V(.073f, 1.215f, .352f), Ink);
        car.Box(panel - X * .036f, V(.016f, 1.147f, .293f), BlueStone);
        car.Box(panel - X * .049f - Z * .038f, V(.013f, .824f, .019f), AgedGold);
        for (int j = 0; j < 6; j++)
        {
            var mark = panel + V(-.051f, -.4f + j * .16f, .061f);
            car.Box(mark, V(.024f, .023f, .126f), j == 0 || j == 5 ? Frosted : Brass);
            car.Lens(mark - Z * .158f - X * .013f, -X, .016f, Cloth, 10);
        }
        var index = new RoverMesh();
        index.Box(Vector3.zero, V(.034f, .049f, .207f), AgedGold);
        index.Box(-X * .019f, V(.014f, .034f, .18f), Aqua);
        liftIndicator = Render(index, cabin, "Suite lift / live landing indicator");
        liftIndicator.localPosition = panel - X * .081f + U * .40f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = 8.26f + side * 1.272f;
            car.Box(V(x, .008f, -2.41f), V(.023f, .013f, 2.68f), Brass);
            car.Box(V(8.26f, .008f, -2.41f + side * 1.337f), V(2.545f, .013f, .023f), Brass);
        }
    }

    void BuildLift()
    {
        var frame = new RoverMesh();
        var car = new RoverMesh();
        var pane = new RoverMesh();
        foreach (float x in new[] { 6.63f, 9.95f })
        foreach (float z in new[] { -4.07f, -.73f })
        {
            frame.Box(V(x, 7.95f, z), V(.17f, 18.65f, .17f), Iron);
            frame.Bar(V(x + .04f, -.10f, z), V(x + .04f, 17.35f, z), .032f, Brass, 8);
        }
        for (int i = 0; i < 6; i++)
        {
            float y = .18f + 3.38f * i;
            frame.Box(V(8.29f, y, -4.08f), V(3.48f, .16f, .16f), Iron);
            frame.Box(V(8.29f, y, -.71f), V(3.48f, .16f, .16f), Iron);
            frame.Box(V(9.96f, y, -2.40f), V(.16f, .16f, 3.39f), Iron);
            if (i < 5)
            {
                frame.Bar(V(9.96f, y, -4.00f), V(9.96f, y + 3.38f, -.78f), .045f, Chrome, 8);
                frame.Bar(V(9.96f, y, -.78f), V(9.96f, y + 3.38f, -4), .045f, Chrome, 8);
            }
        }
        for (int j = 0; j < 2; j++)
        {
            float h = j * ApartmentFloor;
            foreach (int side in new[] { -1, 1 })
                frame.Box(V(6.69f, h + 1.34f, -2.4f + side * 1.27f), V(.30f, 2.66f, .25f), Brass);
            frame.Box(V(6.67f, h + 2.63f, -2.4f), V(.30f, .22f, 2.78f), Brass);
            frame.Box(V(6.08f, h - .085f, -2.4f), V(1.47f, .17f, 3.1f), Stone);
            frame.Box(V(6.65f, h + 1.24f, -.80f), V(.15f, .52f, .20f), Iron);
            frame.Lens(V(6.56f, h + 1.27f, -.80f), -X, .063f, Aqua, 16);
            Poster(frame, V(6.51f, h + 2.93f, -2.40f), -X, 1.37f, .45f, 5);
        }
        car.Box(V(8.29f, -.10f, -2.40f), V(3.14f, .20f, 3.08f), Stone);
        car.Box(V(8.29f, 2.78f, -2.40f), V(3.13f, .17f, 3.06f), Iron);
        car.Box(V(9.77f, 1.34f, -2.4f), V(.11f, 2.68f, 2.96f), Walnut);
        for (int j = 0; j < 23; j++)
            car.Box(V(9.68f, 1.33f, -3.77f + j * .124f), V(.078f, 2.61f, .041f), Oak);
        car.Box(V(8.29f, .51f, -3.87f), V(3.05f, 1.02f, .10f), Iron);
        car.Box(V(8.29f, .51f, -.93f), V(3.05f, 1.02f, .10f), Iron);
        for (int i = 0; i < 2; i++)
        {
            float z = i == 0 ? -3.87f : -.93f;
            pane.Face(
                V(6.78f, .98f, z),
                V(9.76f, .98f, z),
                V(9.76f, 2.68f, z),
                V(6.78f, 2.68f, z),
                i == 0 ? -Z : Z,
                Enamel
            );
            car.Bar(
                V(6.95f, .98f, z + (i == 0 ? .14f : -.14f)),
                V(9.62f, .98f, z + (i == 0 ? .14f : -.14f)),
                .035f,
                Brass,
                12
            );
            car.Box(V(8.3f, 2.66f, z), V(2.72f, .052f, .11f), Warm);
        }
        Poster(car, V(9.62f, 1.67f, -2.40f), -X, .72f, .46f, 10);
        car.Bar(V(9.51f, .99f, -3.6f), V(9.51f, .99f, -1.18f), .037f, Brass, 12);
        Render(frame, Root, "Saltglass / exposed lift shaft and bronze portals");
        cabin = Node(Root, "Saltglass / moving glass lift", Vector3.zero);
        FitLift(car);
        Render(car, cabin, "Lift / teak lining, handrails and lighting");
        Render(pane, cabin, "Lift / panoramic marine glazing", glazing);
        for (int j = 0; j < 2; j++)
        {
            int side = j * 2 - 1;
            Transform Door(Transform parent, string name, bool inner = false)
            {
                var panel = new RoverMesh();
                panel.Box(
                    Vector3.zero,
                    V(inner ? .10f : .12f, 2.48f, 1.12f),
                    inner ? Iron : Stucco
                );
                panel.Box(V(-.069f, .01f, -side * .44f), V(.032f, 2.33f, .031f), Brass);
                for (int k = 0; k < 3; k++)
                    panel.Box(
                        V(-.067f, -.66f + k * .066f, 0),
                        V(.018f, .013f, .94f),
                        inner ? Chrome : Oak
                    );
                return Render(panel, parent, name);
            }
            upperDoors[j] = Door(Root, "05 / landing sliding door");
            lowerDoors[j] = Door(Root, "Quay / landing sliding door");
            cabinDoors[j] = Door(cabin, "Lift / interior sliding door", true);
        }
        foreach (float z in new[] { -3.94f, -.85f })
            Block(V(8.33f, 8.45f, z), V(3.13f, 18.8f, .13f));
        Block(V(9.84f, 8.45f, -2.40f), V(.17f, 18.8f, 3.02f));
    }

    void BuildCurtains()
    {
        int count = 2 * Drops * Rows;
        curtainPoints = new Vector3[count];
        curtainNormals = new Vector3[count];
        var uv = new Vector2[count];
        var colors = new Color32[count];
        var surfaces = new List<Vector4>(count);
        var faces = new List<int>((Drops - 1) * (Rows - 1) * 12);
        for (int panel = 0; panel < 2; panel++)
        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Drops; col++)
        {
            int i = (panel * Rows + row) * Drops + col;
            uv[i] = new Vector2(col / (float)(Drops - 1), row / (float)(Rows - 1));
            colors[i] =
                row == Rows - 1 ? new Color32(223, 207, 174, 255) : new Color32(239, 230, 208, 255);
            surfaces.Add(new Vector4(.015f, .23f, .042f, 3));
            if (row == Rows - 1 || col == Drops - 1)
                continue;
            faces.Add(i);
            faces.Add(i + Drops);
            faces.Add(i + 1);
            faces.Add(i + 1);
            faces.Add(i + Drops);
            faces.Add(i + Drops + 1);
        }
        curtainMesh = Own(new Mesh { name = "Pleated linen / 72 moving, weighted folds" });
        curtainMesh.MarkDynamic();
        curtainMesh.vertices = curtainPoints;
        curtainMesh.normals = curtainNormals;
        curtainMesh.uv = uv;
        curtainMesh.colors32 = colors;
        curtainMesh.SetUVs(1, surfaces);
        curtainMesh.SetTriangles(faces, 0);
        Triangles += faces.Count / 3;
        curtainMesh.bounds = new Bounds(Room(-.42f, 1.64f, 5.12f), V(12.5f, 3.4f, .82f));
        var obj = Node(Root, "Suite 05 / working linen curtains", Vector3.zero);
        obj.gameObject.AddComponent<MeshFilter>().sharedMesh = curtainMesh;
        var renderer = obj.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = building;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
    }

    void UpdateCurtains(float time, float open, float weather)
    {
        if (curtainMesh == null)
            return;
        Sail(time);
        if (launch != null)
        {
            launch.localPosition = berth + U * (.09f * Mathf.Sin(time * .63f));
            launch.localRotation = Quaternion.Euler(
                1.8f * Mathf.Sin(time * .49f),
                -13,
                1.35f * Mathf.Cos(time * .72f)
            );
        }
        if (Mathf.Abs(open - previousCurtain) < .0003f && time - curtainTime < .095f)
            return;
        previousCurtain = open;
        curtainTime = time;
        float travel = 1 - Mathf.Pow(1 - open, 2.15f);
        for (int panel = 0; panel < 2; panel++)
        for (int row = 0; row < Rows; row++)
        for (int col = 0; col < Drops; col++)
        {
            float t = col / (float)(Drops - 1),
                v = row / (float)(Rows - 1),
                flap = 1 - v;
            float width = Mathf.Lerp(5.81f, .81f, travel);
            float a = (panel == 0 ? t : 1 - t);
            float x = panel == 0 ? -6.22f + t * width : 5.36f - (1 - t) * width;
            float phase =
                t * Mathf.PI * 18
                + .56f * flap * flap
                + .38f * Mathf.Sin(t * 13.4f + panel)
                + .31f * flap * Mathf.Sin(t * 10.9f);
            float amplitude =
                Mathf.Lerp(.068f, .121f, travel) * (1 + .20f * flap * Mathf.Cos(t * 8.3f));
            float pleat = Mathf.Sin(phase);
            float wind =
                flap
                * flap
                * (.022f + .073f * weather)
                * Mathf.Sin(t * 8f + time * 1.33f + panel * 2.3f);
            float z = 5.13f + pleat * amplitude + wind;
            float y =
                ApartmentFloor
                + .105f
                + 3.17f * v
                + flap * (.030f * Mathf.Cos(t * 44) + .055f * Mathf.Sin(a * 2.90f));
            int i = (panel * Rows + row) * Drops + col;
            curtainPoints[i] = V(x, y, z);
            float dzdx = Mathf.Cos(phase) * Mathf.PI * 18 * amplitude / width;
            curtainNormals[i] = V(dzdx, .048f * flap, -1).normalized;
        }
        curtainMesh.vertices = curtainPoints;
        curtainMesh.normals = curtainNormals;
    }
}
