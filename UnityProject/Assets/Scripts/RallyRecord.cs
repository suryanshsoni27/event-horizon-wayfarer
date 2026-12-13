using System;
using UnityEngine;

public enum RallyPhase
{
    Idle,
    Countdown,
    Racing,
    Finished,
    Retired,
}

public enum RallyRetirement
{
    None,
    LeftCourse,
    LeftRover,
    TimeLimit,
    LostVehicle,
}

[Serializable]
public struct RallyDriver
{
    public float metres,
        speed,
        lane,
        steer,
        finishTime;
    public bool braking;
}

[Serializable]
public struct RallyRecord
{
    public const int Laps = 2,
        Rivals = 3,
        FinishAward = 50,
        WinAward = 75,
        ScienceAward = 20;
    public const float TimeLimit = 360;
    public RallyPhase phase;
    public RallyRetirement reason;
    public int gates,
        finishes,
        wins,
        bestPlace,
        lastPlace,
        rewardAlloy,
        rewardScience;
    public float countdown,
        elapsed,
        lapStart,
        lastLap,
        fastestThisRun,
        bestRace,
        bestLap,
        offCourse;
    public RallyDriver[] drivers;
    public bool IsLive => phase == RallyPhase.Countdown || phase == RallyPhase.Racing;
    public static int FinalGateCount => 1 + Laps * DawnportRallyCourse.GateCount;

    public void StandDown()
    {
        this = new RallyRecord
        {
            finishes = finishes,
            wins = wins,
            bestPlace = bestPlace,
            bestRace = bestRace,
            bestLap = bestLap,
        };
    }

    public void Begin()
    {
        StandDown();
        phase = RallyPhase.Countdown;
        countdown = 3;
        drivers = new RallyDriver[Rivals];
        for (int i = 0; i < Rivals; i++)
            drivers[i] = new RallyDriver
            {
                metres = i == 0 ? -3.3f : -12.5f,
                lane = i == 1 ? -2.15f : 2.15f,
            };
    }

    public void Retire(RallyRetirement cause)
    {
        if (!IsLive)
            return;
        reason = cause;
        phase = RallyPhase.Retired;
    }

    public void Cross(int place)
    {
        if (phase != RallyPhase.Racing || gates >= FinalGateCount)
            return;
        gates++;
        if (gates == 1)
        {
            lapStart = elapsed;
            return;
        }
        if ((gates - 1) % DawnportRallyCourse.GateCount != 0)
            return;
        lastLap = Mathf.Max(.01f, elapsed - lapStart);
        lapStart = elapsed;
        fastestThisRun = fastestThisRun > 0 ? Mathf.Min(lastLap, fastestThisRun) : lastLap;
        if (gates < FinalGateCount)
            return;
        phase = RallyPhase.Finished;
        lastPlace = Mathf.Clamp(place, 1, Rivals + 1);
        rewardAlloy = finishes == 0 ? FinishAward : 0;
        if (lastPlace == 1)
        {
            if (wins == 0)
            {
                rewardAlloy += WinAward;
                rewardScience = ScienceAward;
            }
            wins = Mathf.Min(1000000, wins + 1);
        }
        finishes = Mathf.Min(1000000, finishes + 1);
        bestPlace = bestPlace == 0 ? lastPlace : Mathf.Min(bestPlace, lastPlace);
        bestRace = bestRace > 0 ? Mathf.Min(bestRace, elapsed) : elapsed;
        bestLap = bestLap > 0 ? Mathf.Min(bestLap, fastestThisRun) : fastestThisRun;
    }

    static bool Within(float n, float lo, float hi) => n >= lo && n <= hi;

    public bool Validate()
    {
        if (
            !Enum.IsDefined(typeof(RallyPhase), phase)
            || !Enum.IsDefined(typeof(RallyRetirement), reason)
            || gates < 0
            || gates > FinalGateCount
            || finishes < 0
            || finishes > 1000000
            || wins < 0
            || wins > finishes
            || bestPlace < 0
            || bestPlace > Rivals + 1
            || lastPlace < 0
            || lastPlace > Rivals + 1
            || (finishes == 0) != (bestPlace == 0)
            || (finishes == 0) != (bestRace == 0)
            || (finishes == 0) != (bestLap == 0)
            || (wins > 0) != (bestPlace == 1)
            || (phase == RallyPhase.Retired) != (reason != RallyRetirement.None)
            || !Within(countdown, 0, 3)
            || !Within(elapsed, 0, TimeLimit)
            || !Within(lapStart, 0, elapsed)
            || !Within(lastLap, 0, elapsed + .01f)
            || !Within(fastestThisRun, 0, elapsed + .01f)
            || !Within(bestRace, 0, TimeLimit)
            || !Within(bestLap, 0, bestRace)
            || !Within(offCourse, 0, 12)
            || (
                rewardAlloy != 0
                && rewardAlloy != FinishAward
                && rewardAlloy != WinAward
                && rewardAlloy != FinishAward + WinAward
            )
            || (rewardScience != 0 && rewardScience != ScienceAward)
        )
            return false;
        if (phase == RallyPhase.Idle)
            return gates == 0
                && elapsed == 0
                && lastPlace == 0
                && rewardAlloy == 0
                && rewardScience == 0;
        if (drivers == null || drivers.Length != Rivals)
            return false;
        foreach (var d in drivers)
            if (
                !Within(d.metres, -14, Laps * DawnportRallyCourse.Length + 1)
                || !Within(d.lane, -9, 9)
                || !Within(d.speed, 0, 35)
                || !Within(d.steer, -1, 1)
                || !Within(d.finishTime, 0, elapsed + .02f)
            )
                return false;
        if (phase == RallyPhase.Finished)
            return gates == FinalGateCount && lastPlace > 0 && finishes > 0 && fastestThisRun > 0;
        return lastPlace == 0
            && rewardAlloy == 0
            && rewardScience == 0
            && gates < FinalGateCount
            && (phase != RallyPhase.Countdown || gates == 0 && elapsed == 0);
    }
}

public struct RallyRivalFrame
{
    public string name;
    public int place,
        livery;
    public Vector3 position,
        forward,
        up;
    public float speed,
        steer,
        metres;
    public bool braking,
        finished;
}

public struct RallyFrame
{
    public RallyPhase phase;
    public RallyRetirement reason;
    public int place,
        lap,
        laps,
        nextGate,
        gateCount,
        gates,
        finishes,
        wins,
        bestPlace,
        rewardAlloy,
        rewardScience;
    public float countdown,
        elapsed,
        lapTime,
        lastLap,
        bestLap,
        bestRace,
        progress,
        speed,
        distanceToGate,
        gapToLeader,
        lead,
        length,
        offCourse;
    public Vector3 gatePosition,
        gateForward,
        up;
    public RallyRivalFrame[] rivals;
}
