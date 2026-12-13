using UnityEngine;

[CreateAssetMenu(menuName = "Wayfarer/First Light route", fileName = "FirstLightRoute")]
public sealed class FirstLightSettings : ScriptableObject
{
    [Min(3), Tooltip("Seconds for the Saltglass lift to travel from home to the quay.")]
    public float liftSeconds = 8;

    [Range(1.5f, 4)]
    public float walkSpeed = 2.8f;

    [Range(4, 8)]
    public float sprintSpeed = 5.4f;

    [Min(100)]
    public float climbMetres = 160;

    [Min(18)]
    public float approachSpeed = 32;

    [Min(2)]
    public float listeningSeconds = 4.5f;

    [Min(3)]
    public float jumpSeconds = 5;

    [Tooltip("Port map coordinates for the survey cutter's berth.")]
    public Vector2 berth = new Vector2(18, 116);

    // Segment distance catches a gate crossed fully between two low-rate simulation frames.
    public static bool SweptGate(Vector3 from, Vector3 to, Vector3 gate, float radius)
    {
        Vector3 segment = to - from;
        float t = Mathf.Clamp01(
            Vector3.Dot(gate - from, segment) / Mathf.Max(.00001f, segment.sqrMagnitude)
        );
        return (from + t * segment - gate).sqrMagnitude <= radius * radius;
    }

    // Static-observer Schwarzschild approximation outside the horizon, expressed in horizon radii.
    public static float ClockRatio(float radii) =>
        Mathf.Sqrt(Mathf.Clamp01(1 - 1 / Mathf.Max(1.0001f, radii)));
}
