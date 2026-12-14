using UnityEngine;

// The command desk and the streamed shell use the same astronomical ratios.
// The flight map still uses compressed distances. The reference lens is in km.
public static class DysonScale
{
    public const double SunKm = 695700,
        EarthKm = 6371,
        OrbitKm = 14960000;
    public const float Star = 1750;
    public const float Radius = (float)(OrbitKm / SunKm * Star);
    public const float View = Radius * 2.36f;
    public const int Sectors = 12,
        Fields = 56,
        Rafts = 32;
}

public sealed partial class CivilizationModel
{
    // Zero pending locks is the pre-commissioning save format. In-flight work from
    // that format finishes without another payment or an unexpected lock screen.
    public int dysonPending,
        dysonTrips;
    public bool Tuning => dysonWorking && dysonPending > 0;
    public int LockCount => 2 + dysonBuilt / 3 + (dysonBuilt == 11 ? 2 : 0);
    public int SectorAlloy => 260 + 26 * dysonBuilt + 45 * (dysonBuilt / 3);
    public int SectorEnergy => 160 + 20 * dysonBuilt;
    public int SectorScience => 75 + 9 * dysonBuilt;
    public int YardsNeeded => dysonBuilt >= 8 ? 2 : 1;
    public int LabsNeeded => 1 + dysonBuilt / 4;
    public int LaunchesNeeded => 1 + dysonBuilt / 3;
    public int WorldsNeeded => dysonBuilt >= 8 ? 3 : 2;

    static readonly string[] SectorNames =
    {
        "First mirror",
        "The long baseline",
        "Waking arc",
        "Polar splice",
        "Heat exchange",
        "Night current",
        "East of the terminator",
        "A second dawn",
        "The outer braid",
        "Flare season",
        "Convergence",
        "The last meridian",
    };
    public string SectorName => dysonBuilt >= 12 ? "Crown of light" : SectorNames[dysonBuilt];

    public bool ReadyForDyson(int system, out string why)
    {
        why = "";
        if (system < 0 || system >= 32)
            why = "Select a core star on the chart.";
        else if (dysonBuilt >= 12)
            why = "All twelve sectors are online.";
        else if (dysonWorking)
            why = Tuning ? "Resume alignment." : "Assembly in progress.";
        else if (dysonBuilt > 0 && system != dysonSystem)
            why = "Finish the array at its original star.";
        else if (Level < 3 || colonies.Count < WorldsNeeded)
            why = $"Settle {WorldsNeeded} worlds and launch a survey rocket.";
        else if (Count(6) < YardsNeeded)
            why = $"Complete {YardsNeeded} orbital shipyards.";
        else if (Count(4) < LabsNeeded)
            why = $"Complete {LabsNeeded} observatories.";
        else if (launches < LaunchesNeeded)
            why = $"Complete {LaunchesNeeded} survey launches.";
        else if (Count(2) < 1 || Count(3) < 1)
            why = "Build a foundry and a solar farm.";
        else if (!CanPay(SectorAlloy, SectorEnergy, SectorScience))
            why = "Stockpile the highlighted construction costs.";
        return why.Length == 0;
    }

    public bool BeginDyson(int system, out string why)
    {
        if (!ReadyForDyson(system, out why))
            return false;
        if (!Pay(SectorAlloy, SectorEnergy, SectorScience))
            return false;
        dysonSystem = system;
        dysonPending = LockCount;
        dysonWorking = true;
        dysonWork = 0;
        return true;
    }
}

// One local attempt. The campaign owns completed links and paid work, never
// a half-pressed control, a render frame count or a wall-clock timestamp.
public sealed class DysonAlignment
{
    public enum Result
    {
        Tracking,
        Synced,
        Flare,
        Overheat,
        Timeout,
        Complete,
    }

