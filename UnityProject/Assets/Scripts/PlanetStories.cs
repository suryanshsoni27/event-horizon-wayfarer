using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Content belongs to the location in the galaxy. A frontier atlas slot can be reused.
public sealed class PlanetStory
{
    [Serializable]
    public sealed class Tale
    {
        public int id;
        public string name,
            title,
            place,
            brief,
            evidence,
            relic,
            exhibit,
            actA,
            endA,
            actB,
            endB;
    }

    [Serializable]
    sealed class Library
    {
        public Tale[] worlds;
    }

    [Serializable]
    public sealed class Visit
    {
        public string key;

        // 1 = testimony collected, 2 = sample recovered, 3/4 = signed decision.
        public int stage;
    }

    static Tale[] charted;
    static readonly string[] Syllables =
    {
        "va",
        "lo",
        "ma",
        "se",
        "ri",
        "ta",
        "li",
        "ke",
        "na",
        "fi",
        "do",
        "sa",
        "ru",
        "be",
        "mo",
        "ze",
    };
    static readonly string[] Regions =
    {
        "copperleaf terraces",
        "tidal moss banks",
        "amber reed beds",
        "lichen highlands",
        "red sandstone folds",
        "gypsum fans",
        "basalt benches",
        "ochre salt flats",
        "blue pressure ice",
        "silver moraine",
        "glacial blueways",
        "rime terraces",
    };
    static readonly Color[] Pigments =
    {
        new Color(0.40f, 0.52f, 0.23f),
        new Color(0.24f, 0.46f, 0.36f),
        new Color(0.58f, 0.46f, 0.20f),
        new Color(0.43f, 0.52f, 0.39f),
        new Color(0.72f, 0.34f, 0.21f),
        new Color(0.80f, 0.65f, 0.46f),
        new Color(0.40f, 0.37f, 0.42f),
        new Color(0.74f, 0.51f, 0.25f),
        new Color(0.30f, 0.61f, 0.69f),
        new Color(0.63f, 0.66f, 0.73f),
        new Color(0.29f, 0.47f, 0.67f),
        new Color(0.64f, 0.68f, 0.78f),
    };

    public readonly Tale Text;
    public readonly string Key;
    public readonly int Form,
        Geology,
        Seed;
    public readonly float Gravity;
    public string Region => Regions[Geology];
    public Color Pigment => Pigments[Geology];
    StoryLanding site;

    PlanetStory(Tale text, string key, int orbit, int variant, int seed, bool home)
    {
        Text = text;
        Key = key;
        Seed = seed & int.MaxValue;
        Form = orbit * 2 + (variant & 1);
        Geology = orbit * 4 + ((Seed >> 5) % 4);
        Gravity = home ? 2.4f : 1.62f + (Seed % 153) * 0.01f;
    }

    public static PlanetStory For(string systemKey, int orbit)
    {
        if (orbit < 0 || orbit > 2)
            return null;
        string key = systemKey + ":" + orbit.ToString(CultureInfo.InvariantCulture);
        int seed = Hash(key);
        if (systemKey.StartsWith("CORE", StringComparison.Ordinal))
        {
            int system = int.Parse(systemKey.Substring(4), CultureInfo.InvariantCulture);
            if (charted == null)
            {
                var source = Resources.Load<TextAsset>("PlanetChronicles");
                charted = JsonUtility.FromJson<Library>(source.text).worlds;
                if (charted == null || charted.Length != 96)
                    throw new InvalidOperationException(
                        "PlanetChronicles must contain all 96 charted worlds."
                    );
                for (int i = 0; i < charted.Length; i++)
                    if (charted[i] == null || charted[i].id != i)
                        throw new InvalidOperationException(
                            "PlanetChronicles has an out-of-order world ID."
                        );
            }
            return new PlanetStory(
                charted[system * 3 + orbit],
                key,
                orbit,
                system,
                seed,
                system == 0 && orbit == 0
            );
        }
        return new PlanetStory(Frontier(systemKey, orbit, seed), key, orbit, seed, seed, false);
    }

