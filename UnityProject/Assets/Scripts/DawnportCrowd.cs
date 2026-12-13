using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

public sealed class DawnportCrowd : IDisposable
{
    // Routes use sidewalks and the marked crossings. Stops near the market and garage
    // hold residents long enough to interact. Lane offsets keep the groups from marching in sync.
    static readonly Vector2[][] Routes =
    {
        new[]
        {
            new Vector2(-7.8f, 94),
            new Vector2(-7.8f, 76),
            new Vector2(-7.8f, 38),
            new Vector2(7.8f, 38),
            new Vector2(7.8f, 76),
            new Vector2(7.8f, 91),
            new Vector2(-7.8f, 91),
        },
        new[]
        {
            new Vector2(8.1f, 38),
            new Vector2(8.1f, 23),
            new Vector2(8.1f, -18),
            new Vector2(-8.1f, -18),
            new Vector2(-8.1f, 8),
            new Vector2(-8.1f, 38),
        },
        new[]
        {
            new Vector2(-14, 74),
            new Vector2(-20, 76),
            new Vector2(-17, 67),
            new Vector2(-16, 52),
            new Vector2(-19, 48),
            new Vector2(-13, 49),
        },
        new[]
        {
            new Vector2(8, 76),
            new Vector2(15, 82),
            new Vector2(19, 83),
            new Vector2(18, 74),
            new Vector2(15, 66),
            new Vector2(8, 66),
        },
        new[]
        {
            new Vector2(7.8f, 38),
            new Vector2(14, 40),
            new Vector2(17, 38),
            new Vector2(16, 26),
            new Vector2(12, 23),
            new Vector2(7.8f, 23),
        },
        new[]
        {
            new Vector2(-8, 31),
            new Vector2(-16, 29),
            new Vector2(-18, 16),
            new Vector2(-17, 9),
            new Vector2(-10, 8),
            new Vector2(-8, 8),
        },
    };
    static readonly string[] Roles =
    {
        "Pilot",
        "Technician",
        "Trader",
        "Mechanic",
        "Quartermaster",
        "Surveyor",
    };
    static readonly string[] Lines =
    {
        "Come through the arrival gate when you land. Dispatch posts new work there.",
        "The solar feeds are out of phase. I can keep the lights on until someone resets both panels.",
        "Those haulers bring supplies in from the ridge. The fresh crates go straight to the exchange.",
        "Take the center lane in the rover and slow down at the white crossings.",
        "I need a clean manifest before I can send this consignment uphill.",
        "Signal fades on the far side of the ridge. The receiver by dispatch can confirm a clean channel.",
    };
    static readonly string[] ReliefLines =
    {
        "Tower held that last approach open for you. All six signatures are in the arrivals book.",
        "The shield coupler held. I've kept Lantern Seven's last transmission on my bench.",
        "Breakfast is on the stove for the six from Lantern. They asked for anything but ration bars.",
        "Garage is charging you half rate from here on. The crew asked us to put it in writing.",
        "I've changed the manifest. Six bunks, six blankets, six rides home.",
        "My sister was in the port seat. She said she could see your lights the whole way in.",
    };
    static readonly string[] Names =
    {
        "Mara",
        "Kian",
        "Sol",
        "Neri",
        "Idris",
        "Tavi",
        "Asha",
        "Ren",
        "Lio",
        "Yara",
        "Venn",
        "Paz",
    };
    static readonly Color[] Fabrics =
    {
        new Color(.18f, .34f, .40f),
        new Color(.48f, .20f, .060f),
        new Color(.43f, .30f, .19f),
        new Color(.13f, .25f, .21f),
        new Color(.35f, .36f, .30f),
        new Color(.23f, .17f, .34f),
    };

    sealed class Resident
    {
        public Vector2 Position,
            Velocity,
            Lane;
        public int Route,
            Next,
            Direction;
        public float Rest,
            Speed,
            Phase,
            Conversation;
        public bool Sheltering;
        public Rig View;
    }

    sealed class Rig : IDisposable
    {
        public Transform Root { get; }
        public int Poses { get; private set; }
        readonly SkinnedMeshRenderer[] skin;
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable idle,
            walk,
            talk;
        readonly float walkLength;
        float poseClock,
            walkWeight,
            talkWeight;
        bool shadowed = true;

