using NUnit.Framework;
using UnityEngine;

public sealed class FirstLightRouteTests
{
    [Test]
    public void RouteAssetResolvesAtTheProductionPath()
    {
        var route = Resources.Load<FirstLightSettings>("FirstLightRoute");
        Assert.That(route, Is.Not.Null);
        Assert.That(route.climbMetres, Is.GreaterThan(100));
        Assert.That(route.liftSeconds, Is.InRange(3, 30));
    }

    [TestCase(0, 0, 0, true)]
    [TestCase(0, 13, 0, false)]
    public void SweptGateDoesNotTunnelOrCountAdjacentFlight(
        float x,
        float y,
        float z,
        bool expected
    )
    {
        Assert.That(
            FirstLightSettings.SweptGate(
                Vector3.back * 60,
                Vector3.forward * 60,
                new Vector3(x, y, z),
                12
            ),
            Is.EqualTo(expected)
        );
    }

    [Test]
    public void MilestoneRequiresARecordedChoice()
    {
        var save = new FirstLightVoyage();
        Assert.That(save.Valid(), Is.True);
        save.Advance(FirstLightBeat.Complete);
        Assert.That(save.Valid(), Is.False);
        save.disposition = 1;
        Assert.That(
            JsonUtility.FromJson<FirstLightVoyage>(JsonUtility.ToJson(save)).Valid(),
            Is.True
        );
        save.localFeet = new Vector3(float.NaN, 0, 0);
        Assert.That(save.Valid(), Is.False);
    }

    [Test]
    public void LocalReceiverClockSlowsOnApproach()
    {
        Assert.That(
            FirstLightSettings.ClockRatio(6),
            Is.LessThan(FirstLightSettings.ClockRatio(16))
        );
        Assert.That(FirstLightSettings.ClockRatio(1), Is.InRange(0f, .02f));
    }
}
