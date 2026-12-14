using UnityEngine;

// A public link to three stations. The camera moves within the active system,
// leaving the vehicle parked, the ship state unchanged and the selected slot intact.
public sealed partial class DefenseGame
{
    int stationLens = -1;
    float scopeYaw,
        scopeTilt,
        scopeRange,
        scopeClock,
        scopeHints;
    Vector3 lensPosition;
    Quaternion lensRotation;
    float lensFov;
    bool WatchingSky => stationLens >= 0;

    void ChangeLens(int channel)
    {
        if (!WatchingSky)
        {
            lensPosition = cam.transform.position;
            lensRotation = cam.transform.rotation;
            lensFov = cam.fieldOfView;
            roverBrake = true;
            roverDrive = roverSteer = 0;
            flightWeather?.Clear();
            causeway.SetOrbital(true);
        }
        stationLens = channel;
        scopeClock = scopeYaw = scopeTilt = scopeRange = 0;
        scopeHints = 4.5f;
        ApplyTelescope();
    }

    void LowerLens()
    {
        if (!WatchingSky)
            return;
        stationLens = -1;
        causeway?.SetOrbital(false);
        cam.transform.SetPositionAndRotation(lensPosition, lensRotation);
        cam.fieldOfView = lensFov;
        ResizeRayPlane();
        if (Controls != null)
            Controls.SuppressUntilNeutral();
    }