        public Rig(
            Transform parent,
            int id,
            Material uniform,
            Material face,
            Material trim,
            Material eyes,
            Material hair
        )
        {
            var library = PerformanceLibrary.Current;
            bool female = id % 2 == 0;
            Root = new GameObject("Dawnport resident / " + id).transform;
            Root.SetParent(parent, false);
            Transform model = UnityEngine
                .Object.Instantiate(female ? library.female : library.male, Root)
                .transform;
            // The authored anatomy faces -Z in its imported bind pose.
            model.localScale = Vector3.one * (.88f + id % 5 * .035f);
            model.localRotation = Quaternion.Euler(0, 180, 0);
            var animator = model.GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            skin = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var renderer in skin)
            {
                if (renderer.name.Contains("Eye") && !renderer.name.Contains("brow"))
                    renderer.sharedMaterial = eyes;
                else if (renderer.name.Contains("brow"))
                    renderer.sharedMaterial = trim;
                else
                {
                    renderer.sharedMesh = SkinnedCharacterArt.Garment(renderer);
                    renderer.sharedMaterials = new[] { uniform, face, trim };
                }
                renderer.quality = SkinQuality.Bone4;
            }
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
            {
                var socket = new GameObject("Resident hair mount").transform;
                socket.SetParent(head, false);
                socket.rotation = model.rotation;
                var cut = UnityEngine.Object.Instantiate(
                    female ? library.hairFemale : library.hairMale,
                    socket
                );
                cut.transform.localPosition = Vector3.down * (female ? 1.55f : 1.60f);
                cut.transform.localRotation = Quaternion.identity;
                cut.transform.localScale = Vector3.one;
                foreach (var renderer in cut.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = hair;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null)
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest != null)
            {
                var harness = new GameObject("Workwear utility harness").transform;
                harness.SetParent(chest, false);
                harness.rotation = model.rotation;
                var panel = new GameObject(id % 3 == 0 ? "Dispatch pad" : "Workwear chest pocket");
                panel.transform.SetParent(harness, false);
                panel.transform.localPosition = new Vector3(-.087f, -.035f, -.127f);
                panel.transform.localScale = new Vector3(.108f, .115f, .043f);
                panel.AddComponent<MeshFilter>().sharedMesh = ProductionGeometry.BeveledBox;
                var renderer = panel.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = id % 3 == 0 ? uniform : trim;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            graph = PlayableGraph.Create("Dawnport resident locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            var walkClip = library.Clip("Walk_Loop");
            walkLength = walkClip.length;
            idle = AnimationClipPlayable.Create(graph, library.Clip("Idle_Loop"));
            walk = AnimationClipPlayable.Create(graph, walkClip);
            talk = AnimationClipPlayable.Create(graph, library.Clip("Idle_Talking_Loop"));
            mixer.ConnectInput(0, idle, 0, 1);
            mixer.ConnectInput(1, walk, 0, 0);
            mixer.ConnectInput(2, talk, 0, 0);
            AnimationPlayableOutput
                .Create(graph, "Resident skin", animator)
                .SetSourcePlayable(mixer);
            graph.Play();
            graph.Evaluate(0);
        }

        public void Render(
            Vector3 p,
            Vector2 heading,
            float speed,
            float phase,
            bool talking,
            float dt,
            float distance
        )
        {
            bool visible = distance < 130;
            if (Root.gameObject.activeSelf != visible)
                Root.gameObject.SetActive(visible);
            if (!visible)
                return;
            Root.localPosition = p;
            if (heading.sqrMagnitude > .0001f)
            {
                Quaternion desired = Quaternion.LookRotation(new Vector3(heading.x, 0, heading.y));
                Root.localRotation = Quaternion.Slerp(
                    Root.localRotation,
                    desired,
                    1 - Mathf.Exp(-9 * dt)
                );
            }
            bool shadows = distance < 36;
            if (shadowed != shadows)
            {
                shadowed = shadows;
                foreach (var renderer in skin)
                    renderer.shadowCastingMode = shadows
                        ? ShadowCastingMode.On
                        : ShadowCastingMode.Off;
            }
            poseClock += dt;
            float interval =
                distance < 30 ? .028f
                : distance < 62 ? .061f
                : .112f;
            if (Poses > 0 && poseClock < interval)
                return;
            float elapsed = poseClock;
            poseClock = 0;
            float blend = 1 - Mathf.Exp(-elapsed * 8);
            walkWeight = Mathf.Lerp(walkWeight, Mathf.Clamp01(speed / 1.18f), blend);
            talkWeight = Mathf.Lerp(talkWeight, talking ? 1 : 0, blend);
            mixer.SetInputWeight(0, (1 - walkWeight) * (1 - talkWeight));
            mixer.SetInputWeight(1, walkWeight * (1 - talkWeight));
            mixer.SetInputWeight(2, talkWeight);
            walk.SetTime(Mathf.Repeat(phase, 1) * walkLength);
            graph.Evaluate(elapsed);
            Poses++;
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (Root != null)
                UnityEngine.Object.Destroy(Root.gameObject);
        }
    }