    static int Hash(string key)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (char c in key)
                h = (h ^ c) * 16777619;
            h ^= h >> 16;
            return (int)(h & 0x7fffffff);
        }
    }

    // Fixed-length syllables encode the signed sector coordinates without a slot number.
    static string Word(long value)
    {
        ulong code = unchecked((ulong)((value << 1) ^ (value >> 63)));
        var word = new System.Text.StringBuilder();
        do
        {
            word.Append(Syllables[(int)(code & 15)]);
            code >>= 4;
        } while (code != 0);
        return word.ToString();
    }

    static Tale Frontier(string address, int orbit, int seed)
    {
        var xy = address.Split('/');
        long x = long.Parse(xy[0], CultureInfo.InvariantCulture);
        long z = long.Parse(xy[1], CultureInfo.InvariantCulture);
        string first = new[] { "Ae", "Ko", "Ys" }[orbit] + Word(x);
        string second = Word(z);
        string name = first + " " + char.ToUpperInvariant(second[0]) + second.Substring(1);
        string keeper = new[] { "Ari", "Sela", "Tern", "Lio", "Mina", "Oro", "Neris", "Kavi" }[
            (seed >> 4) % 8
        ];
        var tale = new Tale { name = name, id = -1 };
        int family = orbit * 2 + (seed & 1);
        string[] places =
        {
            "Rill Spindle",
            "Seed Court",
            "Silt Clock",
            "Prism Kiln",
            "Winter Drum",
            "Drift Mirror",
        };
        tale.place = places[family] + " of " + first;
        string[] exhibits = { "bell", "seed", "gauge", "lens", "spool", "lamp" };
        string[] relics =
        {
            "Reed ferry bell",
            "Winter root cuttings",
            "Well keepers' pressure dial",
            "Worker's handstamp pane",
            "Cable-watch drum",
            "Lost rescue lantern",
        };
        tale.exhibit = exhibits[family];
        tale.relic = relics[family];
        switch (family)
        {
            case 0:
                tale.title = "The debt of " + first;
                tale.brief =
                    keeper
                    + " keeps a ferry fare for a village inland. Every flood a paid ticket arrives, folded around a reed seed.";
                tale.evidence =
                    "A buried return channel still joins the two shores. Its keeper plants reeds where families once tied their boats.";
                tale.actA = "Reopen the crossing";
                tale.endA =
                    "The old fares pay for a first boat. Two villages share a landing again.";
                tale.actB = "Plant the missing bank";
                tale.endB =
                    "The channel becomes a nursery. A reed ticket marks each family's plot.";
                break;
            case 1:
                tale.title = first + "'s stolen season";
                tale.brief =
                    keeper
                    + " finds a leaf outside the seed court every cold morning. Its veins carry a summer date.";
                tale.evidence =
                    "Beneath the court a gardener kept a warm root chamber alive for the families who left with the first survey.";
                tale.actA = "Return the cuttings";
                tale.endA = "The families receive living branches and send soil home.";
                tale.actB = "Open the root court";
                tale.endB =
                    "Winter planting days bring children into the court for the first time.";
                break;
            case 2:
                tale.title = "An hour at " + first;
                tale.brief =
                    keeper
                    + " can hear a bell beneath the dust flats. A caravan paid for that bell before the nearest well was dug.";
                tale.evidence =
                    "The bell measures pressure in an old water leg. Its buried stop was meant to divide one spring between two camps.";
                tale.actA = "Open both stops";
                tale.endA =
                    "Water rises in both camps by evening. The bell becomes their shared clock.";
                tale.actB = "Hold a reserve";
                tale.endB = "Travelers fill a shaded emergency tank. Both camps keep its key.";
                break;
            case 3:
                tale.title = "The panes of " + first;
                tale.brief =
                    keeper
                    + " sees faces in discarded kiln glass. Every pane was cast on the night the settlement's first furnaces failed.";
                tale.evidence =
                    "The panes were ground against workers' handstamps so their families could claim the last shipment.";
                tale.actA = "Settle the claims";
                tale.endA =
                    "The last shipment funds a school. The glass carries a list of its founders.";
                tale.actB = "Keep the handstamps";
                tale.endB = "Descendants choose a pane for each door on the kiln road.";
                break;
            case 4:
                tale.title = first + "'s quiet watch";
                tale.brief =
                    keeper
                    + " reports two drumbeats under the snow each morning. The watch roster has room for only one operator.";
                tale.evidence =
                    "A second mast on the moving glacier answers by tension in the first survey cable. The reply now comes from the edge of a hidden lead.";
                tale.actA = "Mark the open lead";
                tale.endA =
                    "The watch guides sleds away from the opening. Two beats mean a safe return.";
                tale.actB = "Move the shelter";
                tale.endB =
                    "The shelter follows the survey cable to solid ground and the old watch stands down.";
                break;
            default:
                tale.title = "A second light for " + first;
                tale.brief =
                    keeper
                    + " sees a light return from a pass that has been closed since the first survey. No traveler answers the call.";
                tale.evidence =
                    "Ice has rotated the camp's missing rescue mirror. Its new reflection points straight to their buried supply cache.";
                tale.actA = "Recover the supplies";
                tale.endA = "The next relief party carries the original camp's rations home.";
                tale.actB = "Rebuild the signal";
                tale.endB = "The new mirror links two passes. The cache becomes a winter refuge.";
                break;
        }
        return tale;
    }

    public StoryLanding Landing(float radius, int terrainSeed)
    {
        if (site == null || site.Radius != radius || site.TerrainSeed != terrainSeed)
            site = new StoryLanding(this, radius, terrainSeed);
        return site;
    }

    public void Paint(Material material)
    {
        float angle = (Seed % 360) * Mathf.Deg2Rad;
        var axis = new Vector3(
            Mathf.Cos(angle),
            0.21f + (Seed % 23) * 0.015f,
            Mathf.Sin(angle)
        ).normalized;
        material.SetColor("_RegionColor", Pigment);
        material.SetVector(
            "_RegionAxis",
            new Vector4(axis.x, axis.y, axis.z, 0.58f + (Seed % 37) * 0.025f)
        );
        material.SetFloat("_RegionDetail", 1);
        if (Form < 2)
            return;
        string ground = Form < 4 ? "riverbed" : "wind_snow";
        material.SetTexture("_GrassTex", Resources.Load<Texture2D>("Surfaces/" + ground + "_diff"));
        material.SetTexture(
            "_GrassNormal",
            Resources.Load<Texture2D>("Surfaces/" + ground + "_surface")
        );
        material.SetFloat("_FieldGround", 1);
    }

    public static bool ValidSystem(string key, int slot)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 43)
            return false;
        if (slot < 32)
            return key == "CORE" + slot.ToString(CultureInfo.InvariantCulture);
        var xy = key.Split('/');
        return xy.Length == 2
            && long.TryParse(
                xy[0],
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out long x
            )
            && long.TryParse(
                xy[1],
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out long z
            )
            && key
                == x.ToString(CultureInfo.InvariantCulture)
                    + "/"
                    + z.ToString(CultureInfo.InvariantCulture);
    }

    static bool ValidVisitKey(string key)
    {
        if (
            string.IsNullOrEmpty(key)
            || key.Length < 4
            || key.Length > 45
            || key[key.Length - 2] != ':'
        )
            return false;
        char orbit = key[key.Length - 1];
        if (orbit < '0' || orbit > '2')
            return false;
        string system = key.Substring(0, key.Length - 2);
        if (!system.StartsWith("CORE", StringComparison.Ordinal))
            return ValidSystem(system, 32);
        return int.TryParse(system.Substring(4), out int index)
            && index >= 0
            && index < 32
            && ValidSystem(system, index);
    }

    public static bool ValidVisits(List<Visit> visits)
    {
        if (visits == null)
            return true; // Campaigns made before the planetary journal.
        var keys = new HashSet<string>();
        foreach (var v in visits)
            if (
                v == null
                || !ValidVisitKey(v.key)
                || v.stage < 1
                || v.stage > 4
                || !keys.Add(v.key)
            )
                return false;
        return true;
    }
}