    public readonly CivilizationModel Model;
    readonly float tier,
        assist;
    float t,
        recover;
    public Vector2 Pilot { get; private set; }
    public float Heat { get; private set; }
    public float Progress { get; private set; }
    public float TimeLeft { get; private set; }
    public bool Holding { get; private set; }
    public bool Cooling { get; private set; }
    public Result Last { get; private set; }
    public bool Settling => recover > 0;
    public float Tolerance => (.215f - .105f * tier) * assist;
    public float Period => 5.6f - 2.35f * tier;
    public float ToFlare => Period - t % Period;
    public bool Flare => ToFlare < .67f;
    public float Window => (10f - 4.2f * tier) * assist;
    public float Required => (.72f + .57f * tier) / assist;
    public int Link => Model.LockCount - Model.dysonPending;
    public Vector2 Target => Track(0);
    public bool Inside => (Target - Pilot).sqrMagnitude <= Tolerance * Tolerance;

    public Vector2 Track(float ahead)
    {
        float step = t + ahead;
        int k = Model.dysonBuilt + Model.dysonSystem * 7 + Link * 3;
        float sign = k % 2 == 0 ? 1 : -1;
        float phase = k * 2.39996f + sign * step * (.41f + tier * .74f) / assist;
        float r = .57f + (.03f + tier * .12f) * Mathf.Sin(step * 2.15f + k);
        // The last four sectors also reverse along the vertical axis.
        return new Vector2(Mathf.Cos(phase), Mathf.Sin(phase * (tier >= .72f ? 2 : 1)) * .84f) * r;
    }

    public DysonAlignment(CivilizationModel model, int difficulty)
    {
        Model = model;
        tier = Mathf.Clamp01(model.dysonBuilt / 11f);
        assist =
            difficulty == 0 ? 1.32f
            : difficulty == 2 ? .86f
            : 1;
        TimeLeft = Window;
    }

    public Result Step(float elapsed, Vector2 input, bool energize, bool vent)
    {
        if (!Model.Tuning || elapsed <= 0 || float.IsNaN(elapsed))
            return Result.Tracking;
        elapsed = Mathf.Min(elapsed, .1f);
        while (elapsed > 0)
        {
            float dt = Mathf.Min(.01f, elapsed);
            elapsed -= dt;
            if (recover > 0)
            {
                recover -= dt;
                continue;
            }
            t += dt;
            TimeLeft -= dt;
            Cooling = vent;
            Holding = energize && !vent;
            Pilot = Vector2.ClampMagnitude(
                Pilot + Vector2.ClampMagnitude(input, 1) * dt * (vent ? 1.58f : 2.05f),
                .93f
            );
            bool linked = Holding && Inside;
            Heat = Mathf.Clamp01(
                Heat
                    + dt
                        * (
                            vent ? -1.18f
                            : Holding ? (linked ? .33f : .91f)
                            : -0.16f
                        )
            );
            Progress = Mathf.Clamp01(
                Progress
                    + dt
                        * (
                            linked ? 1 / Required
                            : vent ? -.075f
                            : -.25f
                        )
            );
            Result result =
                Flare && Holding ? Result.Flare
                : Heat >= 1 ? Result.Overheat
                : TimeLeft <= 0 ? Result.Timeout
                : Progress >= 1 ? Result.Synced
                : Result.Tracking;
            if (result == Result.Tracking)
                continue;
            if (result == Result.Synced)
            {
                Model.dysonPending--;
                if (Model.dysonPending == 0)
                    result = Result.Complete;
                Heat *= .72f;
            }
            else
            {
                Model.dysonPending = Mathf.Min(Model.LockCount, Model.dysonPending + 1);
                Model.dysonTrips = Mathf.Min(1000000, Model.dysonTrips + 1);
                Heat = 0;
                t = 0;
                Pilot = Vector2.zero;
            }
            Last = result;
            Progress = 0;
            TimeLeft = Window;
            Holding = Cooling = false;
            recover = result == Result.Synced ? .48f : 1.08f;
            return result;
        }
        return Result.Tracking;
    }
}
