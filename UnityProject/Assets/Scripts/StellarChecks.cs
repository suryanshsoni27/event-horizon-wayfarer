using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Opt-in player tests. Only the test economy is staged. Mirror targets, heat,
// damage to progress and power generation all run through production code.
public sealed partial class DefenseGame
{
    void StellarSupplyFixture(CivilizationModel model)
    {
        for (int i = 0; i < 3; i++)
        {
            var port = ports[i];
            if (model.Find(port.key) == null)
            {
                model.colonies.Add(
                    new CivilizationModel.Colony
                    {
                        key = port.key,
                        port = i,
                        name = port.name,
                        anchor = Vector3.up,
                        population = 18,
                    }
                );
            }
        }
        model.launches = Math.Max(model.launches, 4);
        foreach (int kind in new[] { 2, 3, 4, 6 })
        {
            int n =
                kind == 4 ? 3
                : kind == 6 ? 2
                : 1;
            while (model.Count(kind) < n)
            {
                var owner = model.colonies[Math.Min(model.Count(kind) + 1, 2)];
                owner.districts.Add(
                    new CivilizationModel.District
                    {
                        id = model.nextId++,
                        kind = kind,
                        normal =
                            Quaternion.AngleAxis(9 * owner.districts.Count, Vector3.right)
                            * Vector3.up,
                        progress = 1,
                    }
                );
            }
        }
    }

    static Vector2 TrackJoystick(DysonAlignment desk, float dt)
    {
        Vector2 error = desk.Track(dt) - desk.Pilot;
        return Vector2.ClampMagnitude(error / (dt * 2.05f), 1);
    }

    static bool VentForTest(DysonAlignment desk, float dt) =>
        desk.ToFlare <= .68f + dt || desk.Heat > .72f || !desk.Inside;

    static bool SolveForTest(CivilizationModel m, int difficulty = 1)
    {
        var desk = new DysonAlignment(m, difficulty);
        const float dt = 1f / 60;
        for (int i = 0; i < 7200 && m.Tuning; i++)
        {
            bool cool = VentForTest(desk, dt);
            desk.Step(dt, TrackJoystick(desk, dt), !cool, cool);
        }
        return !m.Tuning;
    }

    IEnumerator StellarChecks()
    {
        yield return new WaitForSecondsRealtime(.48f);
        var results = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "--stellar-film") >= 0;
        NewCampaign(1, 0, true);
        toastTime = chapterBanner = noticeTime = 0;
        if (film)
        {
            BeginFieldFilm();
            atlasCard = civilFilmCamera = false;
        }
        preferences.music = 0;
        Time.captureDeltaTime = 1f / 24;
        var old = JsonUtility.FromJson<CivilizationModel>(
            "{\"dysonBuilt\":3,\"dysonWork\":0.7,\"dysonWorking\":true}"
        );
        old.colonies = new List<CivilizationModel.Colony>();
        old.wars = new List<CivilizationModel.War>();
        old.factions = new CivilizationModel().factions;
        AdvanceCivil(old, 8);
        results["old_inflight_needs_no_payment"] =
            !old.dysonWorking && old.dysonBuilt == 4 && old.dysonPending == 0;
        for (int difficulty = 0; difficulty < 3; difficulty++)
        {
            var check = new CivilizationModel
            {
                alloy = 100000,
                energy = 100000,
                science = 100000,
            };
            StellarSupplyFixture(check);
            bool ok = true;
            for (int level = 0; level < 12; level++)
            {
                float wallet = check.alloy;
                int cost = check.SectorAlloy;
                ok &=
                    check.BeginDyson(0, out _)
                    && check.alloy == wallet - cost
                    && !check.BeginDyson(0, out _)
                    && check.alloy == wallet - cost;
                AdvanceCivil(check, 30);
                ok &= check.dysonBuilt == level && check.Tuning && check.dysonWork == 0;
                if (!SolveForTest(check, difficulty))
                {
                    ok = false;
                    break;
                }
                AdvanceCivil(check, 24.2f);
                ok &= check.dysonBuilt == level + 1;
                if (level < 11)
                    ok &= !check.BeginDyson(1, out _);
            }
            results["twelve_paid_sectors_difficulty_" + difficulty] =
                ok && check.Level == 5 && !check.BeginDyson(0, out _);
        }
        var c = civilization;
        c.dysonBuilt = 11;
        c.dysonSystem = 0;
        var walletBefore = c.alloy;
        results["infrastructure_gate"] = !c.BeginDyson(0, out _) && c.alloy == walletBefore;
        StellarSupplyFixture(c);
        c.alloy = 0;
        results["no_debt"] = !c.BeginDyson(0, out _) && c.energy >= 0 && !c.dysonWorking;
        c.alloy = 1800;
        c.energy = 1650;
        c.science = 870;
        var test = JsonUtility.FromJson<CivilizationModel>(JsonUtility.ToJson(c));
        test.BeginDyson(0, out _);
        test.dysonPending--;
        var sim = new DysonAlignment(test, 1);
        for (int i = 0; i < 18; i++)
            sim.Step(.1f, Vector2.zero, true, false);
        results["overheat_drops_one_link"] =
            sim.Last == DysonAlignment.Result.Overheat && test.dysonPending == test.LockCount;
        sim = new DysonAlignment(test, 1);
        for (int i = 0; i < 65; i++)
            sim.Step(.1f, Vector2.zero, false, true);
        results["deadline"] = sim.Last == DysonAlignment.Result.Timeout;
        sim = new DysonAlignment(test, 1);
        for (int i = 0; i < 27; i++)
            sim.Step(.1f, Vector2.zero, false, false);
        results["flare_rejects_live_link"] =
            sim.Step(.1f, Vector2.zero, true, false) == DysonAlignment.Result.Flare;
        test.dysonPending = 99;
        results["bad_progress_rejected"] = !test.Validate();
        results["radius_ratio"] = Mathf.Abs(DysonScale.Radius / DysonScale.Star - 21.5035f) < .01f;

