using UnityEngine;

public sealed partial class DefenseGame
{
    bool ReceivingCell =>
        conversationCamera && dialogue?.Cue == "publicDesk" && returnCargo?.Exchanging == true;

    bool FrameLanternExchange(Vector3 feet, Vector2 axes, float mouse)
    {
        var up = firstQuay.Root.up;
        var civic = dawnport.Civic;
        bool nearSenn = (feet - firstQuay.World(FirstLightQuay.Spot.Counter)).sqrMagnitude < 17;
        bool nearOran = (feet - firstQuay.World(firstQuay.LanternDesk)).sqrMagnitude < 16;
        var listener = feet + up * 1.61f;
        if (
            conversationCamera
            && (
                dialogue?.Speaking != true
                || axes.sqrMagnitude > .065f
                || Controls.Look.sqrMagnitude > .043f
                || mouse > .11f
                || KeyHeld(KeyCode.LeftArrow)
                || KeyHeld(KeyCode.RightArrow)
                || (speakingToOran ? !nearOran : !nearSenn)
            )
        )
        {
            conversationCamera = false;
            newInteriorCamera = true;
        }
        civic.MeetSteward(listener, nearSenn, -1, true);
        bool speech = nearOran && dialogue?.Oran == true;
        residents.AddressClerk(listener, speech ? dialogue.Voice : 0, speech ? dialogue.Clock : -1);
        if (localView)
        {
            Vector3 look = firstQuay.World(localPortrait);
            var toSpeaker = Vector3.ProjectOnPlane(look - listener, up);
            bool moving =
                axes.sqrMagnitude > .065f
                || Controls.Look.sqrMagnitude > .043f
                || mouse > .11f
                || KeyHeld(KeyCode.LeftArrow)
                || KeyHeld(KeyCode.RightArrow);
            if (
                dialogue?.LocalReply == true
                && !moving
                && toSpeaker.sqrMagnitude > .22f
                && toSpeaker.sqrMagnitude < 8.5f
            )
            {
                var forward = toSpeaker.normalized;
                var edge = Vector3.Cross(up, forward);
                var target = look - up * .11f;
                // Never sight through the helmet when the player stops very close to the speaker.
                float reach = Mathf.Min(1.47f, toSpeaker.magnitude + .06f);
                var view = target - forward * reach + edge * .83f + up * .162f;
                firstQuay.Constrain(target, view, .1f, out view);
                if ((view - target).sqrMagnitude > 1)
                {
                    cam.transform.SetPositionAndRotation(
                        view,
                        Quaternion.LookRotation(target - view, up)
                    );
                    cam.fieldOfView = 42;
                    newInteriorCamera = true;
                    return true;
                }
            }
            localView = false;
        }
        if (!conversationCamera || (!speakingToOran && !civic.StewardSeen))
            return false;

        // Anchor to the counter so head motion stays inside the frame without moving the lens.
        var front = speakingToOran ? firstQuay.Root.forward : civic.StewardForward;
        var right = Vector3.Cross(up, front).normalized;
        Vector3 mark = speakingToOran
            ? firstQuay.World(firstQuay.LanternDesk) - front * 1.85f + up * 1.59f
            : civic.CitizenWorld(0) + up * 1.57f;
        float emphasis = preferences.motion ? Mathf.SmoothStep(0, 1, dialogue.Clock / 5f) : 0;
        float side = speakingToOran ? -.21f : (Passage.PublicBand ? -.28f : .16f);
        var at = mark + front * (1.25f - emphasis * .115f) + right * side + up * .055f;
        float present =
            speakingToOran && dialogue.Cue == "publicDesk"
                ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.1f, 4.0f, dialogue.Clock))
                : 0;
        if (!preferences.motion)
            present = 0;
        var focus = mark + front * .07f - up * (.104f + .083f * present);
        // Cut to a two-shot across the counter once the pilot steps up. Keep a fixed
        // offset even with motion disabled so neither helmet nor arm occludes the grips.
        bool sideShot = speakingToOran && dialogue.Cue == "publicDesk" && dialogue.Clock >= 1.12f;
        if (sideShot)
        {
            focus = mark + front * .77f - up * .213f;
            at = focus - right * 1.59f + front * .38f + up * .277f;
        }
        else if (speakingToOran)
        {
            at -= right * .48f;
            at += up * .071f;
        }
        firstQuay.Constrain(focus, at, .055f, out at);
        cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(focus - at, up));
        cam.fieldOfView = sideShot ? 45 : 40.7f + present * 7.8f;
        if (speakingToOran)
            residents.AddressClerk(
                sideShot ? listener : at,
                dialogue.Oran ? dialogue.Voice : 0,
                dialogue.Oran ? dialogue.Clock : -1
            );
        if (!speakingToOran)
            civic.MeetSteward(Vector3.Lerp(listener, at, .77f), true, -1, true);
        newInteriorCamera = true;
        return true;
    }

    void PresentReturnCargo(float dt, Vector3 feet, Vector3 up, Vector3 forward)
    {
        if (returnCargo == null)
            return;
        if (Passage.returnPhase != 2 || Passage.atPanel)
        {
            returnCargo.Hide();
            return;
        }
        var rig = expedition.Motion.Performance;
        if (ReceivingCell && dialogue.Clock < 3.87f)
        {
            returnCargo.Receive(
                dialogue.Clock,
                residents.OfferCentre(Mathf.Min(dialogue.Clock, 3.08f)),
                residents.ClerkForward,
                up,
                feet,
                rig
            );
            return;
        }
        returnCargo.Carry(dt, rig, feet, up, forward, walkVelocity.magnitude);
    }
}

internal sealed partial class DawnportWorkwear
{
    void TellReturnStory(FirstLightCivic civic)
    {
        var up = root.up;
        var side = root.right;
        var front = root.forward;
        float t = civic.SennSpeakingTime;
        float Beat(float when, float width) =>
            Mathf.SmoothStep(1, 0, Mathf.Clamp01(Mathf.Abs(t - when) / width));
        float away = Beat(4.56f, 1.05f) + Beat(9.16f, 1.16f);
        float handToHeart = Beat(1.7f, 1.32f) + Beat(7.31f, 1.18f);
        float emphasis =
            .37f * Beat(2.62f, .36f) + .58f * Beat(3.4f, .48f) + .12f * civic.SennVoice;
        Vector3 rest = civic.World(FirstLightCivic.ServiceCounter + Vector2.left * .435f, 1.122f);
        Vector3 r = Vector3.Lerp(
            rest + side * .179f,
            root.position + up * 1.379f - side * .04f + front * .226f,
            handToHeart
        );
        Vector3 l = rest - side * .145f + front * .052f + up * (.018f + emphasis * .18f);
        l += (-side * .194f + up * .30f + front * .065f) * away;
        rightHand.Hold(
            r,
            front * (.83f - .58f * handToHeart) - side * (.28f + .7f * handToHeart) + up * .04f,
            up + front * handToHeart,
            side - up * .68f - front * .33f,
            false,
            .13f + handToHeart * .16f
        );
        leftHand.Hold(
            l,
            front * .65f + side * (.55f - .90f * away) + up * (.18f + away * .28f),
            up - front * .12f,
            -side - up * .67f - front * .32f,
            away > .53f,
            .18f
        );
        work = 1;
    }
}
