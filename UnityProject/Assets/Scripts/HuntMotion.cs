using UnityEngine;

public sealed partial class SurfaceArt
{
    public sealed partial class CreatureView
    {
        internal HuntStrike cast;
        static readonly int FlexId = Shader.PropertyToID("_Flex");
        int[] tissue;
        float[] tension;
        float breath,
            liftL,
            liftR,
            sweep,
            rootLean;
        float reaction,
            reactionVelocity,
            recoilSide = 1,
            turn;
        Vector3 lastFront;
        internal float MaxFlex { get; private set; }
        internal float MaxForelift { get; private set; }
        internal int Responses { get; private set; }

        internal void BindTissues()
        {
            tissue = new int[renderers.Count];
            tension = new float[hips.Count];
            for (int j = 0; j < renderers.Count; j++)
            {
                var node = renderers[j].transform.parent;
                if (node == torso)
                    tissue[j] = -1;
                if (node == skull || node == jaw)
                    tissue[j] = -2;
                for (int i = 0; i < hips.Count; i++)
                {
                    if (node == hips[i])
                        tissue[j] = 1 + 2 * i;
                    if (node == knees[i])
                        tissue[j] = 2 + 2 * i;
                }
            }
        }

        // QA samples the values on the actual renderer after posing.
        internal bool CheckBindings()
        {
            bool jawLoad = false,
                ribs = false,
                thigh = false,
                shin = false;
            var data = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(data);
                Vector4 flex = data.GetVector(FlexId);
                if (flex.x == 3)
                    jawLoad = true;
                if (flex.x == 2)
                    ribs = true;
                if (flex.x == 1 && flex.y > .05f)
                {
                    if (flex.w > 0)
                        thigh = true;
                    else
                        shin = true;
                }
            }
            return jawLoad && ribs && thigh && shin;
        }

        internal void Flinch(float strength, bool weak)
        {
            if (reaction < .06f)
                recoilSide = -recoilSide;
            reactionVelocity = Mathf.Min(
                21,
                reactionVelocity
                    + Mathf.Lerp(5, 17, Mathf.Clamp01(strength / 85)) * (weak ? 1.27f : 1)
            );
            Responses++;
        }

