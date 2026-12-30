using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>
    /// The moments the Chronicle keeps (spec 029 §3.2, ADR 0165). The numbers are saved, so a kind is only ever added at the end. The first
    /// fourteen are written once; <see cref="RecordHarvest"/> to <see cref="PetitionKept"/> repeat at most once a season; a story's step and
    /// the line a town's Chronicle begins with are written whenever they come.
    /// </summary>
    public enum ChronicleKind
    {
        Founding = 0,
        Hamlet = 1,
        Village = 2,
        Township = 3,
        FirstSettler = 4,
        FirstChild = 5,
        FirstLiterateChild = 6,
        FirstAdultReader = 7,
        FirstFestival = 8,
        SchoolOpened = 9,
        ClinicBuilt = 10,
        RoadBuilt = 11,
        FirstOrchard = 12,
        FirstProfit = 13,
        RecordHarvest = 14,
        BusinessFounded = 15,
        BusinessSold = 16,
        BusinessClosed = 17,
        FireSurvived = 18,
        EpidemicSurvived = 19,
        LoanCleared = 20,
        PetitionKept = 21,
        Story = 22,
        Begins = 23,

        /// <summary>The founder's home is the next step (spec 034 §3.3, US-290): A the step.</summary>
        HomeBuilt = 24,

        /// <summary>The founder's wedding (spec 035 §3.2, US-295), once: A the bride's village, B the wife.</summary>
        FounderWedding = 25,

        /// <summary>A birth in the founder's family (spec 035 §3.5), each one: A the drawn name, B the child.</summary>
        FamilyBirth = 26,

        /// <summary>A grown child's wedding (spec 035 §3.6), each one: A the village, B the child.</summary>
        FamilyWedding = 27,

        /// <summary>The first family at home in a flat of yours (US-303, spec 037 §5), once.</summary>
        FirstFlats = 28,

        /// <summary>A poll's count seen (spec 041 §3.3, US-164), each one: A the share, B the result (<see cref="Town.PollResult"/>).</summary>
        PollHeld = 29,

        /// <summary>A tender your firm won (spec 041 §3.8, US-167), each one: A your bid in per cent of the estimate, B your price, the id the work.</summary>
        TenderWon = 30,

        /// <summary>A scandal broke (spec 041 §3.9, US-167), each one: A the score it broke at.</summary>
        ScandalBroke = 31,
        Town = 32,

        /// <summary>The town's first big building of 16 flats (spec 047 §5), once.</summary>
        FirstBigBuilding = 33,

        /// <summary>The solar park opened (spec 049 §5), once.</summary>
        SolarPark = 34,

        /// <summary>The college opened (spec 049 §5), once.</summary>
        College = 35,

        /// <summary>The hospital opened (spec 049 §5), once.</summary>
        Hospital = 36,

        /// <summary>The town became a City (spec 049 §3.7), once: A its people then.</summary>
        City = 37,

        /// <summary>A child of yours finished the college (spec 049 §3.5), each one: A the subject, B the child.</summary>
        FamilyGraduate = 38,

        /// <summary>The first season contract signed (spec 052 §5), once: the id is the good.</summary>
        FirstContract = 39,

        /// <summary>Another city trusts you fully (spec 052 §5): the id is the city.</summary>
        FullTrust = 40,

        /// <summary>The City's title for a year (spec 053 §3.4), each one: the id is the title.</summary>
        Title = 41,
    }

    /// <summary>One kind of moment: its id (the string table's key is <c>chronicle.&lt;id&gt;</c>) and the icon its line shows.</summary>
    public sealed class ChronicleKindDef
    {
        public string Id { get; internal set; }
        public string Icon { get; internal set; }
    }

    /// <summary><c>chronicle.json</c> (spec 029 §4): how many entries are kept, the record harvest's floor and rise, and each kind's id and icon.</summary>
    public sealed class ChronicleDefs
    {
        public static readonly string[] KindIds =
        {
            "founding", "hamlet", "village", "township", "firstSettler", "firstChild", "firstLiterateChild", "firstAdultReader", "firstFestival",
            "schoolOpened", "clinicBuilt", "roadBuilt", "firstOrchard", "firstProfit", "recordHarvest", "businessFounded", "businessSold",
            "businessClosed", "fireSurvived", "epidemicSurvived", "loanCleared", "petitionKept", "story", "begins", "homeBuilt", "founderWedding",
            "familyBirth", "familyWedding", "firstFlats", "pollHeld", "tenderWon", "scandalBroke", "town", "firstBigBuilding", "solarPark", "college", "hospital", "city", "familyGraduate", "firstContract", "fullTrust", "cityTitle",
        };

        /// <summary>Entries kept; the oldest repeating one goes first when full (the once-only kinds, the eras and the founding never go).</summary>
        public int Keep { get; internal set; }

        /// <summary>A crop's season total of at least this many grams, and at least <see cref="RecordRise"/> above its best, is a record (§3.3).</summary>
        public long RecordMinGrams { get; internal set; }
        public Fixed RecordRise { get; internal set; }

        /// <summary>The Almanacs kept (§3.4), and the profit a best return must reach (1/100 coin): a smaller one is "a quiet year".</summary>
        public int AlmanacKeep { get; internal set; }
        public long MinProfit { get; internal set; }

        public IReadOnlyList<ChronicleKindDef> Kinds { get; internal set; }

        /// <summary>True for the fourteen kinds written once (§3.2): they are pinned.</summary>
        public static bool Once(ChronicleKind k) { return k <= ChronicleKind.FirstProfit || k == ChronicleKind.FounderWedding || k == ChronicleKind.FirstFlats || k == ChronicleKind.Town || (k >= ChronicleKind.FirstBigBuilding && k <= ChronicleKind.City) || k == ChronicleKind.FirstContract; }

        /// <summary>True for the eight kinds that write at most one a season (§3.2).</summary>
        public static bool Repeats(ChronicleKind k) { return k >= ChronicleKind.RecordHarvest && k <= ChronicleKind.PetitionKept; }

        /// <summary>The kinds the cap never drops: the once-only ones and the line a Chronicle begins with.</summary>
        public static bool Pinned(ChronicleKind k) // three home lines at most; the family's few births and weddings (the home's room bounds them)
        {
            return Once(k) || k == ChronicleKind.Begins || k == ChronicleKind.HomeBuilt || k == ChronicleKind.FamilyBirth || k == ChronicleKind.FamilyWedding;
        }
    }

    /// <summary>The four citizen arcs (spec 029 §3.6): the order is their priority when several steps fall on one close.</summary>
    public enum StoryArc { Stall = 0, Reader = 1, Migrant = 2, LongLife = 3 }

    /// <summary><c>stories.json</c> (spec 029 §3.6, §4): every number of the four arcs.</summary>
    public sealed class StoriesDefs
    {
        /// <summary>A stall of his own: seasons worked, household savings (1/100 coin, year-0), motivation, the chance each season, and the seasons after leaving the stall is judged.</summary>
        public int StallSeasons { get; internal set; }
        public long StallSavings { get; internal set; }
        public Fixed StallMotivation { get; internal set; }
        public Fixed StallChance { get; internal set; }
        public int StallJudgedAfter { get; internal set; }

        /// <summary>The first reader in the family: the age at which a paid job or a hire is the third step.</summary>
        public int ReaderAdultAge { get; internal set; }

        /// <summary>A migrant family that stays: the seasons of the first and second step.</summary>
        public int MigrantFirst { get; internal set; }
        public int MigrantSecond { get; internal set; }

        /// <summary>A long life: the three ages, and the age from which a death is remembered.</summary>
        public IReadOnlyList<int> LifeAges { get; internal set; }
        public int LifeDiedFrom { get; internal set; }
    }
}
