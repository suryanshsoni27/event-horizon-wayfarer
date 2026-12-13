using System;

[Serializable]
public sealed class FirstLightCampaign : FirstLightVoyage
{
    public FirstLightCivicState civic = new FirstLightCivicState();

    public static bool Valid(FirstLightCampaign record) =>
        record == null || record.Valid() && FirstLightCivicState.Valid(record.civic);
}