        static float Ramp(float a, float b, float t) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void WeightShift(float dt, float time, float hurt, bool dead)
        {
            // Damped recoil lets the jaw lead and the ribs take up the impulse.
            reactionVelocity += (-192 * reaction - 21 * reactionVelocity) * dt;
            reaction = Mathf.Clamp(reaction + reactionVelocity * dt, -.16f, .85f);
            if (lastFront != Vector3.zero && dt > 0)
            {
                float yaw = Vector3.SignedAngle(lastFront, root.forward, root.up) / dt;
                turn = Mathf.Lerp(turn, Mathf.Clamp(yaw / 110, -1, 1), 1 - Mathf.Exp(-9 * dt));
            }
            lastFront = root.forward;
            var alive = 1 - collapse;
            float stress = cast?.Emphasis ?? brace;
            breath =
                (.5f + .5f * Mathf.Sin(time * (kind == 2 ? 1.9f : 3.47f) + instinct * 5.8f))
                * alive;
            float shrug = (hurt * .32f + reaction) * alive;
            var rib = torso.localPosition;
            rib.z -= shrug * .137f;
            float pitch = -shrug * 7,
                yawOffset = shrug * recoilSide * 9,
                roll = -turn * 4;
            float chin = shrug * 17,
                eyeTrack = -turn * 7;
            liftL = liftR = sweep = rootLean = 0;
            if (cast != null && !dead)
            {
                float wind = cast.Windup;
                float recovery = cast.Follow;
                float load = Ramp(.03f, .71f, wind) * (1 - Ramp(.71f, 1, wind));
                float push = cast.armed ? Ramp(.69f, 1, wind) : 1 - Ramp(0, .47f, recovery);
                float settle = Mathf.Sin(Mathf.PI * recovery) * (1 - recovery);
                float hand = cast.hand;
                switch (cast.move)
                {
                    case HuntMove.Rake:
                        // Cross the planted hind legs, carry one foreclaw over the arc.
                        sweep = hand * (.36f * load - .31f * push);
                        yawOffset += hand * (-20 * load + 22 * push - 6 * settle);
                        roll += hand * (9 * load - 11 * push);
                        rib.x += hand * (.13f * load - .09f * push);
                        if (hand > 0)
                            liftR = load * .55f;
                        else
                            liftL = load * .55f;
                        eyeTrack += hand * (12 * load - 11 * push);
                        break;
                    case HuntMove.Breach:
                        rib.y -= load * .173f;
                        rib.z += .19f * push;
                        pitch += load * 14 - push * 11;
                        chin += load * 6 - push * 16;
                        rootLean = .12f * push;
                        roll += hand * 4 * settle;
                        break;
                    case HuntMove.Quake:
                        liftL = .74f * load;
                        liftR = .78f * load;
                        rib.y += .21f * load - .13f * push;
                        rib.z -= .19f * load;
                        pitch += -17 * load + 8 * push;
                        chin += load * 7;
                        rootLean = -.14f * load;
                        break;
                    case HuntMove.Scissor:
                        roll += hand * (-13 * load + 8 * push);
                        yawOffset += hand * (-16 * load + 10 * push);
                        eyeTrack -= hand * 6 * push;
                        break;
                    case HuntMove.Furnace:
                        yawOffset += hand * (11 * load - 13 * push);
                        chin += 7 * push;
                        eyeTrack += hand * (18 * load - 16 * push);
                        break;
                    case HuntMove.Whiteout:
                        pitch += -15 * load + 9 * push;
                        chin -= push * 8;
                        rib.y -= .097f * push;
                        break;
                }
                if (wings != null)
                {
                    float flare = push * (1 - flight);
                    for (int j = 0; j < 2; j++)
                    {
                        float side = j == 0 ? -1 : 1;
                        float fan =
                            cast.move == HuntMove.Scissor ? (side == hand ? 46 : 19)
                            : cast.move == HuntMove.Whiteout ? 31
                            : 12;
                        wings[j].localRotation *= Quaternion.Euler(
                            -9 * flare,
                            -side * fan * flare,
                            -side * flare * 13
                        );
                    }
                }
                MaxForelift = Mathf.Max(MaxForelift, Mathf.Max(liftL, liftR));
            }
            else if (!dead && kind == 0)
            {
                // Forest stalkers feint with a shoulder. Scorpions flatten their body
                // before the sprint. The tusked hunter throws its mass up from below.
                float gather = brace * (1 - recoil);
                bool ice = species.biome == SurfaceEcology.Biome.Frozen;
                bool dune = species.biome == SurfaceEcology.Biome.Arid;
                float side = instinct > .5f ? 1 : -1;
                rib.y +=
                    (
                        ice ? -.138f
                        : dune ? -.105f
                        : -.067f
                    ) * gather;
                rib.z += recoil * (ice ? .084f : .17f);
                pitch +=
                    ice ? 17 * gather - 12 * recoil
                    : dune ? 8 * gather
                    : -9 * recoil;
                chin += ice ? -21 * recoil + 12 * gather : 7 * gather;
                if (!dune && !ice)
                {
                    roll += (gather * 14 - 11 * recoil) * side;
                    yawOffset += 13 * side * gather;
                    eyeTrack -= 10 * side * gather;
                }
            }
            else if (!dead && kind == 1)
            {
                // Ranged creatures coil before expelling a volley.
                pitch += brace * (species.biome == SurfaceEcology.Biome.Frozen ? -13 : 9);
                yawOffset += brace * Mathf.Sin(time * 5) * 5;
            }
            torso.localPosition = rib;
            torso.localRotation *= Quaternion.Euler(pitch, yawOffset, roll * alive);
            skull.localRotation *= Quaternion.Euler(-chin, eyeTrack, shrug * recoilSide * 11);
        }

        void LoadLimb(int i, float dt, float bend, float air, bool dead)
        {
            float flex = Mathf.InverseLerp(18, 124, bend);
            float contact = 1 - Mathf.Clamp01(air * 4 + flight);
            float side = homes[i].x > 0 ? 1 : -1;
            float outside = Mathf.Clamp01(.55f - turn * side * .39f);
            float load = dead
                ? 0
                : Mathf.Clamp01(
                    flex * .49f
                        + contact * (.21f + weight * outside * .39f)
                        + (i < 2 ? .33f : .12f) * (cast?.Emphasis ?? brace)
                        + reaction * .16f
                );
            tension[i] = Mathf.Lerp(
                tension[i],
                load,
                1 - Mathf.Exp(-dt * (load > tension[i] ? 19 : 8))
            );
            MaxFlex = Mathf.Max(MaxFlex, tension[i]);
        }

        Vector4 Tension(int part)
        {
            if (part == 0)
                return Vector4.zero;
            if (part == -2)
                return new Vector4(3, brace * .61f + recoil * .33f, breath, reaction);
            if (part == -1)
                return new Vector4(2, cast?.Emphasis ?? brace, breath, turn);
            return new Vector4(
                1,
                tension[(part - 1) / 2],
                part % 2 == 1 ? .72f : .83f,
                part % 2 == 1 ? 1 : -1
            );
        }
    }
}
