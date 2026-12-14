using UnityEngine;
using static GlassCoast;

public sealed partial class DefenseGame
{
    Texture2D driveMap;
    const int MapSide = 288;
    int mapTarget = -1,
        mapFrom = -1,
        mapLink = -1,
        mapVisited = -1;

    static Vector2 Plot(Vector2 p) => new Vector2((p.x + 1700) * .105f, (p.y + 1030) * .105f);

    void ClearRoadMap()
    {
        if (driveMap)
            Destroy(driveMap);
        driveMap = null;
        mapTarget = mapFrom = mapLink = mapVisited = -1;
    }

    void RoadMap(Hit hit, int to)
    {
        var state = Travel;
        if (
            mapTarget == state.target
            && mapFrom == to
            && mapLink == hit.Id
            && mapVisited == state.visited
            && driveMap
        )
            return;
        mapTarget = state.target;
        mapFrom = to;
        mapLink = hit.Id;
        mapVisited = state.visited;
        if (!driveMap)
            driveMap = new Texture2D(MapSide, MapSide, TextureFormat.RGBA32, false)
            {
                name = "Pelagos road chart",
                wrapMode = TextureWrapMode.Clamp,
            };
        Color32[] pixels = new Color32[MapSide * MapSide];
        void Disc(Vector2 position, float r, Color32 ink)
        {
            for (int y = (int)(position.y - r - 1); y <= position.y + r + 1; y++)
            for (int x = (int)(position.x - r - 1); x <= position.x + r + 1; x++)
            {
                if (x < 0 || x >= MapSide || y < 0 || y >= MapSide)
                    continue;
                float d = (new Vector2(x, y) - position).magnitude;
                if (d > r + .5f)
                    continue;
                int index = y * MapSide + x;
                pixels[index] = Color32.Lerp(pixels[index], ink, Mathf.Clamp01(r + .5f - d));
            }
        }
        void Line(int i, bool active)
        {
            var road = Links[i];
            var ink = active ? new Color32(61, 230, 216, 255) : new Color32(92, 127, 146, 255);
            foreach (var p in road.Path)
                Disc(Plot(p), active ? 2.25f : 1.29f, ink);
        }
        for (int i = 0; i < Links.Length; i++)
            Line(i, false);
        Line(hit.Id, true);
        for (int i = 0; i < Stops.Length && to != state.target; i++)
        {
            int next = Next(to, state.target);
            if (next < 0)
                break;
            Line(next, true);
            to = Links[next].Other(to);
        }
        for (int i = 0; i < Stops.Length; i++)
        {
            Vector2 p = Plot(Stops[i].Point);
            Disc(p, 4.88f, new Color32(8, 22, 29, 255));
            Disc(
                p,
                3.2f,
                (state.visited & (1 << i)) != 0
                    ? new Color32(74, 232, 212, 255)
                    : new Color32(226, 233, 226, 255)
            );
        }
        Disc(Plot(Stops[state.target].Point), 6, new Color32(255, 156, 48, 255));
        driveMap.SetPixels32(pixels);
        driveMap.Apply(false);
    }

