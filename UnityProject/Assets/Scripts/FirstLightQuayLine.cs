using UnityEngine;

public sealed partial class FirstLightQuay
{
    const float LineDeck = 11.24f,
        StopX = -17.4f,
        WorksX = -132;
    public static readonly Vector3 LanternStop = V(-13.4f, PlazaLevel, -29.4f),
        WorksStop = V(WorksX, LineDeck, -29.3f),
        GalleryEntry = V(WorksX, LineDeck, -33.02f),
        Annealer = V(WorksX, LineDeck, -40.7f);
    public float BoardingCarX => westCar.localPosition.x;
    public Vector3 RiderFeet { get; private set; }
    public Vector3 DayaFeet { get; private set; }
    public Vector2 DayaWalking { get; private set; }
    public float DayaWalkSpeed { get; private set; }
    public float DayaStride { get; private set; }
    public bool LineActive { get; private set; }
    Transform upperLift,
        ovenRack,
        mandrel;
    readonly Transform[] lineDoors = new Transform[2];
    readonly Transform[] firedGlass = new Transform[3];
    Material worksMaterial;
    float lastArrival,
        walkingDistance;

    static bool InGlassworks(Vector3 local) =>
        Mathf.Abs(local.y - LineDeck) < 1.8f
        && Mathf.Abs(local.x - WorksX) < 16.5f
        && local.z >= -49.45f
        && local.z <= -27.89f;

    static float StepTime(float start, float finish, float t) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, finish, t));

    void TramPose(float x, float open)
    {
        westCar.localPosition = V(x, TrackHeight, TrackZ);
        lineDoors[0].localPosition = -X * (.36f + .72f * open);
        lineDoors[1].localPosition = X * (.36f + .72f * open);
    }

    public void SetTram(FirstLightVoyage f)
    {
        LineActive = f.tramLeg != 0;
        if (!LineActive)
        {
            lastArrival = clock;
            TramPose(StopX, 0);
            upperLift.localPosition = V(StopX, PlazaLevel, -29.4f);
            return;
        }
        bool returning = f.tramLeg == 3;
        float t =
            f.AtGlassworks ? FirstLightVoyage.LineDuration
            : returning ? FirstLightVoyage.LineDuration - f.tramSeconds
            : f.tramSeconds;
        float ride = StepTime(6.90f, 18.70f, t);
        float board = StepTime(4.68f, 6.40f, t);
        float enter = StepTime(0, 1.75f, t);
        float climb = StepTime(1.80f, 4.60f, t);
        float exit = StepTime(19.20f, FirstLightVoyage.LineDuration, t);
        float liftHeight = Mathf.Lerp(PlazaLevel, LineDeck, climb);
        upperLift.localPosition = V(StopX, liftHeight, -29.4f);
        float pickup = returning ? StopX : Mathf.Lerp(f.boardingFrom, StopX, StepTime(0, 4f, t));
        float car = Mathf.Lerp(pickup, WorksX, ride);
        float open =
            StepTime(4.05f, 4.70f, t) - StepTime(6.42f, 6.89f, t) + StepTime(18.71f, 19.20f, t);
        TramPose(car, open);
        Vector3 passenger = V(car + .34f, LineDeck, TrackZ - .34f);
        Vector3 start = returning ? LanternStop : f.tramEntry;
        var lift = upperLift.localPosition;
        var rider = Vector3.Lerp(start, lift + X * .36f - Z * .48f, enter);
        rider = Vector3.Lerp(rider, passenger, board);
        RiderFeet = Vector3.Lerp(rider, returning ? f.tramEntry : GalleryEntry, exit);

        // At the works Daya crosses the gallery to operate the press. Compute the motion
        // in the cabin's own frame so the car's speed never contributes to her gait.
        var companion = Vector3.Lerp(
            V(-15.39f, PlazaLevel, -30.32f),
            lift - X * .36f + Z * .39f,
            enter
        );
        companion = Vector3.Lerp(companion, V(car - .34f, LineDeck, TrackZ + .32f), board);
        // Stay in the clear span of the doorway before stepping to the window.
        companion.x -= .54f * StepTime(.80f, 1, board) * (1 - StepTime(0, .21f, exit));
        float walk = f.AtGlassworks ? StepTime(0, 10, f.glassShift) : 0;
        DayaFeet = Vector3.Lerp(companion, GalleryEntry + V(1.39f, 0, .93f), exit);
        DayaFeet -= X * .40f * StepTime(.08f, .23f, exit) * (1 - StepTime(.25f, .78f, exit));
        DayaFeet = Vector3.Lerp(DayaFeet, Annealer + V(1.68f, 0, .55f), walk);
        DayaWalking = returning ? Vector2.up : Vector2.down;
        float moving = Mathf.Clamp01(f.glassShift * .1f);
        DayaWalkSpeed = f.AtGlassworks ? 6 * moving * (1 - moving) * .81f : 0;
        if (!f.AtGlassworks)
        {
            if (t < 1.75f)
            {
                DayaWalkSpeed = 6 * enter * (1 - enter) * 1.27f;
                DayaWalking = returning ? Vector2.right : Vector2.left;
            }
            if (t >= 4.68f && t < 6.40f)
            {
                DayaWalkSpeed = 6 * board * (1 - board) * 1.46f;
                DayaWalking = returning ? Vector2.down : Vector2.up;
            }
            if (t >= 19.20f)
                DayaWalkSpeed = 6 * exit * (1 - exit) * 2.01f;
        }
        walkingDistance = 2 * enter + 2.6f * board + 5.68f * exit + 8.09f * walk;
        DayaStride = Mathf.Repeat(walkingDistance * .72f, 1);
        float anneal = f.annealSeconds;
        float drop = StepTime(.005f, 1.82f, anneal) - StepTime(2.67f, 4.5f, anneal);
        mandrel.localPosition = Annealer + V(0, 2.08f - drop * .92f, -1.46f);
        for (int i = 0; i < 3; i++)
        {
            bool bright = i == f.disposition && (f.HasLens || anneal > 2.60f);
            if (firedGlass[i].gameObject.activeSelf != bright)
                firedGlass[i].gameObject.SetActive(bright);
        }
    }
}
