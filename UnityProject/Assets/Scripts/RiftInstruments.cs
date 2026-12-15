using UnityEngine;

// A rotating compass would imply a heading. These two fixed marks instead
// distinguish the pilot's eclipse meter from a creature's remaining health.
public sealed partial class DefenseGame
{
    Texture2D pilotMark,
        quarryMark,
        flightFeather;
    static readonly Color huntGlass = new Color(.012f, .03f, .048f, .91f);
    static readonly Color huntTrack = new Color(.094f, .131f, .142f, .93f);

    static Texture2D DialTexture(string title, int w, int h, Color32[] pixels)
    {
        var dial = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
        {
            name = title,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        dial.SetPixels32(pixels);
        dial.Apply(true, true);
        return dial;
    }

    static Texture2D MakeInsignia(bool pilot)
    {
        const int side = 192;
        var pixels = new Color32[side * side];
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            float u = Mathf.Abs((x + .5f) / 96 - 1),
                v = (y + .5f) / 96 - 1;
            float radius = Mathf.Sqrt(u * u + v * v);
            float angle = Mathf.Atan2(v, u);
            float marks = Mathf.Cos(angle * 32);
            float d = Mathf.Abs(radius - .84f) - .011f;
            if (marks > .52f)
                d = Mathf.Min(d, Mathf.Abs(radius - .783f) - .028f);
            if (pilot)
            {
                // Negative space between the two hull plates forms the prow.
                float plate = Mathf.Max(
                    Mathf.Abs(u + .51f * v - .296f) - .061f,
                    Mathf.Abs(v - .071f) - .496f
                );
                plate = Mathf.Max(plate, .027f - u);
                float inset = Mathf.Max(u * .71f + Mathf.Abs(v + .22f) * .48f - .14f, .0f - u);
                float crescent = Mathf.Max(Mathf.Abs(radius - .621f) - .027f, .237f - u);
                d = Mathf.Min(d, Mathf.Min(crescent, Mathf.Min(plate, inset)));
            }
            else
            {
                float tooth = Mathf.Max(
                    Mathf.Abs(u - .317f - .393f * v) - .057f,
                    Mathf.Abs(v + .091f) - .492f
                );
                float spine = Mathf.Max(.026f - u, Mathf.Abs(v + .391f - .637f * u) - .064f);
                float hook = Mathf.Max(spine, u - .512f);
                float star = u + Mathf.Abs(v - .208f) * .51f - .151f;
                d = Mathf.Min(d, Mathf.Min(tooth, Mathf.Min(star, hook)));
            }
            pixels[x + side * y] = new Color32(
                255,
                255,
                255,
                (byte)(255 * Mathf.Clamp01(.5f - d * 83))
            );
        }
        return DialTexture(pilot ? "Pilgrim / pilot" : "Pilgrim / hunt", side, side, pixels);
    }

    void PrepareInstruments()
    {
        if (pilotMark)
            return;
        pilotMark = MakeInsignia(true);
        quarryMark = MakeInsignia(false);
        var ink = new Color32[256 * 64];
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 256; x++)
        {
            var u = Mathf.Clamp01(Mathf.Min(x, 255 - x) / 43f);
            var v = Mathf.Clamp01(Mathf.Min(y, 63 - y) / 16f);
            ink[x + y * 256] = new Color32(255, 255, 255, (byte)(255 * u * v * (2 - u) * (2 - v)));
        }
        flightFeather = DialTexture("Hunt / edge falloff", 256, 64, ink);
    }

    void ClearInstruments()
    {
        if (pilotMark)
            Destroy(pilotMark);
        if (quarryMark)
            Destroy(quarryMark);
        if (flightFeather)
            Destroy(flightFeather);
    }

    void ShadeFlight(Rect area, float strength = 1)
    {
        GUI.color = new Color(.012f, .021f, .039f, strength * .857f).linear;
        GUI.DrawTexture(area, flightFeather);
        GUI.color = Color.white;
    }

    void HuntMark(Vector2 anchor, float side, bool pilot, Color ink)
    {
        var box = new Rect(anchor.x - side * .5f, anchor.y - side * .5f, side, side);
        GUI.color = ink.linear;
        GUI.DrawTexture(box, pilot ? pilotMark : quarryMark);
        GUI.color = Color.white;
    }

    void EnergyTrack(
        float left,
        float y,
        float width,
        float height,
        float fraction,
        Color ink,
        int ticks
    )
    {
        float length = Mathf.Clamp01(fraction) * width;
        VBox(new Rect(left - 1, y - 1, width + 2, height + 2), huntGlass);
        VBox(new Rect(left, y, width, height), huntTrack);
        if (length > 0)
        {
            VBox(new Rect(left, y, length, height), ink);
            VBox(new Rect(left, y, length, 1.2f), new Color(1, 1, 1, .46f));
            VBox(new Rect(left + length - 1, y - 1.6f, 2, height + 3.2f), fieldIvory);
        }
        for (int i = 1; i < ticks; i++)
            VBox(new Rect(left + i * width / ticks, y, 2, height), huntGlass);
    }
}
