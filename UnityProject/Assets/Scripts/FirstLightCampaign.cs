using System;

[Serializable]
public sealed class FirstLightCampaign : FirstLightVoyage
{
    public bool squall;
    public float squallWeight;
    public FirstLightCivicState civic = new FirstLightCivicState();

    public static bool Valid(FirstLightCampaign record) =>
        record == null
        || record.Valid()
            && record.squallWeight >= 0
            && record.squallWeight <= 1
            && FirstLightCivicState.Valid(record.civic);
}
