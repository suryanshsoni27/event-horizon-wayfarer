using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class DawnportWorkwear
{
    readonly SennWorkwear serviceClothes;
    MeshFilter carried;
    MeshRenderer carriedFinish;
    float quayClock;

    void PassRecording(FirstLightCivic civic, Vector3 rest, float t)
    {
        Vector3 u = root.up,
            f = root.forward,
            x = root.right;
        float take = FirstLightCivic.Rise(t, .28f, 1.02f);
        float lift =
            FirstLightCivic.Rise(t, 1.03f, 1.54f) * (1 - FirstLightCivic.Rise(t, 2.70f, 3.19f));
        float tap =
            FirstLightCivic.Rise(t, 1.32f, 1.68f) * (1 - FirstLightCivic.Rise(t, 2.11f, 2.51f));
        float push = FirstLightCivic.Rise(t, 2.99f, 3.47f);
        float coast = FirstLightCivic.Rise(t, 3.37f, 3.85f);
        float release = FirstLightCivic.Rise(t, 3.40f, 4.03f);
        var item =
            rest
            + (u * .272f - f * .048f - x * .051f) * lift
            + f * (.124f * push + .38f * coast)
            - x * .042f * push;
        var rotation =
            root.rotation * Quaternion.Euler(53 * lift, Mathf.Lerp(-12, 12, lift), -5 * lift);
        serviceClothes.ShowRecorder(true, item, rotation, Mathf.Max(0, t - 1.69f));
        var grip = item + rotation * new Vector3(.077f, -.007f, .003f);
        var shoulder = right.upper.position;
        var waiting = shoulder - u * .288f + f * .149f + x * .011f;
        // Wrist supports the recorder while the other forefinger pushes the replay key.
        // Its last thirty-eight centimetres coast freely on the stone after the hand releases it.
        Vector3 send = rest + f * .149f - x * .023f + u * .026f;
        Vector3 hand = Vector3.Lerp(
            Vector3.Lerp(waiting, grip, take),
            Vector3.Lerp(send, waiting, release),
            FirstLightCivic.Rise(t, 3.34f, 3.49f)
        );
        rightHand.Hold(
            hand,
            f * .35f - x * .87f + u * .08f,
            u + x * .32f,
            x - u * .58f - f * .38f,
            false
        );
        var switchPoint = item + rotation * new Vector3(-.012f, .034f, -.025f);
        var leftRest = root.position + u * 1.115f - x * .16f + f * .185f;
        var guide = Vector3.Lerp(
            leftRest,
            switchPoint - (f * .39f + x * .78f - u * .29f).normalized * .078f,
            tap
        );
        leftHand.Hold(
            guide,
            f * .39f + x * .78f - u * .29f,
            u - x * .25f,
            -x - u * .48f - f * .16f,
            tap > .2f
        );
        HasHandContact =
            take > .85f && release < .24f && (right.end.position - grip).sqrMagnitude < .14f * .14f;
        work = 1;
    }

    bool QuayHands(FirstLightCivic civic, int slot, float dt, float distance)
    {
        bool stationed = civic != null && civic.Active && slot >= 0;
        if (!stationed)
        {
            serviceClothes?.ShowRecorder(false, Vector3.zero, Quaternion.identity, 0);
            if (carriedFinish != null)
                carriedFinish.enabled = false;
            return false;
        }
        var activity = civic.Action(slot);
        if (serviceClothes != null)
        {
            bool workingCounter = slot == 0 && activity == QuayAct.Pour && distance < 32;
            if (slot == 0 && civic.SennSpeakingTime >= 0 && civic.SennListening && distance < 8)
            {
                serviceClothes.ShowRecorder(false, Vector3.zero, Quaternion.identity, 0);
                if (carriedFinish != null)
                    carriedFinish.enabled = false;
                TellReturnStory(civic);
                return true;
            }
            float t = civic.ExchangeTime;
            bool exchange = workingCounter && t >= 0 && t < FirstLightCivic.ExchangeLength;
            if (workingCounter && (!civic.RecordingTaken || exchange))
            {
                Vector3 rest = civic.World(
                    FirstLightCivic.ServiceCounter + new Vector2(-.42f, .12f),
                    1.122f
                );
                if (exchange)
                {
                    if (carriedFinish != null)
                        carriedFinish.enabled = false;
                    PassRecording(civic, rest, t);
                    return true;
                }
                serviceClothes.ShowRecorder(
                    true,
                    rest,
                    root.rotation * Quaternion.Euler(0, -12, 0),
                    0
                );
            }
            else
                serviceClothes.ShowRecorder(false, Vector3.zero, Quaternion.identity, 0);
        }
        if (activity == QuayAct.Inspect)
        {
            if (carriedFinish != null)
                carriedFinish.enabled = false;
            return false;
        }
        if (attachments[2] != null)
            attachments[2].enabled = false;
        if (activity == QuayAct.Receive && distance < 38)
        {
            if (carriedFinish != null)
                carriedFinish.enabled = false;
            Vector3 aim = civic.PresentedCup;
            rightHand.Hold(
                aim,
                root.forward * .85f - root.right * .35f,
                root.up,
                root.right - root.up * .30f,
                false
            );
            HasHandContact =
                right.end != null && (right.end.position - aim).sqrMagnitude < .145f * .145f;
            work = 1;
            return true;
        }
        bool visible =
            distance < 46
            && (
                activity == QuayAct.Pour
                || activity == QuayAct.Cup
                || activity == QuayAct.Carry
                || activity == QuayAct.Load
            );
        if (!visible)
        {
            if (carriedFinish != null)
                carriedFinish.enabled = false;
            HasHandContact = false;
            work = 0;
            return true;
        }
        if (carried == null)
        {
            var t = new GameObject("Quay worker / object in hand");
            t.transform.SetParent(root, false);
            carried = t.AddComponent<MeshFilter>();
            carriedFinish = t.AddComponent<MeshRenderer>();
            carriedFinish.shadowCastingMode = ShadowCastingMode.Off;
        }
        carriedFinish.enabled = true;
        carried.sharedMesh = civic.Furniture.Instrument(activity);
        carriedFinish.sharedMaterial = civic.Furniture.Finish;
        quayClock += dt;
        var up = root.up;
        var x = root.right;
        var f = root.forward;
        float height = Mathf.Clamp(Vector3.Dot(Eyes - root.position, up), 1.24f, 2.1f);
        var body = root.position + up * height * .69f;
        bool parcel = activity == QuayAct.Load || activity == QuayAct.Carry;
        float beat = .5f + .5f * Mathf.Sin(quayClock * 1.75f + identity);
        Vector3 item,
            grip;
        Quaternion rotation = root.rotation;
        if (parcel)
        {
            float lowering =
                activity == QuayAct.Load
                    ? Mathf.SmoothStep(0, 1, civic.Person(slot).dwell / 4.2f)
                    : 0;
            if (!civic.Person(slot).cargo)
                lowering = 1 - lowering;
            item = body + f * (.30f + .09f * lowering) - up * (.049f + .27f * lowering);
            grip = item + x * .20f;
            leftHand.Hold(
                item - x * .20f,
                f * .50f + x * .74f,
                up - x * .72f,
                -x - up * .28f - f * .25f,
                false
            );
            rightHand.Hold(
                grip,
                f * .50f - x * .74f,
                up + x * .72f,
                x - up * .28f - f * .25f,
                false
            );
        }
        else if (activity == QuayAct.Pour)
        {
            float t = civic.Serving;
            float pour =
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .27f, t))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.56f, .74f, t)));
            item = body + f * (.25f + .15f * pour) + x * .10f + up * (.035f + .12f * pour);
            rotation = root.rotation * Quaternion.Euler(35f * pour, 0, 0);
            grip = item - x * .079f;
            rightHand.Hold(
                grip,
                f * .72f - x * .48f,
                up + x * .2f,
                x - up * .31f - f * .23f,
                false
            );
            leftHand.Hold(
                body + f * .30f - x * .12f - up * .087f,
                f * .60f + x * .7f,
                up,
                -x - up * .48f,
                false
            );
        }
        else
        {
            float sip =
                civic.Person(slot).velocity.magnitude < .22f
                    ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, .95f, beat))
                    : 0;
            item = Vector3.Lerp(body + f * .23f + x * .14f, Eyes + f * .11f - up * .071f, sip);
            rotation = root.rotation * Quaternion.Euler(-15f * sip, 0, 0);
            grip = item - x * .052f;
            rightHand.Hold(grip, f * .59f - x * .76f, up, x - up * .39f - f * .19f, false);
        }
        carried.transform.SetPositionAndRotation(item, rotation);
        HasHandContact =
            right.end != null && (right.end.position - grip).sqrMagnitude < .145f * .145f;
        work = activity == QuayAct.Pour || activity == QuayAct.Load ? 1 : 0;
        return true;
    }
}
