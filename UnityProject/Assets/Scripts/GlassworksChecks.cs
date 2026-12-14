using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    // Optional extension to the full campaign run. Inputs use the same pad edges as the
    // ordinary apartment and rover checks, including both independently walkable platforms.
    IEnumerator GlassworksChecks(Gamepad pad, Dictionary<string, bool> checks)
    {
        bool check(string label, bool value) => FirstVerify(checks, "tram_" + label, value);
        void use() => RescueButton(pad, GamepadButton.RightShoulder);
        IEnumerator visit(Vector3 local, float reach = .84f) =>
            FirstWalk(pad, firstQuay.World(local), reach, true);
        void advance(float seconds)
        {
            for (int i = 0; i < 400 && Passage.OnTram && Passage.tramSeconds < seconds; i++)
                PadFeed(pad, default, .06f);
        }
        var original = Passage.localFeet;
        var mission = Passage.beat;
        float yaw = Passage.yaw,
            pitch = Passage.pitch;
        var bottom = new Vector3(14.52f, 0, -5.40f);
        var crown = new Vector3(14.4f, 5.1f, -27.50f);
        yield return visit(bottom, .7f);
        yield return visit(crown, 1);
        yield return visit(FirstLightQuay.LanternStop);
        FrameStreet(-90, -4);
        if (!check("accessible_station", TramNearby(FirstLightQuay.LanternStop)))
            yield break;
        yield return FirstShot("tram-stop", 45);
        use();
        advance(11.72f);
        if (
            !check(
                "aboard_with_daya",
                Passage.tramLeg == 1
                    && Passage.localFeet.x < -30
                    && Vector3.Distance(firstQuay.DayaFeet, Passage.localFeet) < 1.9f
            )
        )
            yield break;
        var recorded = Passage.localFeet;
        var t = Passage.tramSeconds;
        if (
            !check(
                "mid_journey_checkpoint",
                SaveCampaign()
                    && LoadCampaign(voyager.slot)
                    && Passage.tramLeg == 1
                    && Mathf.Abs(t - Passage.tramSeconds) < .01f
                    && Vector3.Distance(recorded, Passage.localFeet) < .02f
            )
        )
            yield break;
        PadFeed(pad, default, .028f);
        yield return FirstShot("tram-ride", 68);
        advance(FirstLightVoyage.LineDuration);
        if (
            !check(
                "step_off_at_daybreak",
                Passage.AtGlassworks && TramNearby(FirstLightQuay.GalleryEntry)
            )
        )
            yield break;
        FrameStreet(180, -7);
        yield return FirstShot("glassworks", 52);
        yield return visit(FirstLightQuay.Annealer, 1.25f);
        FrameStreet(180, 11);
        use();
        if (!check("press_loaded", Passage.annealSeconds > 0))
            yield break;
        for (int i = 0; i < 86; i++)
            PadFeed(pad, default, .06f);
        if (!check("glass_lens_and_daya_reply", Passage.HasLens && dialogue?.Ready == true))
            yield break;
        yield return FirstShot("glass-cast", 54);
        yield return visit(FirstLightQuay.WorksStop);
        FrameStreet(0, 0);
        use();
        advance(10.52f);
        if (!check("eastbound", Passage.tramLeg == 3 && Passage.tramSeconds > 10))
            yield break;
        yield return FirstShot("tram-return", 57);
        advance(FirstLightVoyage.LineDuration);
        if (
            !check(
                "resume_main_journey",
                Passage.beat == mission
                    && Passage.HasLens
                    && Passage.tramLeg == 0
                    && TramNearby(FirstLightQuay.LanternStop)
            )
        )
            yield break;
        if (!check("cast_visible_on_station", firstQuay.StationLensLit(Passage.disposition)))
            yield break;
        FrameStreet(-71, -2);
        yield return FirstShot("glass-lantern", 42);
        yield return visit(crown, 1);
        yield return visit(bottom, 1);
        yield return visit(original, 1.4f);
        FrameStreet(yaw, pitch);
    }
}
