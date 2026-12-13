using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class FirstLightPlayTests
{
    [UnityTest]
    public IEnumerator CabinReferenceFrameSurvivesMovementAndSaveRoundTrip()
    {
        var deck = new GameObject("Test cabin reference frame");
        try
        {
            var route = Resources.Load<FirstLightSettings>("FirstLightRoute");
            Assert.That(route, Is.Not.Null);
            var run = new FirstLightVoyage
            {
                beat = FirstLightBeat.Station,
                cabinWatch = true,
                localFeet = new Vector3(1, 0, 4),
            };
            var saved = JsonUtility.ToJson(run);
            deck.transform.SetPositionAndRotation(
                new Vector3(12600, 267, 31),
                Quaternion.Euler(17, 71, 5)
            );
            yield return null;
            var restored = JsonUtility.FromJson<FirstLightVoyage>(saved);
            var feet = deck.transform.TransformPoint(restored.localFeet);
            Assert.That(
                Vector3.Distance(deck.transform.InverseTransformPoint(feet), run.localFeet),
                Is.LessThan(.002f)
            );
            Assert.That(restored.Valid(), Is.True);
            Assert.That(restored.OnDeck, Is.True);
        }
        finally
        {
            Object.Destroy(deck);
        }
    }
}
