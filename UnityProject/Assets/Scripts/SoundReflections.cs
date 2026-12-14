using UnityEngine;

// Single-channel obstruction atlas baked from the actual tower and dock volumes.
// Sampling it in the sea shader avoids a second render of the city on Metal.
internal sealed partial class CoastViaduct
{
    const int AtlasPixels = 512;
    const float AtlasSpan = 1536;
    static readonly Vector2 AtlasCenter = new Vector2(-320, 445);
    static readonly int Skyline = Shader.PropertyToID("_KestrelHeights"),
        SkylineParams = Shader.PropertyToID("_KestrelBasin"),
        SkylineFrame = Shader.PropertyToID("_KestrelFrame");
    Texture2D heightsAtlas;
    bool atlasBound;

    void BakeHeights()
    {
        var data = new byte[AtlasPixels * AtlasPixels];
        float metres = AtlasSpan / AtlasPixels;
        foreach (var b in volumes)
        {
            Vector2 p = (DawnportLayout.Coordinates(Planet, b.bottom) - AtlasCenter) / metres;
            p += Vector2.one * (AtlasPixels * 0.5f);
            if (p.x < -48 || p.y < -48 || p.x > AtlasPixels + 48 || p.y > AtlasPixels + 48)
                continue;
            byte top = (byte)
                Mathf.Clamp(
                    Mathf.RoundToInt(b.bottom.magnitude - radius + b.height - PlanetWater.SeaLevel),
                    0,
                    255
                );
            float shrink = (1 - b.taper * 0.66f) / metres;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(p.x - b.width * shrink));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(p.y - b.depth * shrink));
            int x1 = Mathf.Min(AtlasPixels, Mathf.CeilToInt(p.x + b.width * shrink));
            int z1 = Mathf.Min(AtlasPixels, Mathf.CeilToInt(p.y + b.depth * shrink));
            for (int y = z0; y < z1; y++)
            for (int x = x0; x < x1; x++)
            {
                int k = y * AtlasPixels + x;
                if (data[k] < top)
                    data[k] = top;
            }
        }
        heightsAtlas = Track(
            new Texture2D(AtlasPixels, AtlasPixels, TextureFormat.R8, false, true)
        );
        heightsAtlas.name = "Kestrel Sound / height over mean tide";
        heightsAtlas.wrapMode = TextureWrapMode.Clamp;
        heightsAtlas.LoadRawTextureData(data);
        heightsAtlas.Apply(false, true);
    }

    void SoundLight(bool active, int quality)
    {
        if (!active || heightsAtlas == null)
        {
            if (atlasBound)
            {
                Shader.SetGlobalVector(SkylineParams, Vector4.zero);
                Shader.SetGlobalTexture(Skyline, Texture2D.blackTexture);
            }
            atlasBound = false;
            return;
        }
        if (!atlasBound)
        {
            Shader.SetGlobalMatrix(
                SkylineFrame,
                Matrix4x4.Rotate(Quaternion.Inverse(DawnportLayout.Rotation))
            );
            Shader.SetGlobalTexture(Skyline, heightsAtlas);
        }
        atlasBound = true;
        Shader.SetGlobalVector(
            SkylineParams,
            new Vector4(AtlasCenter.x, AtlasCenter.y, radius, quality > 0 ? 1 / AtlasSpan : 0)
        );
    }
}
