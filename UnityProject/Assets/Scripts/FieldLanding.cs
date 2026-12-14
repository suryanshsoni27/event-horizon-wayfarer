using UnityEngine;

public sealed partial class DefenseGame
{
    void LandAtArchive(Port port)
    {
        expedition.ResetCrew();
        surface.Sync();
        ResetRover();
        cruising = landingAssist = cruiseBraking = paused = false;
        chartSystem = port.system;
        chartPort = port.index;
        var site = port.story.Landing(
            port.radius,
            PlanetExpedition.SurfaceSeed(port.seed, port.radius, expedition.LandscapeVersion)
        );
        player = Make(
            port.global - OriginGlobal + site.Point(StoryLanding.Pad, 0.65f),
            Vector3.zero
        );
        shipRotation = desiredRotation = site.Rotation;
        FloatingOrigin();
        Stream(true);
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        expedition.Status(player);
        GroundBoard();
        chapterBanner = toastTime = 0;
        StoryTick(0, true);
    }

    void MoveSurveyCrew(Vector3 at)
    {
        var site = storyStation.Planet.storySite;
        var crew = expedition.Capture();
        crew.onFoot = true;
        crew.foot = Make(at, Vector3.zero);
        crew.heading = site.Forward;
        crew.yaw = 0;
        crew.pitch = 7;
        expedition.Restore(crew);
        expedition.SetAim(at + site.Forward * 20);
        expedition.Status(player);
        surface.Sync();
        StoryTick(0, true);
    }
}
