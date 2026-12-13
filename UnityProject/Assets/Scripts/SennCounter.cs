using UnityEngine;

public sealed partial class FirstLightCivic
{
    internal float SennVoice { get; set; }
    internal float SennSpeakingTime { get; set; } = -1;
    internal const float ExchangeLength = 4.70f;
    internal float ExchangeTime { get; private set; } = -1;
    internal bool SennListening { get; private set; }
    internal bool RecordingTaken { get; private set; }
    internal Vector3 Listener { get; private set; }
    internal bool StewardSeen { get; private set; }
    internal Vector3 StewardEyes { get; private set; }
    internal Vector3 StewardForward { get; private set; }

    internal static float Rise(float time, float from, float to) =>
        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));

    internal void MarkSteward(Vector3 eyes, Vector3 forward)
    {
        StewardSeen = true;
        StewardEyes = eyes;
        StewardForward = forward;
    }

    internal void MeetSteward(Vector3 listener, bool near, float exchange, bool collected)
    {
        Listener = listener;
        SennListening = near;
        ExchangeTime = exchange;
        RecordingTaken = collected;
    }
}

public sealed partial class DefenseGame
{
    bool sennCameraLive;

    bool FrameSennCounter(bool onQuay, Vector3 feet, Vector2 movement, float mouse, float dt)
    {
        var civic = dawnport?.Civic;
        if (!onQuay || civic == null || !civic.Active)
        {
            sennCameraLive = false;
            return false;
        }
        var up = firstQuay.Root.up;
        bool cafe = Passage.beat == FirstLightBeat.Cafe;
        bool collected = Passage.beat >= FirstLightBeat.MotorPool;
        float t =
            Passage.beat == FirstLightBeat.MotorPool
            && Passage.beatTime < FirstLightCivic.ExchangeLength
                ? Passage.beatTime
                : -1;
        Vector3 listener = feet + up * 1.56f;
        bool near =
            (cafe || t >= 0)
            && Vector3.Distance(feet, firstQuay.World(FirstLightQuay.Spot.Counter)) < 4.25f;
        civic.MeetSteward(listener, near, t, collected);
        if (!sennCameraLive)
            return false;
        bool look =
            mouse > .11f
            || Controls.Look.sqrMagnitude > .045f
            || KeyHeld(KeyCode.LeftArrow)
            || KeyHeld(KeyCode.RightArrow);
        if (
            !near
            || t < 0
            || movement.sqrMagnitude > .068f
            || look
            || FirstLightUse && t > .19f
            || !civic.StewardSeen
        )
        {
            sennCameraLive = false;
            newInteriorCamera = true;
            return false;
        }
        // Cut to the clear space just above the slab. No camera or movement axes are consumed.
        // Its listener target is still the pilot on the public side of the counter.
        Vector3 forward = civic.StewardForward,
            right = Vector3.Cross(up, forward);
        float reach =
            FirstLightCivic.Rise(t, .92f, 1.7f) * (1 - FirstLightCivic.Rise(t, 3.65f, 4.52f));
        bool motion = preferences == null || preferences.motion;
        float push = motion ? .045f * FirstLightCivic.Rise(t, 0, 3) : 0;
        // Keep the frame anchored to the slab so a nod reads as acting instead of camera bob.
        Vector3 mark = civic.CitizenWorld(0) + up * 1.605f;
        Vector3 at = mark + forward * (1.175f - push) - right * .35f + up * .065f;
        Vector3 subject = mark + forward * .065f - up * (.141f + (motion ? .069f * reach : .032f));
        firstQuay.Constrain(subject, at, .055f, out at);
        cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(subject - at, up));
        cam.fieldOfView = motion ? 43.7f + 2.4f * reach : 45;
        civic.MeetSteward(Vector3.Lerp(listener, at, .56f), true, t, true);
        newInteriorCamera = true;
        return true;
    }
}
