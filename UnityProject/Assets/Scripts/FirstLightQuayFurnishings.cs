using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class FirstLightQuay
{
    const string FurniturePath = "FirstLight/Furnishings/";
    Material leatherAndWood,
        foliage;

    Material FurnitureFinish(bool cutout)
    {
        var material = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        material.name = cutout
            ? "Saltglass / waxed foliage and glazed clay"
            : "Saltglass / worn hide, wood and hardware";
        material.SetTexture(
            "_BaseMap",
            Resources.Load<Texture2D>(FurniturePath + "SaltglassUpholstery")
        );
        material.SetTexture(
            "_BumpMap",
            Resources.Load<Texture2D>(FurniturePath + "SaltglassTangent")
        );
        var mask = Resources.Load<Texture2D>(FurniturePath + "SaltglassFinishes");
        material.SetTexture("_OcclusionMap", mask);
        material.SetTexture("_MetallicGlossMap", mask);
        material.SetFloat("_Smoothness", cutout ? .64f : .58f);
        material.SetFloat("_BumpScale", .85f);
        material.SetFloat("_OcclusionStrength", .85f);
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_OCCLUSIONMAP");
        if (cutout)
        {
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", .48f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetOverrideTag("RenderType", "TransparentCutout");
        }
        return material;
    }

    void PlaceFurnishing(string model, Vector3 floor, float width, float yaw, bool cutout = false)
    {
        var prefab = Resources.Load<GameObject>(FurniturePath + model);
        var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
        var piece = new GameObject(model);
        piece.transform.SetParent(Root, false);
        var spin = Quaternion.Euler(0, yaw, 0);
        float scale = width / mesh.bounds.size.x;
        var foot = mesh.bounds.center;
        foot.y = mesh.bounds.min.y;
        piece.transform.localRotation = spin;
        piece.transform.localPosition = floor - spin * (scale * foot);
        piece.transform.localScale = Vector3.one * scale;
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        if (cutout && !foliage)
            foliage = FurnitureFinish(true);
        if (!cutout && !leatherAndWood)
            leatherAndWood = FurnitureFinish(false);
        renderer.sharedMaterial = cutout ? foliage : leatherAndWood;
        renderer.receiveShadows = true;
        renderer.shadowCastingMode = cutout ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
    }

    void ReadingRoom(RoverMesh m)
    {
        // Retired tide charts, hydrophone records and a reading light make this an
        // inhabited apartment. The narrow console sits under the existing wall print.
        var p = Room(5.04f, 0, 1.51f);
        Block(p + U * .43f, V(.65f, .88f, 3.37f));
        m.Box(p + U * .76f, V(.65f, .071f, 3.36f), Walnut);
        m.Box(p + U * .31f, V(.63f, .054f, 3.30f), Walnut);
        m.Box(p + V(.28f, .54f, 0), V(.06f, .42f, 3.25f), Ink);
        for (int k = 0; k < 4; k++)
        {
            float z = -1.61f + k * 1.07f;
            m.Box(p + V(0, .535f, z), V(.61f, .44f, .045f), Oak);
            for (int s = -1; s <= 1; s += 2)
                m.Bar(p + V(s * .25f, .043f, z), p + V(s * .224f, .305f, z), .030f, Brass, 9);
        }
        for (int j = 0; j < 15; j++)
        {
            float thickness = .028f + .016f * (j % 3);
            float z = -1.45f + j * .061f;
            m.Box(
                p + V(-.047f, .492f, z),
                V(.41f, .31f, thickness),
                j % 3 == 0 ? Clay
                    : j % 3 == 1 ? Storm
                    : Cloth,
                Quaternion.Euler(j == 14 ? -9 : 0, 0, 0)
            );
        }
        Book(m, p + V(-.021f, .81f, 1.11f), .49f, .35f, 6, Clay);
        Book(m, p + V(-.053f, .88f, 1.15f), .42f, .33f, -3, DarkCloth);
        var lamp = p + V(-.02f, .804f, -1.15f);
        m.Turned(
            lamp,
            new[] { new Vector2(.17f, 0), new Vector2(.174f, .025f), new Vector2(.087f, .046f) },
            36,
            Brass
        );
        m.Bar(lamp + U * .045f, lamp + U * .43f, .021f, Brass, 16);
        m.Turned(
            lamp + U * .37f,
            new[]
            {
                new Vector2(.201f, 0),
                new Vector2(.214f, .018f),
                new Vector2(.128f, .29f),
                new Vector2(.12f, .31f),
            },
            48,
            Cloth
        );
        m.Turned(
            lamp + U * .369f,
            new[] { new Vector2(.198f, 0), new Vector2(.203f, .012f) },
            40,
            Brass
        );
        PlaceFurnishing("ParlourPlant", p + V(-.05f, .802f, .27f), .27f, 140, true);
    }
}
