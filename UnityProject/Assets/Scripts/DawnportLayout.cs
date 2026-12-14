using UnityEngine;

// All locations are in meters on a tangent plane. The native terrain still supplies the elevation.
public static class DawnportLayout
{
    public static readonly Vector3 Up = new Vector3(-.030f, 1, -.014f).normalized;
    public static readonly Vector3 Forward = PlanetExpedition.SurfaceTangent(
        Up,
        new Vector3(1, 0, .8f)
    );
    public static readonly Vector3 Right = Vector3.Cross(Up, Forward);
    public static readonly Quaternion Rotation = Quaternion.LookRotation(Forward, Up);
    public static readonly Vector2 LandingPad = new Vector2(0, 116);
    public static readonly Vector2 NoticeBoard = new Vector2(-8.4f, 86);
    public static readonly Vector2 Exchange = new Vector2(-14, 57);
    public static readonly Vector2 Garage = new Vector2(16, 72);

    public static Vector3 Ground(PlanetExpedition.Planet planet, Vector2 position, float height = 0)
    {
        Vector3 normal = Direction((float)planet.body.radius, position);
        float terrain = PlanetExpedition.Height(normal, planet.body.seed, planet.body.radius);
        return normal * ((float)planet.body.radius + terrain + height);
    }

    public static Vector3 Direction(float radius, Vector2 position)
    {
        return (Up * radius + Right * position.x + Forward * position.y).normalized;
    }

    public static Vector2 Coordinates(PlanetExpedition.Planet planet, Vector3 local)
    {
        float scale = (float)planet.body.radius / Mathf.Max(1, Vector3.Dot(local, Up));
        return new Vector2(Vector3.Dot(local, Right), Vector3.Dot(local, Forward)) * scale;
    }

    public static bool Near(PlanetExpedition.Planet planet, Vector3 local, float distance)
    {
        return planet != null
            && planet.key == "HOME"
            && (local - Ground(planet, new Vector2(0, 42))).sqrMagnitude < distance * distance;
    }

    public static bool InDistrict(Vector2 p, float margin = 0)
    {
        return Mathf.Abs(p.x) < 55 + margin && p.y > -46 - margin && p.y < 101 + margin;
    }

    public static bool Reserves(PlanetExpedition.Planet planet, Vector3 local, float radius)
    {
        if (planet.key != "HOME" || Vector3.Dot(local, Up) < planet.body.radius * .89)
            return false;
        Vector2 p = Coordinates(planet, local);
        return GlassCoast.Reserved(p, radius)
            || FirstLightQuay.Reserved(p, radius)
            || DawnportRallyCourse.Reserved(p, radius)
            || InDistrict(p, radius + 4)
            || (p - LandingPad).sqrMagnitude < (20 + radius) * (20 + radius)
            || Mathf.Abs(p.x) < 9 + radius && p.y > 94 && p.y < 145 + radius;
    }

    public static Vector3 ExpeditionAnchor(PlanetExpedition.Planet planet, Vector3 local)
    {
        if (planet.key != "HOME" || !Near(planet, local, 167))
            return local;
        Vector2 p = Coordinates(planet, local);
        return p.y > 144 ? local : Ground(planet, new Vector2(0, 146), 1.15f);
    }

    public static void PaintTerrain(Material material)
    {
        var pavement = Resources.Load<Texture2D>("Surfaces/dawnport_pavement_v1");
        if (pavement == null)
            return;
        material.SetFloat("_Dawnport", 1);
        material.SetVector("_PortUp", Up);
        material.SetVector("_PortRight", Right);
        material.SetVector("_PortForward", Forward);
        material.SetTexture("_PortPaving", pavement);
        material.SetTexture(
            "_PortHeadland",
            Resources.Load<Texture2D>("Surfaces/dawnport_headland")
        );
    }
}