    void ResizeRayPlane()
    {
        if (!rayPlane)
            return;
        float h = 2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f);
        rayPlane.localScale = new Vector3(h * cam.aspect, h, 1);
    }

    bool ObserveSky(float dt)
    {
        if (!WatchingSky)
            return false;
        if (
            !OnCoast
            || paused
            || VoyagerMenuOpen
            || !causeway.Valid
            || outcome != ""
            || GameKeyDown(KeyCode.F7)
            || PadDown(PilotInput.Button.L1)
            || GameKeyDown(KeyCode.Escape)
            || PadDown(PilotInput.Button.Circle)
        )
        {
            LowerLens();
            return true;
        }
        if (GameKeyDown(KeyCode.E) || PadDown(PilotInput.Button.R1))
            ChangeLens((stationLens + 1) % 5);
        if (GameKeyDown(KeyCode.H) || PadDown(PilotInput.Button.Square))
            scopeHints = scopeHints > 0 ? 0 : 6;
        float Axis(KeyCode a, KeyCode b) => (GameKey(a) ? 1 : 0) - (GameKey(b) ? 1 : 0);
        float mouseX = automatedPlayback ? 0 : Input.GetAxisRaw("Mouse X") * MouseLookX;
        float mouseY = automatedPlayback ? 0 : Input.GetAxisRaw("Mouse Y") * MouseLookY;
        float delta = Mathf.Min(.075f, dt);
        scopeHints -= delta;
        scopeClock += delta;
        scopeYaw +=
            delta * 36 * (Controls.Look.x + Axis(KeyCode.RightArrow, KeyCode.LeftArrow))
            + mouseX * .58f;
        scopeTilt = Mathf.Clamp(
            scopeTilt
                + delta * 24 * (Controls.Look.y + Axis(KeyCode.UpArrow, KeyCode.DownArrow))
                + mouseY * .48f,
            -58,
            58
        );
        scopeRange = Mathf.Clamp(
            scopeRange + delta * .53f * (Controls.R2 - Controls.L2 + Axis(KeyCode.W, KeyCode.S)),
            -1,
            1
        );
        CameraTick(shipRotation, delta);
        // The disk is live while the remote optics are in use. No physics time
        // passes on the parked vehicle or a timed job while viewing the feed.
        Shader.SetGlobalFloat("_DiskClock", simSeconds + scopeClock);
        return true;
    }

    void ApplyTelescope()
    {
        float drift = preferences.motion ? Mathf.Sin(scopeClock * .15f) : 0;
        Vector3 centre,
            view,
            up,
            aim;
        float range;
        if (stationLens == 4)
        {
            // Look outward from the daylight side of Pelagos. This is the
            // same distant spiral sampled by the black hole and flight sky.
            Vector3 direction = new Vector3(-.7f, .4f, .6f).normalized;
            var home = causeway.Planet;
            var perch = home.body.P + direction * (float)home.body.radius * 1.64f;
            var pan = Quaternion.Euler(scopeTilt * .25f, scopeYaw * .25f, 0);
            cam.fieldOfView = 20.7f - 9.8f * scopeRange + drift * 1.38f;
            cam.transform.SetPositionAndRotation(
                perch,
                Quaternion.LookRotation(
                    pan * direction,
                    Quaternion.AngleAxis(32 + 5 * drift, direction) * Vector3.up
                )
            );
            ResizeRayPlane();
            return;
        }
        if (stationLens == 3)
        {
            var frost = ports[2];
            centre = frost.global - OriginGlobal;
            Vector3 axis = NivalisRings.Axis;
            var east = Vector3.Cross(axis, causeway.Starlight).normalized;
            var day = Vector3.ProjectOnPlane(causeway.Starlight, axis).normalized;
            view =
                Quaternion.AngleAxis(scopeYaw, axis)
                * (east - day * (.27f + .15f * drift) + axis * .255f).normalized;
            view = Quaternion.AngleAxis(scopeTilt, Vector3.Cross(view, axis).normalized) * view;
            up = Quaternion.AngleAxis(-17 + 4 * drift, view) * axis;
            range = frost.radius * (4.1f - scopeRange * 1.4f);
            aim = centre;
            cam.fieldOfView = 51;
        }
        else if (stationLens == 2)
        {
            var hole = ports[3];
            centre = hole.global - OriginGlobal;
            var dir =
                Quaternion.AngleAxis(scopeYaw, Vector3.up)
                * new Vector3(-.84f, .135f + .085f * drift, -.56f).normalized;
            view = Quaternion.AngleAxis(scopeTilt, Vector3.Cross(dir, Vector3.up).normalized) * dir;
            up = Quaternion.AngleAxis(28 + drift * 5, view) * Vector3.up;
            aim = centre;
            range = hole.radius * (12.86f - 3.22f * scopeRange);
            cam.fieldOfView = 64;
        }
        else
        {
            var planet = causeway.Planet;
            centre = planet.body.P;
            Vector3 star = causeway.Starlight;
            Vector3 east = Vector3.Cross(star, Vector3.forward).normalized;
            if (east.sqrMagnitude < .5f)
                east = Vector3.Cross(star, Vector3.up).normalized;
            Vector3 pole = Vector3.Cross(east, star).normalized;
            bool wide = stationLens == 1;
            var d =
                Quaternion.AngleAxis(scopeYaw, pole)
                * (east + star * (wide ? .86f + .18f * drift : -.165f + .10f * drift)).normalized;
            view = Quaternion.AngleAxis(scopeTilt, Vector3.Cross(d, pole)) * d;
            up = (star + pole * .58f).normalized;
            var offset = Vector3.ProjectOnPlane(star, view);
            aim =
                centre
                + (wide ? Vector3.zero : offset.normalized * ((float)planet.body.radius * .66f));
            range =
                (float)planet.body.radius
                * (wide ? 2.47f - .79f * scopeRange : 1.57f - .22f * scopeRange);
            cam.fieldOfView = wide ? 62 : 58;
        }
        var eye = centre + view * range;
        Vector3 line = aim - eye;
        if (Vector3.Cross(line.normalized, up).sqrMagnitude < .008f)
            up = Vector3.right;
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(line, up));
        ResizeRayPlane();
    }

    bool DrawGlassSky()
    {
        if (!WatchingSky)
            return false;
        if (scopeHints <= 0 || HelmetPhotoUI.BlocksControls)
            return true;
        string title =
            stationLens == 4 ? "THE VEIL   /   SPIRAL ARM"
            : stationLens == 3 ? "NIVALIS   /   THE LATTICE"
            : stationLens == 2 ? "UMBRA   /   PHOTON RING"
            : stationLens == 1 ? "PELAGOS   /   BLUE BASIN"
            : "PELAGOS   /   FIRST LIGHT";
        VBox(new Rect(35, 41, 390, 76), coastInk);
        FlightText(
            new Rect(52, 51, 352, 23),
            "ECHO POINT     /     LIVE OPTICS     0" + (stationLens + 1),
            15,
            coastMint,
            true
        );
        FlightText(new Rect(52, 76, 352, 34), title, 24, fieldIvory, true);
        VBox(new Rect(254, 912, 1092, 49), coastInk);
        FlightText(
            new Rect(263, 917, 1074, 37),
            PadMode
                ? "Right stick   Orbit     Triggers   Zoom     R1   Next     Square   HUD     L1   Return"
                : "Mouse / arrows   Orbit     W / S   Zoom     E   Next     H   HUD     F7   Return",
            21,
            fieldIvory,
            false,
            TextAnchor.MiddleCenter
        );
        return true;
    }
}
