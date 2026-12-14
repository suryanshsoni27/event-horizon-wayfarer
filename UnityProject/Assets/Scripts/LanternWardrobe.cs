using UnityEngine;

// Materials are shared by outfit and complexion. The exchange keeper has the sole personalized face.
internal sealed class LanternWardrobe : System.IDisposable
{
    static readonly Color32[] Thread =
    {
        new Color32(49, 96, 105, 255),
        new Color32(196, 82, 55, 255),
        new Color32(235, 189, 108, 255),
        new Color32(182, 116, 72, 255),
        new Color32(87, 121, 155, 255),
        new Color32(161, 73, 89, 255),
        new Color32(196, 175, 134, 255),
        new Color32(62, 121, 112, 255),
        new Color32(115, 98, 148, 255),
        new Color32(211, 133, 43, 255),
        new Color32(96, 98, 70, 255),
        new Color32(103, 128, 140, 255),
    };
    readonly Material[] outerwear = new Material[Thread.Length],
        packCoats = new Material[Thread.Length],
        trousers = new Material[3],
        complexion = new Material[5],
        hair = new Material[4];
    readonly Material eyes,
        rubber;
    readonly Shader people = Resources.Load<Shader>("DawnportPeople");

    Material Fabric(Color a, Color b, int style)
    {
        var finish = new Material(people);
        finish.SetFloat("_Mode", style);
        finish.SetColor("_BaseColor", a);
        finish.SetColor("_Accent", b);
        return finish;
    }

    public LanternWardrobe()
    {
        var library = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        eyes = new Material(Resources.Load<Shader>("DawnportPeople"));
        eyes.SetFloat("_Mode", -5);
        eyes.SetColor("_BaseColor", new Color(.356f, .231f, .125f));
        rubber = Fabric(new Color(0.143f, 0.14f, 0.13f), new Color(0.31f, 0.28f, 0.21f), 3);
        var hairColours = new[]
        {
            new Color(0.81f, 0.72f, 0.64f),
            new Color(1.65f, 1.10f, 0.70f),
            new Color(1.48f, 1.43f, 1.19f),
            new Color(1.58f, 1.52f, 1.38f),
        };
        for (int i = 0; i < hair.Length; i++)
        {
            var cut = hair[i] = new Material(lit);
            cut.SetTexture("_BaseMap", Resources.Load<Texture2D>("FirstLight/SennCoils"));
            cut.SetTexture("_BumpMap", Resources.Load<Texture2D>("FirstLight/SennCoilsNormal"));
            cut.SetFloat("_Cull", 0);
            cut.SetColor("_BaseColor", hairColours[i]);
            cut.EnableKeyword("_NORMALMAP");
            cut.SetFloat("_Smoothness", 0.32f);
        }
        for (int i = 0; i < complexion.Length; i++)
        {
            bool female = i % 2 == 1;
            var skin = complexion[i] = new Material(people);
            skin.SetTexture(
                "_BaseMap",
                i >= 2
                    ? (female ? library.skinFemaleDeep : library.skinMaleDeep)
                    : (female ? library.skinFemale : library.skinMale)
            );
            skin.SetTexture("_BumpMap", female ? library.normalFemale : library.normalMale);
            if (i == 4)
                skin.SetFloat("_Mode", -1);
        }
        for (int i = 0; i < Thread.Length; i++)
        {
            var accent = Color.Lerp(
                Thread[(i + 5) % Thread.Length],
                new Color(0.95f, 0.86f, 0.72f),
                0.36f
            );
            outerwear[i] = Fabric(Thread[i], accent, i % 4 == 0 ? 1 : 4 + i % 3);
        }
        outerwear[0].SetFloat("_Mode", 7);
        outerwear[0].SetTexture("_Livery", Resources.Load<Texture2D>("FirstLight/ExchangeUniform"));
        outerwear[0].SetColor("_BaseColor", new Color(0.165f, 0.287f, 0.311f));
        outerwear[0].SetColor("_Accent", new Color(0.424f, 0.527f, 0.494f));
        trousers[0] = Fabric(new Color(0.215f, 0.236f, 0.26f), new Color(0.39f, 0.403f, 0.39f), 2);
        trousers[1] = Fabric(
            new Color(0.396f, 0.339f, 0.275f),
            new Color(0.59f, 0.497f, 0.351f),
            2
        );
        trousers[2] = Fabric(
            new Color(0.213f, 0.304f, 0.316f),
            new Color(0.391f, 0.423f, 0.406f),
            2
        );
        for (int i = 0; i < outerwear.Length; i++)
            outerwear[i].SetColor("_Hem", trousers[i % 3].GetColor("_BaseColor"));
    }

    public DawnportCrowd.Rig Dress(
        Transform parent,
        string name,
        int id,
        LanternDuty duty,
        int slot
    )
    {
        int skin =
            duty == LanternDuty.Dispatcher
                ? 4
                : (DawnportWorkwear.Female(id) ? 1 : 0) + ((slot + slot / 3) % 2) * 2;
        int tint =
            duty == LanternDuty.Dispatcher || id == 74 || id == 67
                ? 0
                : (id / 5 + slot) % hair.Length;
        int outfit = slot == 0 ? 0 : 1 + (slot - 1) % (outerwear.Length - 1);
        var coat = outerwear[outfit];
        if (duty == LanternDuty.Shopper || duty == LanternDuty.Commuter)
        {
            if (!packCoats[outfit])
            {
                var fitted = packCoats[outfit] = new Material(coat);
                fitted.SetFloat("_Pack", 1);
            }
            coat = packCoats[outfit];
        }
        var rig = new DawnportCrowd.Rig(
            parent,
            id,
            coat,
            complexion[skin],
            rubber,
            eyes,
            hair[tint],
            seated: duty == LanternDuty.Passenger,
            trousers: trousers[(id + slot) % trousers.Length],
            duty: duty
        );
        rig.Root.name = name + " / " + duty;
        return rig;
    }

    public void Dispose()
    {
        foreach (var item in outerwear)
            Object.Destroy(item);
        foreach (var item in packCoats)
            if (item)
                Object.Destroy(item);
        foreach (var item in trousers)
            Object.Destroy(item);
        foreach (var item in complexion)
            Object.Destroy(item);
        foreach (var item in hair)
            Object.Destroy(item);
        Object.Destroy(eyes);
        Object.Destroy(rubber);
    }
}
