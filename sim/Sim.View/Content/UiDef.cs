using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.View.Content
{
    /// <summary>A colour as three channels in 0..1.2 (tints multiply a sprite's colour, so a channel can lift slightly above 1).</summary>
    public readonly struct Rgb
    {
        public float R { get; }
        public float G { get; }
        public float B { get; }

        public Rgb(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static Rgb Lerp(Rgb a, Rgb b, float t) { return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t); }

        public static Rgb operator *(Rgb a, Rgb b) { return new Rgb(a.R * b.R, a.G * b.G, a.B * b.B); }
    }

    /// <summary>One entry of the motion catalogue (spec 008 §3.12): which trigger plays which motion, how long, and its reduced form.</summary>
    public sealed class MotionDef
    {
        /// <summary>An event name (<c>CropSown</c>) or a UI action (<c>TapTile</c>, <c>SheetOpen</c>).</summary>
        public string Trigger { get; }

        /// <summary>What it does: Squash, Press, Pop, Bob, FlyToStore, FlyCoins, CountDown, Shake, Droop, Roll, Grow, SlideUp, SlideDown, Scale, CardIn.</summary>
        public string Kind { get; }
        public int DurationMs { get; }
        public string Easing { get; }

        /// <summary>The reduced-motion form: None, Instant, Flash, Fade, Static, BadgeOnly or Hidden; never a bounce or a fly.</summary>
        public string ReducedKind { get; }
        public int ReducedMs { get; }

        public MotionDef(string trigger, string kind, int durationMs, string easing, string reducedKind, int reducedMs)
        {
            Trigger = trigger;
            Kind = kind;
            DurationMs = durationMs;
            Easing = easing;
            ReducedKind = reducedKind;
            ReducedMs = reducedMs;
        }
    }

    /// <summary>The map camera's zoom stops (spec 032 §3.4, ADR 0384), as acres across the screen.</summary>
    public sealed class CameraDef
    {
        /// <summary>The view a new town, a reset or a town with no saved camera opens at.</summary>
        public float DefaultAcresAcross { get; }

        /// <summary>The closest zoom.</summary>
        public float ClosestAcresAcross { get; }

        /// <summary>The furthest zoom, except while you choose a place on the map (ADR 0384).</summary>
        public float FurthestAcresAcross { get; }

        public CameraDef(float defaultAcresAcross = 3f, float closestAcresAcross = 2f, float furthestAcresAcross = 6.1f)
        {
            FurthestAcresAcross = furthestAcresAcross;
            DefaultAcresAcross = defaultAcresAcross;
            ClosestAcresAcross = closestAcresAcross;
        }
    }

    /// <summary>The loader's timing (spec 034 §3.2, US-289).</summary>
    public sealed class LoaderDef
    {
        /// <summary>The least time the loader is on screen.</summary>
        public float MinSeconds { get; }

        /// <summary>The fade into the game.</summary>
        public float FadeSeconds { get; }

        /// <summary>How long each tip stays.</summary>
        public float TipSeconds { get; }

        public LoaderDef(float minSeconds = 1f, float fadeSeconds = 0.3f, float tipSeconds = 4f)
        {
            MinSeconds = minSeconds;
            FadeSeconds = fadeSeconds;
            TipSeconds = tipSeconds;
        }
    }

    /// <summary>Who is drawn outside (spec 034 §3.4, US-291): hours of the day, 0–24.</summary>
    public sealed class IndoorsDef
    {
        public int NightFrom { get; }
        public int NightTo { get; }
        public int MorningTo { get; }
        public int EveningFrom { get; }

        /// <summary>A house has someone out by day, or on an errand morning and evening, one hour in this many.</summary>
        public int OneIn { get; }
        public int HeatFrom { get; }
        public int HeatTo { get; }
        public int FrostOut { get; }
        public int AnimalsInFrom { get; }
        public int AnimalsOut { get; }

        /// <summary>The most labourers drawn sheltering by your home.</summary>
        public int ShelterDrawn { get; }

        public IndoorsDef(int nightFrom = 19, int nightTo = 7, int morningTo = 10, int eveningFrom = 16, int oneIn = 3, int heatFrom = 12, int heatTo = 15,
            int frostOut = 8, int animalsInFrom = 20, int animalsOut = 6, int shelterDrawn = 6)
        {
            NightFrom = nightFrom; NightTo = nightTo; MorningTo = morningTo; EveningFrom = eveningFrom; OneIn = oneIn;
            HeatFrom = heatFrom; HeatTo = heatTo; FrostOut = frostOut; AnimalsInFrom = animalsInFrom; AnimalsOut = animalsOut; ShelterDrawn = shelterDrawn;
        }
    }

    /// <summary>The look and feel data of <c>content/ui.json</c> (spec 008 §4). All of it can be tuned without re-approval.</summary>
    public sealed class UiDef
    {
        /// <summary>24 tints, one per sim hour; interpolated between hours.</summary>
        public IReadOnlyList<Rgb> DayTint { get; }

        /// <summary>Spring, Summer, Monsoon, Winter.</summary>
        public IReadOnlyList<Rgb> SeasonTint { get; }
        public Rgb ValleyTint { get; }
        public IReadOnlyList<MotionDef> Motions { get; }
        public int MaxFlyingPerEvent { get; }
        public int MaxFlyingTotal { get; }
        public int SpoilWarningHours { get; }
        public int StoreNearlyFullPercent { get; }
        public int AwayRowsMax { get; }

        /// <summary>The While you were away card shows only after at least this long away, or at the cap (ADR 0046 §2).</summary>
        public int AwayCardMinHours { get; }

        /// <summary>A yield factor at or above this percentage reads "good", at or above the fair one "fair", else "poor".</summary>
        public int RatingGoodPercent { get; }
        public int RatingFairPercent { get; }

        /// <summary>Skill where Capable, Skilled and Expert begin (below the first: Beginner), ADR 0039 §7.</summary>
        public IReadOnlyList<int> SkillBands { get; }

        /// <summary>Skill points per star (5 stars at 100).</summary>
        public int SkillStarPoints { get; }

        /// <summary>Hours a day one reference acre needs (wheat): "tends about N acres" = hours ÷ this.</summary>
        public int ReferenceAcreHours { get; }

        /// <summary>A household's happiness at or above this shows green on the Town tab, below it amber (spec 014 §7).</summary>
        public int HappyAbove { get; }

        /// <summary>
        /// A worker's output as a percentage of a typical (skill-50) worker's where "Works slowly", "Works steadily", "Works well" and
        /// "Works very well" begin (below the first: "Barely working"), one star each (spec 015 §7).
        /// </summary>
        public IReadOnlyList<int> OutputBands { get; }

        /// <summary>The weather on the map (ADR 0083), or null in content without it.</summary>
        public WeatherLookDef WeatherLook { get; }

        /// <summary>The season hint praises a crop out of season only if it spoils no faster than this a day (spec 020 §3.7).</summary>
        public Fixed HintKeepsSpoilagePerDay { get; }

        /// <summary>
        /// The first session's last letter (comeBack) names the in-season crops whose growing time falls in this range, in minutes:
        /// the ladder's 4 h and 6–8 h rungs (spec 020 §3.2, G20).
        /// </summary>
        /// <summary>The crop calendar's rungs (spec 020 §3.2, §3.6b): each rung's upper bound in minutes of growing, ascending; the last rung is everything longer.</summary>
        public IReadOnlyList<int> CalendarRungMinutes { get; }

        /// <summary>How long a hold card's button is held before it acts (spec 008 §3.15).</summary>
        public int ConfirmHoldMillis { get; }

        /// <summary>The map camera's default and closest zoom (spec 032 §3.4).</summary>
        public CameraDef Camera { get; }

        /// <summary>The loader's timing (spec 034 §3.2).</summary>
        public LoaderDef Loader { get; }

        /// <summary>Who is drawn outside (spec 034 §3.4).</summary>
        public IndoorsDef Indoors { get; }

        public int ComeBackQuickMinMinutes { get; }
        public int ComeBackQuickMaxMinutes { get; }

        public UiDef(IReadOnlyList<Rgb> dayTint, IReadOnlyList<Rgb> seasonTint, Rgb valleyTint, IReadOnlyList<MotionDef> motions,
            int maxFlyingPerEvent, int maxFlyingTotal, int spoilWarningHours, int storeNearlyFullPercent, int awayRowsMax,
            int ratingGoodPercent = 95, int ratingFairPercent = 80, IReadOnlyList<int> skillBands = null, int skillStarPoints = 20, int referenceAcreHours = 3, int awayCardMinHours = 8, int happyAbove = 60,
            IReadOnlyList<int> outputBands = null, WeatherLookDef weatherLook = null, Fixed? hintKeepsSpoilagePerDay = null,
            int comeBackQuickMinMinutes = 181, int comeBackQuickMaxMinutes = 540, IReadOnlyList<int> calendarRungMinutes = null, int confirmHoldMillis = 1000, CameraDef camera = null, LoaderDef loader = null, IndoorsDef indoors = null)
        {
            Indoors = indoors ?? new IndoorsDef();
            Camera = camera ?? new CameraDef();
            Loader = loader ?? new LoaderDef();
            ConfirmHoldMillis = confirmHoldMillis;
            CalendarRungMinutes = new List<int>(calendarRungMinutes ?? new[] { 60, 180, 300, 540, 900 }).AsReadOnly();
            ComeBackQuickMinMinutes = comeBackQuickMinMinutes;
            ComeBackQuickMaxMinutes = comeBackQuickMaxMinutes;
            HintKeepsSpoilagePerDay = hintKeepsSpoilagePerDay ?? Fixed.Parse("0.03");
            WeatherLook = weatherLook;
            OutputBands = new List<int>(outputBands ?? new[] { 70, 85, 97, 110 }).AsReadOnly();
            SkillBands = new List<int>(skillBands ?? new[] { 35, 55, 75 }).AsReadOnly();
            SkillStarPoints = skillStarPoints;
            ReferenceAcreHours = referenceAcreHours;
            DayTint = new List<Rgb>(dayTint).AsReadOnly();
            SeasonTint = new List<Rgb>(seasonTint).AsReadOnly();
            ValleyTint = valleyTint;
            Motions = new List<MotionDef>(motions).AsReadOnly();
            MaxFlyingPerEvent = maxFlyingPerEvent;
            MaxFlyingTotal = maxFlyingTotal;
            SpoilWarningHours = spoilWarningHours;
            StoreNearlyFullPercent = storeNearlyFullPercent;
            AwayRowsMax = awayRowsMax;
            AwayCardMinHours = awayCardMinHours;
            HappyAbove = happyAbove;
            RatingGoodPercent = ratingGoodPercent;
            RatingFairPercent = ratingFairPercent;
        }

        public MotionDef Motion(string trigger)
        {
            foreach (MotionDef m in Motions)
                if (m.Trigger == trigger) return m;
            return null;
        }

        /// <summary>The day tint at a time of day, interpolated between the two hours around it.</summary>
        public Rgb TintAt(long secondOfDay)
        {
            long s = ((secondOfDay % 86400) + 86400) % 86400;
            int h = (int)(s / 3600);
            float frac = (s % 3600) / 3600f;
            return Rgb.Lerp(DayTint[h], DayTint[(h + 1) % 24], frac);
        }
    }
}
