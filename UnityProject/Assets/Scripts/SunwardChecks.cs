using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using L = SunwardRun.Leg;

public sealed partial class DefenseGame
{
    // Synthetic controls drive the shipped game. All positioning and framing is
    // done by the normal pilot, flight director and cameras. QA saves are isolated.
    IEnumerator SunwardChecks()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        var checks = new Dictionary<string, bool>();
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "--sunward-film") >= 0;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / 30;
        string folder = Path.Combine(EvidenceDir(), "takes");
        Directory.CreateDirectory(folder);
        var mix = film ? new StormbreakFilmAudio(folder, 30) : null;
        int frame = 0;
        bool coreVisible = true;
        void End()
        {
            mix?.Dispose();
            var path = Path.Combine(EvidenceDir(), "sunward.json");
            File.WriteAllText(path, SurfaceJSON(checks));
            Debug.Log("SUNWARD_CHECKS " + SurfaceJSON(checks));
            FinishWorldChecks(checks, pad);
        }
        void Tap(GamepadButton b) => RescueButton(pad, b);
        void Shot(string name)
        {
            var pos = GroundActive ? expedition.Focus : Pos(player);
            var f = RunArc;
            if (f != null && f.leg >= L.Exposure)
            {
                Vector3 c = rays.GetVector("_HoleCenter");
                Debug.Log(
                    $"SUNLENS {name} c={c} center={ports[3].global - OriginGlobal} camera={cam.transform.position} vp={cam.WorldToViewportPoint(c)} same={rayPlane.GetComponent<Renderer>().sharedMaterial == rays} rs={rays.GetFloat("_Rs")} enabled={rays.GetFloat("_RayEnabled")} steps={rays.GetFloat("_Steps")} cameraFov={cam.fieldOfView}"
                );
            }
            Debug.Log(
                $"SUNWARD {frame} {name} leg={f?.leg} age={f?.age:F1} loc={causeway?.Chart(pos)} alt={expedition.Altitude:F1} speed={Vel(player).magnitude:F1} nav={f?.passage} gates={f?.gates} plate={voyager?.umbraPlate} eva={f?.eva} core={f?.core}"
            );
        }
        IEnumerator Fly(
            string name,
            int steps,
            GamepadState input = default,
            Func<bool> until = null
        )
        {
            Shot(name + "-in");
            for (int i = 0; i < steps; i++)
            {
                if (!film)
                {
                    for (int j = 0; j < 3 && i < steps - 1 && !(until?.Invoke() ?? false); j++)
                    {
                        PadFeed(pad, input, 1f / 30);
                        i++;
                    }
                }
                InputSystem.QueueStateEvent(pad, input);
                yield return null;
                yield return new WaitForEndOfFrame();
                bool last = i >= steps - 1 || (until?.Invoke() ?? false);
                if (RunArc?.leg == L.Burn)
                {
                    var view = cam.WorldToViewportPoint(Pos(player) + ShipForward * 10);
                    coreVisible &=
                        view.z > 0
                        && view.x > 0.25f
                        && view.x < 0.75f
                        && view.y > 0.25f
                        && view.y < 0.75f;
                }
                mix?.Frame();
                if (film || last || i % 60 == 31)
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    var jpg = tex.EncodeToJPG(94);
                    if (film)
                        File.WriteAllBytes(
                            Path.Combine(folder, frame.ToString("D5") + ".jpg"),
                            jpg
                        );
                    if (last || !film)
                        File.WriteAllBytes(
                            Path.Combine(EvidenceDir(), name + (last ? "" : "-" + i) + ".jpg"),
                            jpg
                        );
                    Destroy(tex);
                }
                frame++;
                if (last)
                    break;
            }
            Shot(name);
        }
        int row = Array.IndexOf(HomeRows(), HomeAction.Sunward);
        for (int i = 0; i < row; i++)
            Tap(GamepadButton.DpadDown);
        yield return Fly("menu", 3);
        Tap(GamepadButton.South);
        yield return Fly("deck", 18);
        checks["new_flight_from_home"] =
            Sunward && GroundActive && expedition.Outfit == FieldKit.Skyray;
        if (!checks["new_flight_from_home"])
        {
            End();
            yield break;
        }
        if (film)
            Tap(GamepadButton.RightStick);
        yield return Fly(
            "launch",
            23,
            new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.South)
        );
        Tap(GamepadButton.RightShoulder);
        yield return Fly(
            "suit",
            360,
            default,
            () => Vector3.Distance(FlightDeckApproach, expedition.Focus) < 4
        );
        checks["sky_rendezvous"] =
            expedition.Jets && Vector3.Distance(FlightDeckApproach, expedition.Focus) < 14;
        Tap(GamepadButton.RightShoulder);
        yield return Fly("board", 19);
        checks["pilot_jet"] =
            SunwardPiloting && RunArc.leg == L.Jet && expedition.Outfit == FieldKit.Astronaut;
        if (!checks["pilot_jet"])
        {
            End();
            yield break;
        }
        var gas = new GamepadState { rightTrigger = 1 };
        yield return Fly("jet", 113, gas);
        checks["jet_throttle"] = Vel(player).magnitude > 45 && RunArc.passage >= 1;
        yield return Fly("arrival", 700, gas, () => RunArc.leg == L.Pad);
        checks["rocket_dock"] = RunArc.leg == L.Pad;
        if (!checks["rocket_dock"])
        {
            End();
            yield break;
        }
        yield return Fly("gantry", 35, new GamepadState { rightStick = new Vector2(0.43f, 0) });
        Tap(GamepadButton.RightShoulder);
        yield return Fly("ignition", 77, gas);
        checks["lift"] = RunArc.leg == L.Burn && express.Flame > 1 && expedition.Altitude > 18;
        yield return Fly("separation", 146, gas);
        checks["boosters"] = express.Separated;
        yield return Fly("climb", 770, gas, () => RunArc.leg == L.Orbit);
        checks["core_framing"] = coreVisible;
        checks["orbit"] = RunArc.leg == L.Orbit && expedition.Altitude > 4900;
        if (!checks["orbit"])
        {
            End();
            yield break;
        }
        yield return Fly("pelagos", 132, new GamepadState { rightStick = new Vector2(0.27f, 0) });
        if (!film)
        {
            var before = Pos(player) - ArcPlanet;
            checks["space_checkpoint"] =
                SaveCampaign()
                && LoadCampaign(voyager.slot, true, true, true)
                && RunArc.leg == L.Orbit
                && Vector3.Distance(before, Pos(player) - ArcPlanet) < 0.25f;
        }
        Tap(GamepadButton.RightShoulder);
        yield return Fly("relay", 925, gas, () => RunArc.leg == L.Suit);
        checks["thread_gates"] = RunArc.leg == L.Suit && RunArc.gates == 3;
        if (!checks["thread_gates"])
        {
            End();
            yield break;
        }
        yield return Fly("eva", 37);
        var forward = new GamepadState { leftStick = Vector2.up };
        yield return Fly(
            "clock",
            143,
            forward,
            () => Vector3.Distance(RunArc.eva, SunwardRun.Probe) < 2.4f
        );
        if (film)
            Tap(GamepadButton.RightStick);
        yield return Fly("pickup", 48, Press(GamepadButton.RightShoulder));
        checks["worked_outside"] = RunArc.core && RunArc.contact >= 1;
        if (film)
            Tap(GamepadButton.RightStick);
        if (!film)
        {
            checks["eva_checkpoint"] =
                SaveCampaign()
                && LoadCampaign(voyager.slot, true, true, true)
                && RunArc.leg == L.Suit
                && RunArc.core
                && RunArc.eva.z > 7;
        }
        yield return Fly(
            "return",
            180,
            new GamepadState { leftStick = Vector2.down },
            () => RunArc.leg == L.Link
        );
        checks["returned_with_clock"] = RunArc.leg == L.Link;
        if (!checks["returned_with_clock"])
        {
            End();
            yield break;
        }
        yield return Fly(
            "spindle",
            67,
            new GamepadState { rightStick = new Vector2(-0.26f, 0.17f) }
        );
        Tap(GamepadButton.RightShoulder);
        yield return Fly("umbra", 58);
        checks["umbra_transfer"] =
            RunArc.leg == L.Exposure && voyager.umbraSurvey && rays.GetFloat("_RayEnabled") > 0.5f;
        bool Aligned()
        {
            Vector3 lens = rays.GetVector("_HoleCenter");
            var uv = cam.WorldToViewportPoint(lens);
            return Vector3.Distance(lens, ports[3].global - OriginGlobal) < 0.5f
                && uv.z > 0
                && Mathf.Abs(uv.x - 0.5f) < 0.04f
                && Mathf.Abs(uv.y - 0.5f) < 0.04f
                && rayPlane.GetComponent<Renderer>().sharedMaterial == rays;
        }
        checks["lens_centered"] = Aligned();
        yield return Fly("bend", 104, gas);
        checks["telescope_zoom"] = Aligned() && arcZoom > 0.98f;
        yield return Fly("focus", 59, Press(GamepadButton.RightShoulder));
        if (film)
            Tap(GamepadButton.RightStick);
        yield return Fly(
            "transmit",
            340,
            Press(GamepadButton.RightShoulder),
            () => RunArc.leg == L.Homecoming
        );
        checks["archive"] =
            RunArc.leg == L.Homecoming
            && voyager.umbraPublished
            && voyager.umbraPlate == 3
            && voyager.victories.Contains("SUNWARD");
        yield return Fly("outro", 86);
        checks["save_isolation"] =
            File.Exists(SunwardPath)
            && !File.Exists(SkyrayPath)
            && !File.Exists(DrivePath)
            && !File.Exists(CampaignPath(voyager.slot));
        checks["final_checkpoint"] =
            LoadCampaign(voyager.slot, true, true, true)
            && RunArc.leg == L.Homecoming
            && voyager.umbraPublished;
        checks["lens_restored"] = Aligned();
        if (!film)
        {
            // Prove the replay starts a clean adventure after restoring its end.
            yield return null;
            Tap(GamepadButton.RightShoulder);
            yield return Fly("replay", 12);
            checks["replay"] =
                Sunward
                && GroundActive
                && RunArc.leg == L.FlightDeck
                && !RunArc.core
                && RunArc.gates == 0
                && !voyager.umbraPublished;
        }
        End();
    }
}
