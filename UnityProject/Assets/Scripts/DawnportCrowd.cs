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
        new Color(.33f, .47f, .55f),
        new Color(.72f, .38f, .18f),
        new Color(.56f, .40f, .24f),
        new Color(.26f, .43f, .35f),
        new Color(.53f, .51f, .38f),
        new Color(.42f, .33f, .49f),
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

    internal sealed class Rig : IDisposable
    {
        public Transform Root { get; }
        public int Poses { get; private set; }
        readonly SkinnedMeshRenderer[] skin;
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable idle,
            walk,
            talk,
            otherWalk;
        readonly float walkLength,
            otherWalkLength;
        readonly bool defaultCarriesLoad;
        float otherWalkWeight;
        readonly DawnportWorkwear workwear;
        readonly DawnportExpression expression;
        readonly bool steward,
            dispatcher;
        readonly DawnportFooting footing;
        readonly Transform balance,
            neck;
        float gestureTime = -1;
        public Vector3 Eyes => steward || dispatcher ? expression.Eyes : workwear.Eyes;
        public bool Working => workwear.Working;
        public bool HasHandContact => workwear.HasHandContact;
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
            Material hair,
            bool seated = false,
            Material trousers = null,
            bool steward = false,
            LanternDuty duty = LanternDuty.None
        )
        {
            this.steward = steward;
            dispatcher = duty == LanternDuty.Dispatcher;
            var library = PerformanceLibrary.Current;
            bool female = DawnportWorkwear.Female(id);
            int role = id % 6,
                variant = (id / 6) % 3;
            Root = new GameObject("Dawnport resident / " + id).transform;
            Root.SetParent(parent, false);
            Transform model = UnityEngine
                .Object.Instantiate(female ? library.female : library.male, Root)
                .transform;
            // The authored anatomy faces -Z in its imported bind pose.
            float height = .91f + id % 5 * .035f;
            model.localScale = new Vector3(
                height * (.91f + variant * .085f),
                height,
                height * (.93f + id % 3 * .07f)
            );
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
                    renderer.sharedMaterial = steward || dispatcher ? hair : trim;
                else
                {
                    renderer.sharedMesh = DawnportWorkwear.Tailor(
                        renderer,
                        model,
                        role,
                        variant,
                        steward,
                        duty != LanternDuty.None
                    );
                    renderer.sharedMaterials = new[]
                    {
                        uniform,
                        face,
                        trim,
                        duty != LanternDuty.None ? uniform
                        : trousers == null ? trim
                        : trousers,
                    };
                }
                renderer.quality = SkinQuality.Bone4;
            }
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            expression = new DawnportExpression(
                Root,
                model,
                animator,
                skin,
                id,
                steward,
                dispatcher,
                duty != LanternDuty.None
            );
            if (head && duty != LanternDuty.None)
                LanternCrop.Fit(model, head, skin, expression.Eyes, hair, female, dispatcher);
            else if (head != null && !steward)
            {
                var socket = new GameObject("Resident hair mount").transform;
                socket.SetParent(head, false);
                socket.rotation = model.rotation;
                var cut = UnityEngine.Object.Instantiate(
                    female
                        ? (
                            role == 0 || role == 2 || library.hairCropped == null
                                ? library.hairFemale
                                : library.hairCropped
                        )
                        : library.hairMale,
                    socket
                );
                // Keep the FBX rotation and scale. The cropped cut uses a 90° axis
                // correction and 0.01 scale to fit its vertices to the head socket.
                cut.transform.localPosition = Vector3.down * (female ? 1.55f : 1.60f);
                foreach (var renderer in cut.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = hair;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            workwear = new DawnportWorkwear(
                Root,
                animator,
                id,
                seated,
                steward,
                duty,
                expression.Eyes
            );
            if (!seated && !steward && !dispatcher && duty != LanternDuty.Performer)
                footing = new DawnportFooting(Root, animator, height);

            if (!steward && !dispatcher && !seated && duty != LanternDuty.Performer)
            {
                balance = animator.GetBoneTransform(HumanBodyBones.Spine);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            }
            graph = PlayableGraph.Create("Dawnport resident locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            defaultCarriesLoad =
                duty == LanternDuty.None ? role == 2 || role == 4 : duty == LanternDuty.Porter;
            int quaySlot = id - FirstLightCivic.FirstId;
            bool carriesAtWork = quaySlot == 3 || quaySlot == 4;
            bool changesLoad =
                FirstLightCivic.InRoster(id) && (defaultCarriesLoad || carriesAtWork);
            mixer = AnimationMixerPlayable.Create(graph, changesLoad ? 4 : 3);
            var walkClip = library.Clip(
                defaultCarriesLoad ? "Walk_Carry_Loop"
                : role == 0 || role == 5 ? "Walk_Formal_Loop"
                : "Walk_Loop"
            );
            walkLength = walkClip.length;
            idle = AnimationClipPlayable.Create(
                graph,
                library.Clip(
                    seated ? "Sitting_Idle_Loop"
                    : duty == LanternDuty.Performer ? "Dance_Loop"
                    : duty == LanternDuty.Caller ? "Idle_TalkingPhone_Loop"
                    : role == 3 && !dispatcher ? "Idle_FoldArms_Loop"
                    : "Idle_Loop"
                )
            );
            walk = AnimationClipPlayable.Create(graph, walkClip);
            // Distance travelled already supplies the walk clock in Render. A manual graph
            // evaluation must not add another frame of time when the frame duration varies.
            walk.SetSpeed(0);
            talk = AnimationClipPlayable.Create(
                graph,
                library.Clip(seated ? "Sitting_Talking_Loop" : "Idle_Talking_Loop")
            );
            // Different starting poses and breathing tempos prevent neighbouring people
            // from nodding, gesturing and shifting weight on the same frame.
            idle.SetTime(Mathf.Repeat(id * .517f, 2.36f));
            idle.SetSpeed(.92f + Mathf.Repeat(id * .613f, .145f));
            talk.SetTime(Mathf.Repeat(id * .813f, 1.81f));
            talk.SetSpeed(.89f + Mathf.Repeat(id * .371f, .205f));
            mixer.ConnectInput(0, idle, 0, 1);
            mixer.ConnectInput(1, walk, 0, 0);
            mixer.ConnectInput(2, talk, 0, 0);
            if (changesLoad)
            {
                var alternative = library.Clip(
                    defaultCarriesLoad ? "Walk_Loop" : "Walk_Carry_Loop"
                );
                otherWalkLength = alternative.length;
                otherWalk = AnimationClipPlayable.Create(graph, alternative);
                otherWalk.SetSpeed(0);
                mixer.ConnectInput(3, otherWalk, 0, 0);
            }
            AnimationPlayableOutput
                .Create(graph, "Resident skin", animator)
                .SetSourcePlayable(mixer);
            graph.Play();
            graph.Evaluate(0);
        }

        public float ClerkGap => workwear.ClerkGap;

        public Vector3 OfferCentre(float time) => workwear.OfferCentre(time);

        public void Attend(Vector3 listener, float voice, float time)
        {
            gestureTime = time;
            expression.Attend(listener, voice, time);
        }

        public void Render(
            Vector3 p,
            Vector2 heading,
            float speed,
            float phase,
            bool talking,
            float dt,
            float distance,
            FirstLightCivic civic = null,
            int slot = -1,
            Vector3 surfaceNormal = default,
            Vector3? attention = null
        )
        {
            bool visible = distance < 130;
            if (Root.gameObject.activeSelf != visible)
                Root.gameObject.SetActive(visible);
            if (!visible)
            {
                footing?.Release();
                return;
            }
            Root.localPosition = p;
            if (heading.sqrMagnitude > .0001f)
            {
                Quaternion desired = Quaternion.LookRotation(new Vector3(heading.x, 0, heading.y));
                Root.localRotation =
                    Poses == 0
                        ? desired
                        : Quaternion.Slerp(Root.localRotation, desired, 1 - Mathf.Exp(-9 * dt));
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
            // Schedules, avoidance and root motion keep running outside the view.
            // Evaluate a hidden skeleton less often and catch up its clip phase on re-entry.
            if (distance > 7 && Poses > 0 && !InCameraRange(Root.position))
                interval = .38f;
            if (Poses > 0 && poseClock < interval)
                return;
            float elapsed = poseClock;
            poseClock = 0;
            float blend = 1 - Mathf.Exp(-elapsed * 8);
            walkWeight = Mathf.Lerp(walkWeight, Mathf.Clamp01(speed / 1.18f), blend);
            talkWeight = Mathf.Lerp(talkWeight, talking ? 1 : 0, blend);
            mixer.SetInputWeight(0, (1 - walkWeight) * (1 - talkWeight));
            float moving = walkWeight * (1 - talkWeight);
            if (otherWalkLength > 0)
            {
                bool differentLoad = false;
                if (civic != null && slot >= 0)
                {
                    var job = civic.Action(slot);
                    bool carrying = job == QuayAct.Carry || job == QuayAct.Load;
                    differentLoad = carrying != defaultCarriesLoad;
                }
                otherWalkWeight = Mathf.Lerp(otherWalkWeight, differentLoad ? 1 : 0, blend);
                mixer.SetInputWeight(3, moving * otherWalkWeight);
                otherWalk.SetTime(Mathf.Repeat(phase, 1) * otherWalkLength);
            }
            mixer.SetInputWeight(1, moving * (1 - otherWalkWeight));
            mixer.SetInputWeight(2, talkWeight);
            walk.SetTime(Mathf.Repeat(phase, 1) * walkLength);
            graph.Evaluate(elapsed);
            if (distance < 24 && balance && neck)
            {
                // A retargeted stride can throw the upper body back when a commuter
                // slows on the landing. Limit excessive rear lean without flattening
                // the weight transfer in the lower body or the head-turn gesture.
                Vector3 axis = neck.position - balance.position;
                float angle =
                    Mathf.Atan2(Vector3.Dot(axis, Root.forward), Vector3.Dot(axis, Root.up))
                    * Mathf.Rad2Deg;
                float correction = Mathf.Clamp(-angle - 5.5f, 0, 23);
                balance.rotation = Quaternion.AngleAxis(correction, Root.right) * balance.rotation;
            }
            if (distance < 18)
                footing?.Pose(elapsed, speed, surfaceNormal);
            else
                footing?.Release();
            expression.Pose(
                elapsed,
                distance,
                speed,
                talking,
                steward && slot == 0 ? civic : null,
                attention
            );
            workwear.Pose(elapsed, speed, talking, distance, civic, slot, gestureTime);
            Poses++;
        }

        static readonly Plane[] viewPlanes = new Plane[6];
        static int planesFrame = -1;
        static Camera crowdCamera;

        static bool InCameraRange(Vector3 world)
        {
            if (planesFrame != Time.frameCount)
            {
                planesFrame = Time.frameCount;
                if (!crowdCamera || !crowdCamera.isActiveAndEnabled)
                    crowdCamera = Camera.main;
                if (crowdCamera)
                    GeometryUtility.CalculateFrustumPlanes(crowdCamera, viewPlanes);
            }
            return !crowdCamera
                || GeometryUtility.TestPlanesAABB(viewPlanes, new Bounds(world, Vector3.one * 4));
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
            expression.Dispose();
            workwear.Dispose();
            if (Root != null)
                UnityEngine.Object.Destroy(Root.gameObject);
        }
    }

    public const int MaxResidents = 48;
    readonly DawnportArchitecture city;
    readonly FirstLightCivic civic;
    readonly List<Resident> residents = new List<Resident>(MaxResidents);
    readonly Vector2[] previous = new Vector2[MaxResidents];
    readonly Material[] uniforms = new Material[Fabrics.Length];
    readonly Material[] faces = new Material[6],
        trousers = new Material[3],
        hairColors = new Material[4];
    readonly Material trim,
        eyes,
        stewardLinen;
    int activeCount;
    Vector2 lastFocus;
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
    public int VisibleOccupations { get; private set; }
    public int WorkingCount { get; private set; }
    public int EquipmentInHandCount { get; private set; }
    public int SocialCount { get; private set; }
    public float Travel { get; private set; }

    static Material Textile(Color dye, Color panels, int layer)
    {
        var material = new Material(Resources.Load<Shader>("DawnportPeople"));
        material.SetColor("_BaseColor", dye);
        material.SetColor("_Accent", panels);
        material.SetFloat("_Mode", layer);
        return material;
    }

    public DawnportCrowd(DawnportArchitecture city, FirstLightCivic civic = null)
    {
        this.city = city;
        this.civic = civic;
        for (int i = 0; i < uniforms.Length; i++)
            uniforms[i] = Textile(
                Fabrics[i],
                Color.Lerp(Fabrics[i], new Color(.81f, .75f, .59f), i % 2 == 0 ? .48f : .37f),
                1
            );
        stewardLinen = Textile(new Color(.80f, .70f, .52f), new Color(.93f, .83f, .66f), 1);
        trim = Textile(new Color(.145f, .16f, .165f), new Color(.28f, .27f, .23f), 3);
        var library = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        eyes = new Material(Resources.Load<Shader>("DawnportPeople"));
        eyes.SetFloat("_Mode", -5);
        eyes.SetColor("_BaseColor", new Color(.356f, .231f, .125f));
        var colors = new[]
        {
            new Color(.19f, .14f, .09f),
            new Color(.076f, .066f, .061f),
            new Color(.56f, .43f, .32f),
            new Color(.61f, .57f, .50f),
        };
        for (int i = 0; i < hairColors.Length; i++)
        {
            var hair = hairColors[i] = new Material(lit);
            hair.SetTexture("_BaseMap", library.hairColor);
            hair.SetColor("_BaseColor", colors[i]);
            hair.SetTexture("_BumpMap", library.hairNormal);
            hair.EnableKeyword("_NORMALMAP");
            hair.SetFloat("_Smoothness", .32f);
        }
        trousers[0] = Textile(new Color(.24f, .29f, .33f), new Color(.42f, .45f, .44f), 2);
        trousers[1] = Textile(new Color(.43f, .365f, .28f), new Color(.60f, .54f, .41f), 2);
        trousers[2] = Textile(new Color(.29f, .335f, .29f), new Color(.46f, .49f, .42f), 2);
        for (int i = 0; i < faces.Length; i++)
        {
            bool female = i % 2 == 0;
            faces[i] = new Material(Resources.Load<Shader>("DawnportPeople"));
            faces[i]
                .SetTexture(
                    "_BaseMap",
                    i >= 4 && library.skinMaleDeep != null
                        ? (female ? library.skinFemaleDeep : library.skinMaleDeep)
                        : (female ? library.skinFemale : library.skinMale)
                );
            faces[i].SetTexture("_BumpMap", female ? library.normalFemale : library.normalMale);
            float t = i / 2 == 1 ? .945f : 1;
            faces[i].SetColor("_BaseColor", new Color(t, t * .985f, t * .965f));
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
                id == FirstLightCivic.FirstId
                    ? stewardLinen
                    : uniforms[(route + id / 6) % uniforms.Length],
                faces[((id / 2 + id / 6) % 3) * 2 + (DawnportWorkwear.Female(id) ? 0 : 1)],
                trim,
                eyes,
                hairColors[id == FirstLightCivic.FirstId ? 2 : (id + id / 6) % hairColors.Length],
                trousers: trousers[(route + id / 6) % trousers.Length],
                steward: id == FirstLightCivic.FirstId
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
        lastFocus = focus;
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
        int occupationMask = 0;
        WorkingCount = EquipmentInHandCount = SocialCount = 0;
        Vector2 predicted = focus + Vector2.ClampMagnitude(travel * .62f, 5);
        for (int i = 0; i < activeCount; i++)
        {
            var resident = residents[i];
            if (civic != null && civic.Active && FirstLightCivic.InRoster(i))
            {
                int slot = i - FirstLightCivic.FirstId;
                var worker = civic.Person(slot);
                Travel += worker.velocity.magnitude * dt;
                resident.Position = worker.position;
                resident.Velocity = worker.velocity;
                resident.Phase = worker.gait;
                resident.Sheltering = worker.shelter;
                resident.Conversation = Mathf.Max(0, resident.Conversation - dt);
                if (worker.shelter)
                    ShelteringCount++;
                var quayHeading =
                    resident.Conversation > 0 ? focus - worker.position : worker.heading;
                resident.View.Render(
                    city.Root.InverseTransformPoint(civic.CitizenWorld(slot)),
                    quayHeading,
                    worker.velocity.magnitude,
                    worker.gait,
                    resident.Conversation > 0,
                    dt,
                    Vector2.Distance(focus, worker.position),
                    civic,
                    slot
                );
                if (resident.View.Root.gameObject.activeSelf)
                {
                    occupationMask |= 1 << resident.Route;
                    if (resident.View.HasHandContact)
                        EquipmentInHandCount++;
                    if (resident.View.Working)
                        WorkingCount++;
                }
                continue;
            }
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
            bool talking = resident.Conversation > 0;
            Vector2 desired =
                resident.Sheltering || resident.Rest > 0 || resident.Conversation > 0
                    ? Vector2.zero
                    : difference.normalized
                        * resident.Speed
                        * (1 + 0.34f * Mathf.InverseLerp(0.48f, 1, weather));

            int listener = -1;
            Vector2 bodyCorrection = Vector2.zero;
            float nearestListener = 2.7f * 2.7f;
            bool available = !talking && (resident.Sheltering || resident.Rest > .35f);
            for (int j = 0; j < activeCount; j++)
            {
                if (j == i)
                    continue;
                Vector2 separation = resident.Position - previous[j];
                float d2 = separation.sqrMagnitude;
                if (d2 < .71f * .71f)
                {
                    float d = Mathf.Sqrt(d2);
                    Vector2 away =
                        d > .0001f
                            ? separation / d
                            : new Vector2(Mathf.Cos((i + j) * 2.17f), Mathf.Sin((i + j) * 2.17f))
                                * (i < j ? 1 : -1);
                    bodyCorrection += away * ((.71f - d) * .5f);
                }
                if (d2 > .00001f && d2 < 1.15f * 1.15f)
                    desired += separation.normalized * (1.15f - Mathf.Sqrt(d2)) * 1.25f;
                if (
                    available
                    && d2 > .55f
                    && d2 < nearestListener
                    && residents[j].Conversation <= 0
                    && (residents[j].Sheltering || residents[j].Rest > .35f)
                )
                {
                    nearestListener = d2;
                    listener = j;
                }
            }
            // Neighbors already waiting under an awning or at a scheduled stop turn to one
            // another. Alternate the speaker while the listener keeps hold of their work.
            if (listener >= 0)
                talking = (i < listener) == (Mathf.FloorToInt(Time.time * .55f) % 2 == 0);
            Vector2 yield = resident.Position - predicted;
            float range = rover ? 4.2f : 1.3f;
            if (yield.sqrMagnitude > .00001f && yield.sqrMagnitude < range * range)
            {
                desired += yield.normalized * (range - yield.magnitude) * (rover ? 1.25f : 1.1f);
                YieldingCount++;
                talking = false;
                listener = -1;
            }
            resident.Velocity = Vector2.Lerp(
                resident.Velocity,
                Vector2.ClampMagnitude(desired, 2.7f),
                1 - Mathf.Exp(-dt * 7)
            );
            // Correct half the shoulder overlap per actor, from the same start-of-step
            // snapshots. The cap keeps pedestrians steady and the obstacle pass handles walls.
            Vector2 next =
                resident.Position
                + resident.Velocity * dt
                + Vector2.ClampMagnitude(bodyCorrection, dt * 1.55f);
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
            Vector2 heading =
                resident.Conversation > 0 ? focus - next
                : listener >= 0 ? previous[listener] - next
                : resident.Velocity;
            if (resident.Rest > 0 && listener < 0 && heading.sqrMagnitude < .03f)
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
            if (resident.View.Root.gameObject.activeSelf)
            {
                occupationMask |= 1 << resident.Route;
                if (resident.View.HasHandContact)
                    EquipmentInHandCount++;
                if (resident.View.Working && resident.View.HasHandContact)
                    WorkingCount++;
                if (listener >= 0)
                    SocialCount++;
            }
        }
        VisibleOccupations = 0;
        for (int i = 0; i < Roles.Length; i++)
            if ((occupationMask & (1 << i)) != 0)
                VisibleOccupations++;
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

    public bool TryPortrait(int role, out Vector3 feet, out Vector3 eyes, out Vector3 forward)
    {
        for (int i = 0; i < activeCount; i++)
        {
            var citizen = residents[i];
            if (
                citizen.Route != role
                || citizen.View.Poses == 0
                || !citizen.View.Root.gameObject.activeInHierarchy
            )
                continue;
            feet = citizen.View.Root.position;
            eyes = citizen.View.Eyes;
            forward = citizen.View.Root.forward;
            return true;
        }
        feet = eyes = Vector3.zero;
        forward = Vector3.forward;
        return false;
    }

    public bool TryPortraitShot(
        int preferredRole,
        ref int residentId,
        ref int cameraSide,
        float progress,
        out Vector3 camera,
        out Vector3 look,
        out Vector3 up
    )
    {
        up = city.Root.up;
        camera = look = Vector3.zero;
        // Keep the same moving person and shoulder until something actually crosses the shot.
        if (PortraitView(residentId, cameraSide, progress, out camera, out look) > -5)
            return true;
        float best = -5;
        int selected = -1,
            side = 1;
        for (int i = 0; i < activeCount; i++)
        for (int s = -1; s <= 1; s += 2)
        {
            float score = PortraitView(i, s, progress, out var eye, out var target);
            if (score <= -5)
                continue;
            if (residents[i].Route == preferredRole)
                score += 4.2f;
            if (score <= best)
                continue;
            best = score;
            selected = i;
            side = s;
            camera = eye;
            look = target;
        }
        residentId = selected;
        cameraSide = side;
        return selected >= 0;
    }

    float PortraitView(int id, int side, float progress, out Vector3 camera, out Vector3 look)
    {
        camera = look = Vector3.zero;
        if (id < 0 || id >= activeCount)
            return -100;
        var person = residents[id];
        if (
            person.View.Poses == 0
            || !person.View.Root.gameObject.activeInHierarchy
            || (person.Position - lastFocus).sqrMagnitude > 32 * 32
        )
            return -100;
        var root = person.View.Root;
        Vector3 up = city.Root.up,
            eye = person.View.Eyes;
        camera =
            eye
            + root.forward * 1.60f
            + root.right * side * Mathf.Lerp(.38f, .49f, Mathf.Clamp01(progress))
            + up * .035f;
        look = eye - up * .235f;
        if (
            (city.ClearCamera(look, camera) - camera).sqrMagnitude > .035f
            || (city.Resolve(camera, .24f) - camera).sqrMagnitude > .022f
        )
            return -100;
        Vector3 lens = city.Root.InverseTransformPoint(camera);
        Vector2 at = new Vector2(lens.x, lens.z);
        Vector2 sight = person.Position - at;
        float length = sight.magnitude;
        if (length < .4f)
            return -100;
        Vector2 ray = sight / length;
        float room = 3.2f,
            future = 3.0f;
        for (int j = 0; j < activeCount; j++)
        {
            if (j == id)
                continue;
            Vector2 fromLens = residents[j].Position - at;
            float along = Vector2.Dot(fromLens, ray);
            float clearance = Mathf.Abs(fromLens.x * ray.y - fromLens.y * ray.x);
            if (along > -.42f && along < length + .18f && clearance < .58f)
                return -100;
            if (along > -.5f && along < length + 1.6f)
                room = Mathf.Min(room, clearance);
            Vector2 predicted = fromLens + (residents[j].Velocity - person.Velocity) * 1.5f;
            along = Vector2.Dot(predicted, ray);
            if (along > -.25f && along < length + .85f)
                future = Mathf.Min(future, Mathf.Abs(predicted.x * ray.y - predicted.y * ray.x));
        }
        float light = Vector3.Dot((camera - eye).normalized, CinematicPresentation.DirectionToSun);
        return room * .85f + future * .52f + light * 1.5f + (person.View.HasHandContact ? .35f : 0);
    }

    public string Name(int id) =>
        civic != null && civic.Active && FirstLightCivic.InRoster(id)
            ? civic.CitizenName(id - FirstLightCivic.FirstId)
            : Names[(id + id / Roles.Length) % Names.Length] + " · " + Roles[residents[id].Route];

    public string Talk(int id, bool reliefCrewHome = false)
    {
        residents[id].Conversation = 5;
        if (civic != null && civic.Active && FirstLightCivic.InRoster(id))
            return civic.Talk(id - FirstLightCivic.FirstId);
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
        UnityEngine.Object.Destroy(stewardLinen);
        foreach (var dye in hairColors)
            UnityEngine.Object.Destroy(dye);
        foreach (var cloth in trousers)
            UnityEngine.Object.Destroy(cloth);
        residents.Clear();
    }
}
