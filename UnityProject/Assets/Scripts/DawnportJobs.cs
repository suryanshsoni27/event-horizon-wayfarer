using System;
using UnityEngine;

public static class DawnportJobs
{
    [Serializable]
    public struct Progress
    {
        public int completed;
        public int stop;
        public bool accepted;

        public bool Validate()
        {
            return completed >= 0
                && completed <= Jobs.Length
                && (
                    accepted
                        ? completed < Jobs.Length
                            && stop >= 0
                            && stop <= Jobs[completed].Stops.Length
                        : stop == 0
                );
        }
    }

    public readonly struct Stop
    {
        public readonly string Name;
        public readonly Vector2 Position;
        public readonly bool Drive;

        public Stop(string name, Vector2 position, bool drive = false)
        {
            Name = name;
            Position = position;
            Drive = drive;
        }
    }

    public sealed class Job
    {
        public readonly string Name;
        public readonly string Description;
        public readonly int Alloy,
            Energy,
            Science;
        public readonly Stop[] Stops;

        public Job(
            string name,
            string description,
            int alloy,
            int energy,
            int science,
            params Stop[] stops
        )
        {
            Name = name;
            Description = description;
            Alloy = alloy;
            Energy = energy;
            Science = science;
            Stops = stops;
        }
    }

    public static readonly Job[] Jobs =
    {
        new Job(
            "First shipment",
            "Collect a freight manifest and take it to the market exchange.",
            45,
            0,
            10,
            new Stop("Collect the freight manifest", new Vector2(11, 15)),
            new Stop("Deliver to the exchange", DawnportLayout.Exchange)
        ),
        new Job(
            "Keep the lights on",
            "Rebalance the port's two power substations.",
            25,
            65,
            0,
            new Stop("Reset west substation", new Vector2(-38, 22)),
            new Stop("Synchronize east substation", new Vector2(42, 29))
        ),
        new Job(
            "Clear channel",
            "Calibrate the ridge antenna and confirm reception at dispatch.",
            20,
            0,
            55,
            new Stop("Calibrate ridge antenna", new Vector2(-35, -35)),
            new Stop("Confirm reception at dispatch", new Vector2(-10, 3))
        ),
        new Job(
            "Ground freight",
            "Collect a cargo seal, then take your rover through both checkpoints.",
            85,
            30,
            20,
            new Stop("Collect a cargo seal at the garage", DawnportLayout.Garage),
            new Stop("Drive through checkpoint A", new Vector2(0, 28), true),
            new Stop("Drive through checkpoint B", new Vector2(0, -21), true)
        ),
    };

    public static Stop Target(Progress progress)
    {
        if (progress.accepted && progress.stop < Jobs[progress.completed].Stops.Length)
            return Jobs[progress.completed].Stops[progress.stop];
        string name = progress.accepted ? "Report to dispatch" : "Dawnport dispatch";
        return new Stop(name, DawnportLayout.NoticeBoard);
    }
}
