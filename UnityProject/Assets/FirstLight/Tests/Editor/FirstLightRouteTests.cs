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

    [TestCase(1)]
    [TestCase(2)]
    public void OldEndingCanStartVisitAndRestorePartiallyMatchedConsole(int disposition)
    {
        // Numeric value from a completed v0.15 campaign. A reordered enum must fail this test.
        var f = JsonUtility.FromJson<FirstLightVoyage>(
            "{\"version\":1,\"beat\":15,\"disposition\":" + disposition + "}"
        );
        Assert.That(f.Valid(), Is.True);
        Assert.That(f.Active, Is.False);
        f.onShore = true;
        f.returnPhase = 2;
        f.atPanel = true;
        Assert.That(f.InQuay && f.Returning, Is.True);
        Assert.That(f.ConnectCircuit(), Is.False);
        for (int index = 0; index < 3; index++)
        {
            for (int j = 0; j < 6 && f.dial != f.PanelTarget; j++)
                f.TurnDial(disposition == 1 ? 1 : -1);
            Assert.That(f.ConnectCircuit(), Is.True);
            f = JsonUtility.FromJson<FirstLightVoyage>(JsonUtility.ToJson(f));
            Assert.That(f.circuit, Is.EqualTo(index + 1));
            Assert.That(f.Valid(), Is.True);
        }
        Assert.That(f.atPanel, Is.False);
        Assert.That(f.returnPhase, Is.EqualTo(3));
        Assert.That(f.CloseReturn(), Is.True);
        Assert.That(f.CloseReturn(), Is.False);
        Assert.That(f.ConnectCircuit(), Is.False);
        Assert.That(f.Valid(), Is.True);
    }

    [Test]
    public void DamagedReturnRecordsCannotGrantRewardsOrStrandThePlayer()
    {
        var f = new FirstLightVoyage
        {
            beat = FirstLightBeat.Complete,
            disposition = 2,
            onShore = true,
        };
        f.returnPhase = 3;
        Assert.That(f.Valid(), Is.False);
        f.circuit = 3;
        f.atPanel = true;
        Assert.That(f.Valid(), Is.False);
        f.atPanel = false;
        f.dial = 6;
        Assert.That(f.Valid(), Is.False);
        f.dial = 0;
        f.shoreSeconds = float.NaN;
        Assert.That(f.Valid(), Is.False);
    }
}