    public const int MaxResidents = 48;
    readonly DawnportArchitecture city;
    readonly List<Resident> residents = new List<Resident>(MaxResidents);
    readonly Vector2[] previous = new Vector2[MaxResidents];
    readonly Material[] uniforms = new Material[Fabrics.Length];
    readonly Material[] faces = new Material[6];
    readonly Material trim,
        eyes,
        hair;
    int activeCount;
    public int Population => activeCount;
    public int AnimatedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < activeCount; i++)
                if (residents[i].View.Poses > 0 && residents[i].View.Root.gameObject.activeSelf)
                    count++;
            return count;
        }
    }
    public int ShelteringCount { get; private set; }
    public int YieldingCount { get; private set; }
    public float Travel { get; private set; }

    public DawnportCrowd(DawnportArchitecture city)
    {
        this.city = city;
        for (int i = 0; i < uniforms.Length; i++)
            uniforms[i] = ProductionMaterials.Create(Fabrics[i], .05f, .35f, fabric: true);
        trim = ProductionMaterials.Create(new Color(.026f, .036f, .041f), .12f, .36f, fabric: true);
        var library = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        eyes = new Material(lit);
        eyes.SetTexture("_BaseMap", library.eyes);
        eyes.SetFloat("_Smoothness", .6f);
        hair = new Material(lit);
        hair.SetTexture("_BaseMap", library.hairColor);
        hair.SetColor("_BaseColor", new Color(.17f, .15f, .13f));
        hair.SetFloat("_Smoothness", .28f);
        for (int i = 0; i < faces.Length; i++)
        {
            bool female = i % 2 == 0;
            faces[i] = new Material(lit);
            faces[i].SetTexture("_BaseMap", female ? library.skinFemale : library.skinMale);
            faces[i].SetTexture("_BumpMap", female ? library.normalFemale : library.normalMale);
            faces[i].EnableKeyword("_NORMALMAP");
            float t = 1 - (i / 2) * .16f;
            faces[i].SetColor("_BaseColor", new Color(t, t * .97f, t * .91f));
            faces[i].SetFloat("_Smoothness", .37f);
        }
    }

    void Add(int id)
    {
        int route = id % Routes.Length;
        var points = Routes[route];
        int segment = (id / Routes.Length + route * 2) % points.Length;
        float t = .1f + Mathf.Repeat(id * .371f, 1) * .77f;
        int next = (segment + 1) % points.Length;
        var lane = new Vector2(Mathf.Sin(id * 2.8f), Mathf.Cos(id * 3.7f)) * .52f;
        var resident = new Resident
        {
            Position = Vector2.Lerp(points[segment], points[next], t) + lane,
            Lane = lane,
            Route = route,
            Next = next,
            Direction = 1,
            Rest = id % 5 == 0 ? 2 + id % 4 : 0,
            Speed = 1.12f + id % 7 * .102f,
            Phase = Mathf.Repeat(id * .47f, 1),
            View = new Rig(
                city.Root,
                id,
                uniforms[(route + id / 6) % uniforms.Length],
                faces[id % faces.Length],
                trim,
                eyes,
                hair
            ),
        };
        residents.Add(resident);
    }

    public void Tick(
        float dt,
        Vector2 focus,
        Vector2 travel,
        bool rover,
        int quality,
        float weather = 0
    )
    {
        int target =
            quality == 0 ? 24
            : quality == 1 ? 36
            : MaxResidents;
        // Spread skin creation over several frames on approach.
        for (int i = 0; i < 4 && residents.Count < target; i++)
            Add(residents.Count);
        activeCount = Mathf.Min(target, residents.Count);
        for (int i = activeCount; i < residents.Count; i++)
            if (residents[i].View.Root.gameObject.activeSelf)
                residents[i].View.Root.gameObject.SetActive(false);
        for (int i = 0; i < activeCount; i++)
            previous[i] = residents[i].Position;
        ShelteringCount = 0;
        YieldingCount = 0;
        Vector2 predicted = focus + Vector2.ClampMagnitude(travel * .62f, 5);
        for (int i = 0; i < activeCount; i++)
        {
            var resident = residents[i];
            var route = Routes[resident.Route];
            Vector2 targetPoint = route[resident.Next] + resident.Lane;
            Vector2 difference = targetPoint - resident.Position;
            // Market and garage walkers stop under the actual canopies on their usual routes.
            // Hysteresis keeps them under cover until the front passes.
            Vector2 p = resident.Position;
            bool underAwning =
                p.x > -28.6f && p.x < -15.4f && p.y > 52.5f && p.y < 65.5f
                || p.x > -27.5f && p.x < -16.5f && p.y > 76 && p.y < 84
                || p.x > 17.5f && p.x < 30.5f && p.y > 63.5f && p.y < 78.5f;
            resident.Sheltering =
                i % 4 != 0 && underAwning && weather > (resident.Sheltering ? 0.42f : 0.67f);
            if (resident.Sheltering)
                ShelteringCount++;
            resident.Conversation = Mathf.Max(0, resident.Conversation - dt);
            resident.Rest = Mathf.Max(0, resident.Rest - dt);
            if (resident.Rest == 0 && difference.sqrMagnitude < .5f)
            {
                resident.Next = (resident.Next + resident.Direction + route.Length) % route.Length;
                if ((resident.Next + i) % 3 == 0)
                    resident.Rest = 1.15f + i % 5 * .62f;
                difference = route[resident.Next] + resident.Lane - resident.Position;
            }
            bool talking = resident.Conversation > 0 || resident.Rest > .45f && i % 3 == 0;
            Vector2 desired =
                resident.Sheltering || resident.Rest > 0 || resident.Conversation > 0
                    ? Vector2.zero
                    : difference.normalized
                        * resident.Speed
                        * (1 + 0.34f * Mathf.InverseLerp(0.48f, 1, weather));

            for (int j = 0; j < activeCount; j++)
            {
                if (j == i)
                    continue;
                Vector2 separation = resident.Position - previous[j];
                float d2 = separation.sqrMagnitude;
                if (d2 > .00001f && d2 < 1.15f * 1.15f)
                    desired += separation.normalized * (1.15f - Mathf.Sqrt(d2)) * 1.25f;
            }
            Vector2 yield = resident.Position - predicted;
            float range = rover ? 4.2f : 1.3f;
            if (yield.sqrMagnitude > .00001f && yield.sqrMagnitude < range * range)
            {
                desired += yield.normalized * (range - yield.magnitude) * (rover ? 1.25f : 1.1f);
                YieldingCount++;
                talking = false;
            }
            resident.Velocity = Vector2.Lerp(
                resident.Velocity,
                Vector2.ClampMagnitude(desired, 2.7f),
                1 - Mathf.Exp(-dt * 7)
            );
            Vector2 next = resident.Position + resident.Velocity * dt;
            Vector3 local = city.Local(next, .055f);
            Vector3 world = city.Root.TransformPoint(local);
            Vector3 clear = city.Resolve(world + city.Root.up * .92f, .27f) - city.Root.up * .92f;
            if ((clear - world).sqrMagnitude > .00001f)
            {
                Vector3 offset = city.Root.InverseTransformVector(clear - world);
                next += new Vector2(offset.x, offset.z);
                local = city.Local(next, .055f);
                // If an actor was steered into a solid corner, head back to the preceding node.
                if (Vector2.Distance(next, resident.Position) < .08f && desired.sqrMagnitude > .5f)
                {
                    resident.Direction = -resident.Direction;
                    resident.Next =
                        (resident.Next + resident.Direction + route.Length) % route.Length;
                }
            }
            float step = Vector2.Distance(next, resident.Position);
            Travel += step;
            resident.Phase += step / 1.55f;
            resident.Position = next;
            Vector2 heading = resident.Conversation > 0 ? focus - next : resident.Velocity;
            if (resident.Rest > 0 && heading.sqrMagnitude < .03f)
                heading = new Vector2(Mathf.Sin(i * 2.4f), Mathf.Cos(i * 2.4f));
            resident.View.Render(
                local,
                heading,
                dt > 0 ? step / dt : 0,
                resident.Phase,
                talking,
                dt,
                Vector2.Distance(focus, next)
            );
        }
    }

    public int Nearest(Vector2 focus, float range)
    {
        int nearest = -1;
        float best = range * range;
        for (int i = 0; i < activeCount; i++)
        {
            float distance = (focus - residents[i].Position).sqrMagnitude;
            if (distance < best)
            {
                best = distance;
                nearest = i;
            }
        }
        return nearest;
    }

    public string Name(int id) =>
        Names[(id + id / Roles.Length) % Names.Length] + " · " + Roles[residents[id].Route];

    public string Talk(int id, bool reliefCrewHome = false)
    {
        residents[id].Conversation = 5;
        var lines = reliefCrewHome && id % 3 != 1 ? ReliefLines : Lines;
        return Name(id) + "  /  " + lines[residents[id].Route];
    }

    public void Acknowledge(int id)
    {
        residents[id].Conversation = Mathf.Max(.78f, residents[id].Conversation);
    }

    public void Dispose()
    {
        foreach (var resident in residents)
            resident.View.Dispose();
        foreach (var material in uniforms)
            UnityEngine.Object.Destroy(material);
        foreach (var material in faces)
            UnityEngine.Object.Destroy(material);
        UnityEngine.Object.Destroy(trim);
        UnityEngine.Object.Destroy(eyes);
        UnityEngine.Object.Destroy(hair);
        residents.Clear();
    }
}
