using UnityEngine;

public sealed partial class CivilizationScene
{
    // Orthographic reference plates preserve ratios regardless of perspective.
    // Reference objects live only on the shipwright camera's layer.
    void ReferencePreview(int page)
    {
        void Disc(string name, float diameter, Vector3 center, Material material)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = name;
            body.layer = 28;
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(previewModel, false);
            body.transform.localScale = Vector3.one * diameter;
            body.transform.localPosition = center;
            body.GetComponent<Renderer>().sharedMaterial = material;
        }
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = 18;
        previewCamera.transform.position = previewRoot.position + Vector3.back * 80;
        previewCamera.transform.rotation = Quaternion.identity;
        if (page == 1)
        {
            Disc("Solace / 1 solar diameter", 29, new Vector3(-2, 0, 0), art.star);
            Disc(
                "Earth diameter",
                29 * (float)(DysonScale.EarthKm / DysonScale.SunKm),
                new Vector3(15.7f, 0, 0),
                art.cyan
            );
        }
        else if (page == 2)
        {
            Disc("Earth reference", 21, new Vector3(-8, 0, 0), art.porcelain);
            // Project one subdivision of a survey field against a planet.
            float edge =
                21 * (float)(DysonScale.OrbitKm * .052 / 4 / 32 / (2 * DysonScale.EarthKm));
            var field = new GameObject("Collector tile reference").transform;
            field.SetParent(previewModel, false);
            field.localPosition = Vector3.right * 12;
            var batch = new FrontierArt.Batch();
            for (int i = 0; i < 12; i++)
            for (int j = 0; j < 12; j++)
                batch.Box(
                    new Vector3((i - 5.5f) * edge / 12, (j - 5.5f) * edge / 12, 0),
                    new Vector3(edge / 12.5f, edge / 12.5f, .08f),
                    7
                );
            for (int i = 0; i <= 4; i++)
                batch.Box(
                    new Vector3((i - 2) * edge / 4, 0, -.08f),
                    new Vector3(.085f, edge, .12f),
                    5
                );

            art.Render(field, batch, "Collector tile / 32 subdivisions");
            foreach (var t in field.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 28;
        }
        else
        {
            previewCamera.orthographicSize = 37;
            var stack = art.Rocket(previewModel, 28);
            var hull = art.Hull(previewModel, 0, previewPaint, 28);
            hull.rotation = Quaternion.Euler(0, 90, 0);
            var crew = new GameObject("Suited pilot / reference").transform;
            crew.SetParent(previewModel, false);
            CrewMotion.Create(crew);
            SizeReference(stack, 58, -27, -24);
            SizeReference(hull, 24, 5, -24);
            SizeReference(crew, 1.8f, 24, -24);
        }
    }

    void SizeReference(Transform model, float meters, float center, float floor)
    {
        foreach (var tr in model.GetComponentsInChildren<Transform>(true))
            tr.gameObject.layer = 28;
        bool first = true;
        var bounds = new Bounds();
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || renderer is ParticleSystemRenderer || renderer is LineRenderer)
                continue;
            if (first)
                bounds = renderer.bounds;
            else
                bounds.Encapsulate(renderer.bounds);
            first = false;
        }
        if (first)
            return;
        float factor = meters / Mathf.Max(.01f, bounds.size.x, bounds.size.y, bounds.size.z);
        Vector3 relative = bounds.center - model.position;
        model.localScale *= factor;
        model.localPosition =
            new Vector3(center, floor + bounds.extents.y * factor, 0) - relative * factor;
    }
}