        void Snap(string name)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(EvidenceDir(), name + ".jpg"), tex.EncodeToJPG(93));
            Destroy(tex);
        }
        IEnumerator Shot(string name, int length)
        {
            Debug.Log($"STELLAR_SHOT {atlasFrame} {name}");
            for (int i = 0; i < (film ? length : 4); i++)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return atlasEnd;
                if (film)
                    CaptureFieldFrame();
                if (i == 2)
                    Snap(name);
            }
        }
        void Tap(GamepadButton key) => RescueButton(pad, key);
        OpenCivilization(5);
        yield return Shot("fund", 73);
        for (int i = 1; i <= 3; i++)
        {
            Tap(GamepadButton.West);
            results["scale_view_" + i] = scalePage == i;
            yield return Shot("reference-" + i, 96);
        }
        Tap(GamepadButton.East);
        yield return Shot("desk", 28);
        Tap(GamepadButton.South);
        results["pad_funds_final"] = c.Tuning && alignment != null && c.dysonPending == 7;
        bool saved = false;
        int holds = 0;
        Debug.Log($"STELLAR_SHOT {atlasFrame} alignment");
        const float step = 1f / 24;
        for (int i = 0; i < 1300 && alignment != null && c.Tuning; i++)
        {
            bool vent = VentForTest(alignment, step);
            var state = new GamepadState
            {
                leftStick = TrackJoystick(alignment, step),
                leftTrigger = vent ? 1 : 0,
                rightTrigger = vent ? 0 : 1,
            };
            // Demonstrate a real loss of lock on the second relay, then recover.
            if (c.dysonTrips == 0 && c.dysonPending == 6)
                state = new GamepadState { rightTrigger = 1 };
            InputSystem.QueueStateEvent(pad, state);
            yield return null;
            yield return atlasEnd;
            if (film)
                CaptureFieldFrame();
            if (i == 11 || i == 66)
                Snap("link-" + i);
            if (alignment != null && alignment.Holding)
                holds++;
            if (!saved && c.dysonPending == 5)
            {
                var checkpoint = ReadCampaign(1);
                saved =
                    checkpoint != null
                    && checkpoint.civilization.dysonPending == 5
                    && checkpoint.civilization.alloy == c.alloy;
            }
        }
        results["paid_progress_restored"] = saved;
        results["pad_fault_recovery"] = c.dysonTrips >= 1;
        results["pad_aligned_all"] = holds > 0 && c.dysonWorking && !c.Tuning;
        Debug.Log(
            $"STELLAR_RESULT pending={c.dysonPending} trips={c.dysonTrips} held={holds} saved={saved} stage={alignment?.Last}"
        );
        if (!c.Tuning && c.dysonWorking)
        {
            yield return Shot("linked", 58);
            Tap(GamepadButton.South);
            results["resume_flight"] = !civilOpen;
            AdvanceCivil(c, 24.2f);
            results["power_online"] = c.dysonBuilt == 12 && c.Level == 5;
            StageVoyagerDyson();
            storyPhoto = true;
            toastTime = chapterBanner = noticeTime = 0;
            paused = true;
            var sun = CivilStarPosition(0);
            Debug.Log($"STELLAR_SHOT {atlasFrame} shell");
            int n = film ? 200 : 15;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float radius =
                    Mathf.Lerp(2.52f, 1.09f, Mathf.SmoothStep(0, 1, t)) * DysonScale.Radius;
                civilFilmAt =
                    sun + Quaternion.Euler(18 - t * 29, 105 + t * 55, 0) * Vector3.forward * radius;
                civilFilmLook = sun;
                yield return null;
                yield return atlasEnd;
                if (film)
                    CaptureFieldFrame();
                if (i == 3 || i == n - 2)
                    Snap("shell-" + i);
            }
        }
        SaveChecks("stellar-checks.json", results);
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        if (film)
            EndFieldFilm(!results.ContainsValue(false));
        else
            Application.Quit(results.ContainsValue(false) ? 1 : 0);
    }
}
