using NUnit.Framework;
using UnityEngine;

public sealed class GlassworksLineTests
{
    static FirstLightVoyage RoundTrip(FirstLightVoyage source)
    {
        Assert.That(source.Valid(), Is.True);
        var restored = JsonUtility.FromJson<FirstLightVoyage>(JsonUtility.ToJson(source));
        Assert.That(restored.Valid(), Is.True);
        return restored;
    }

    [Test]
    public void OldMotorPoolRecordIsStillAtStreetLevel()
    {
        var legacy = JsonUtility.FromJson<FirstLightVoyage>("{\"version\":1,\"beat\":5}");
        Assert.That(legacy.Valid(), Is.True);
        Assert.That(legacy.CanUseLine, Is.True);
        Assert.That(legacy.tramLeg, Is.Zero);
        Assert.That(legacy.HasLens, Is.False);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void LineRoundTripPreservesMainJourneyAndOptic(int choice)
    {
        var save = new FirstLightVoyage
        {
            beat = choice == 0 ? FirstLightBeat.MotorPool : FirstLightBeat.Complete,
            disposition = choice,
            onShore = choice != 0,
            returnPhase = choice == 0 ? 0 : 3,
            circuit = choice == 0 ? 0 : 3,
            localFeet = new Vector3(-13.4f, 5.1f, -29.4f),
            boardingFrom = 4.21f,
        };
        var original = save.beat;
        save.StartLineTrip();
        Assert.That(save.tramLeg, Is.EqualTo(1));
        save.tramSeconds = 12.21f;
        save = RoundTrip(save);
        save.EndLineTrip(true);
        save.annealSeconds = 1.31f;
        save = RoundTrip(save);
        Assert.That(save.AtGlassworks, Is.True);
        save.annealSeconds = 0;
        save.glassLenses |= 1 << choice;
        save.localFeet = new Vector3(-132, 11.24f, -29.3f);
        save.StartLineTrip();
        Assert.That(save.tramLeg, Is.EqualTo(3));
        save = RoundTrip(save);
        save.EndLineTrip(false);
        save = RoundTrip(save);
        Assert.That(save.HasLens, Is.True);
        Assert.That(save.beat, Is.EqualTo(original));
        Assert.That(save.disposition, Is.EqualTo(choice));
        Assert.That(save.returnPhase, Is.EqualTo(choice == 0 ? 0 : 3));
        Assert.That(save.tramLeg, Is.Zero);
        Assert.That(save.localFeet, Is.EqualTo(new Vector3(-13.4f, 5.1f, -29.4f)));
    }

    [Test]
    public void CargoAndSignalPanelTakePrecedence()
    {
        var f = new FirstLightVoyage
        {
            beat = FirstLightBeat.Complete,
            disposition = 1,
            onShore = true,
            returnPhase = 2,
        };
        f.StartLineTrip();
        Assert.That(f.tramLeg, Is.Zero);
        f.atPanel = true;
        Assert.That(f.CanUseLine, Is.False);
    }

    [Test]
    public void DamagedTripRecordsCannotStrandThePlayer()
    {
        var f = new FirstLightVoyage
        {
            beat = FirstLightBeat.Cafe,
            localFeet = new Vector3(-13.4f, 5.1f, -29.4f),
        };
        f.StartLineTrip();
        f.tramSeconds = float.NaN;
        Assert.That(f.Valid(), Is.False);
        f.tramSeconds = FirstLightVoyage.LineDuration + .01f;
        Assert.That(f.Valid(), Is.False);
        f.tramSeconds = 0;
        f.tramEntry = Vector3.zero;
        Assert.That(f.Valid(), Is.False);
        f.EndLineTrip(true);
        f.localFeet = Vector3.zero;
        Assert.That(f.Valid(), Is.False);
        f.EndLineTrip(false);
        f.glassLenses = 8;
        Assert.That(f.Valid(), Is.False);
    }
}