    bool DrawGlassDrive()
    {
        if (DrawGlassSky())
            return true;
        if (
            !OnCoast
            || paused
            || outcome != ""
            || HelmetPhotoUI.BlocksControls
            || civilFilmCamera
            || coastCleanCapture
            || AtCoastGrid()
        )
            return false;
        if (!causeway.Locate(Pos(player), out var hit))
        {
            if (GlassSession)
                FlightText(
                    new Rect(70, 720, 525, 34),
                    PadMode ? "D-pad up   Return to Tidegate" : "R   Return to Tidegate",
                    22,
                    fieldAmber,
                    true
                );
            return false;
        }
        if (!GlassSession && hit.Gap > 18)
            return false;
        var state = Travel;
        int target = state.target;
        int node = hit.Towards(target);
        int sign = node == hit.Road.A ? -1 : 1;
        float untilTurn = sign == 1 ? hit.Road.Length - hit.S : hit.S;
        float remaining = untilTurn + Distance(node, target);
        Vector2 heading = new Vector2(
            Vector3.Dot(ShipForward, DawnportLayout.Right),
            Vector3.Dot(ShipForward, DawnportLayout.Forward)
        ).normalized;
        Vector2 approach = sign * hit.Road.Tangent(hit.S);
        Vector2 position = causeway.Chart(Pos(player));
        bool reverse = Vector2.Dot(heading, approach) < -.32f;
        string cue = reverse ? "Turn around" : "Continue";
        if (!reverse && node != target && untilTurn < 140)
        {
            var next = Links[Next(node, target)];
            var exit = next.A == node ? next.Tangent(1) : -next.Tangent(next.Length - 1);
            float angle = Vector2.SignedAngle(approach, exit);
            cue =
                (
                    Mathf.Abs(angle) < 30 ? "Straight"
                    : angle > 0 ? "Left"
                    : "Right"
                )
                + " in "
                + Mathf.RoundToInt(untilTurn)
                + " m";
        }
        int dock = NearbyStop(position);
        bool parked = Vel(player).magnitude < 1.5f;
        if (dock == target)
            cue = "Arrived";
        RoadMap(hit, node);
        var card = new Color(.025f, .074f, .095f, .88f);
        var amber = fieldAmber;
        const int size = 224;
        const float left = 37,
            bottom = 955;
        VBox(new Rect(left, bottom - size, size, size), card);
        GUI.DrawTexture(new Rect(left, bottom - size, size, size), driveMap);
        Vector2 dot = Plot(position) * size / MapSide;
        dot = new Vector2(left + dot.x, bottom - dot.y);
        var saved = GUI.matrix;
        GUI.matrix =
            saved
            * Matrix4x4.TRS(
                new Vector3(dot.x, dot.y, 0),
                Quaternion.Euler(0, 0, Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg),
                Vector3.one
            );
        dot = Vector2.zero;
        VBox(new Rect(dot.x - 5, dot.y - 6, 10, 13), Color.white);
        VBox(new Rect(dot.x - 2.5f, dot.y - 11, 5, 6), Color.white);
        GUI.matrix = saved;
        VBox(new Rect(37, 40, 392, 112), card);
        VBox(new Rect(37, 40, 4, 112), coastMint);
        FlightText(
            new Rect(57, 49, 356, 26),
            state.origin >= 0
                ? Stops[state.origin].Cargo.ToUpperInvariant() + "   /   EXPRESS"
                : "GLASS COAST    /    " + state.Seen + " OF " + Stops.Length + " STOPS",
            17,
            coastMint,
            true
        );
        FlightText(new Rect(56, 74, 344, 46), Stops[target].Name, 33, fieldIvory, true);
        string length =
            remaining >= 1000
                ? (remaining / 1000).ToString("F1") + " km"
                : Mathf.RoundToInt(remaining) + " m";
        FlightText(new Rect(57, 117, 352, 30), cue + "     /     " + length, 19, fieldIce);
        if (state.origin >= 0)
        {
            VBox(new Rect(37, 156, 392, 43), card);
            FlightText(
                new Rect(57, 164, 360, 30),
                state.elapsed < state.limit
                    ? "Bonus window   "
                        + Mathf.CeilToInt(state.limit - state.elapsed)
                        + " s    /    +30 alloy"
                    : "Base payment still available",
                19,
                amber,
                true
            );
        }
        float speed = Vel(player).magnitude * 3.6f;
        VBox(new Rect(1304, 836, 255, 119), card);
        FlightText(
            new Rect(1324, 845, 214, 32),
            CoastModels[state.car].ToUpperInvariant()
                + "   /   "
                + (state.metres * .001f).ToString("F1")
                + " KM",
            18,
            coastMint,
            true
        );
        FlightText(
            new Rect(1320, 864, 134, 70),
            Mathf.RoundToInt(speed).ToString(),
            59,
            fieldIvory,
            true
        );
        FlightText(new Rect(1451, 893, 100, 34), "KM/H", 20, fieldIvory, true);
        VBox(
            new Rect(1324, 936, 215 * Mathf.Clamp01(speed / 3.6f / GearLimit[state.car]), 4),
            amber
        );
        string hint = PadMode
            ? "R2 Drive     L2 Reverse     Cross Brake     R3 View"
            : "W Drive     S Reverse     Space Brake     V View";
        if (parked)
            hint += PadMode ? "     Square Change car" : "     X Change car";
        else
            hint += PadMode ? "     Up Recover" : "     R Recover";
        if (dock >= 0 && (state.origin < 0 || dock == target))
        {
            string verb =
                state.origin < 0
                    ? "Collect "
                        + Stops[dock].Cargo.ToLowerInvariant()
                        + " for "
                        + Stops[DispatchTo[dock]].Name
                    : "Deliver " + Stops[state.origin].Cargo.ToLowerInvariant();
            if (parked)
                hint =
                    (PadMode ? "R1   " : "E   ")
                    + verb
                    + (PadMode ? "        Square   Change car" : "        X   Change car");
            else
                hint = "Stop at " + Stops[dock].Name + "    /    " + verb;
        }
        if (parked && dock >= 0)
            hint += PadMode ? "        L1   Observatory" : "        F7   Observatory";
        if (GlassSession && !parked)
            hint += PadMode ? "     Circle Sky" : "     F3 Sky";
        VBox(new Rect(363, 908, 872, 47), card);
        FlightText(
            new Rect(369, 912, 860, 37),
            hint,
            19,
            fieldIvory,
            false,
            TextAnchor.MiddleCenter
        );
        if (routeMessageTime > 0 || state.origin < 0)
        {
            string note =
                routeMessageTime > 0
                    ? routeMessage
                    : (PadMode ? "D-pad left / right" : "Comma / period")
                        + "    Select destination";
            VBox(new Rect(490, 856, 618, 41), card);
            FlightText(
                new Rect(493, 858, 612, 36),
                note,
                18,
                routeMessageTime > 0 ? amber : fieldIce,
                true,
                TextAnchor.MiddleCenter
            );
        }
        return true;
    }
}
