using System.Collections.Generic;
using UnityEngine;

// Uses the same people, service line, timetable and cart integrator as the live waterfront.
// The campaign runner also observes the rendered actors after the actual player leaves the lift.
internal static class FirstLightCivicChecks
{
    public static void Run(Dictionary<string, bool> checks)
    {
        var record = new FirstLightCivicState();
        using var port = new FirstLightCivic(record);
        var plaza = new Vector2(-72.1f, 154.3f);
        const float step = .05f;
        bool safe = true,
            pedestrians = false,
            withheld = false,
            released = false,
            heldCup = false;
        int maximumQueue = 0;
        for (int frame = 0; frame < 2800; frame++)
        {
            port.Tick(step, plaza, true, 2, .21f, 372 + frame * step * .65f);
            bool walking =
                port.Signal == QuayInterval.Walk || port.Signal == QuayInterval.Finishing;
            if (port.OnCrossing > 0 && walking)
                pedestrians = true;
            if (walking && port.StoppedCarts > 0)
                withheld = true;
            if (withheld && port.MovingCarts > 0 && port.Signal == QuayInterval.Freight)
                released = true;
            maximumQueue = Mathf.Max(maximumQueue, port.QueueLength);
            for (int j = 0; j < FirstLightCivic.Count; j++)
            {
                var citizen = port.Person(j);
                heldCup |= citizen.cup;
                foreach (float d in record.cartDistance)
                {
                    Vector2 cart = FirstLightCivic.Lane(d),
                        gap = citizen.position - cart;
                    if (
                        Mathf.Abs(cart.x - FirstLightCivic.Crossing.x) < 1.65f
                        && Mathf.Abs(gap.x) < 1.38f
                        && Mathf.Abs(gap.y) < .89f
                    )
                        safe = false;
                }
            }
        }
        checks["quay_signal_holds_actual_freight_and_reopens_after_pedestrians"] =
            pedestrians
            && withheld
            && released
            && safe
            && port.PedestrianPhases >= 2
            && port.VehiclePasses >= 1;
        checks["staff_serves_a_queued_customer_and_porters_deliver_physical_loads"] =
            maximumQueue >= 2 && heldCup && port.CupsServed >= 1 && port.CargoDeliveries >= 1;
        string checkpoint = JsonUtility.ToJson(record);
        var restored = JsonUtility.FromJson<FirstLightCivicState>(checkpoint);
        using var copy = new FirstLightCivic(restored);
        bool persisted = restored.Validate() && FirstLightCivicState.Valid(null);
        for (int i = 0; i < 80; i++)
        {
            port.Tick(step, plaza, true, 2, .24f, 510);
            copy.Tick(step, plaza, true, 2, .24f, 510);
        }
        checks["loaded_quay_resumes_exact_queue_vehicle_and_walking_positions"] =
            persisted && JsonUtility.ToJson(record) == JsonUtility.ToJson(restored);
        int sheltered = 0;
        for (int i = 0; i < 2400; i++)
        {
            port.Tick(step, plaza, true, 2, .95f, 734);
            sheltered = Mathf.Max(sheltered, port.InShelter);
        }
        var lunch = port.Shift;
        int count = port.CupsServed;
        for (int i = 0; i < 1600; i++)
            port.Tick(step, plaza, true, 2, .12f, 1380);
        checks["daylight_lunch_storm_cover_and_night_shift_reach_different_appointments"] =
            sheltered >= 3
            && lunch == QuayShift.Lunch
            && port.Shift == QuayShift.NightWatch
            && !port.CafeOpen
            && port.QueueLength == 0
            && port.InShelter == 0
            && port.CupsServed == count;
        Debug.Log(
            $"FIRST_LIGHT_CIVIC served={port.CupsServed} deliveries={port.CargoDeliveries} queue={maximumQueue} shelter={sheltered} walk={port.PedestrianPhases} traffic={port.VehiclePasses} clearance={safe}"
        );
    }
}
