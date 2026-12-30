using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The Town life <em>Why?</em>s (spec 026 §7): approval, each reputation score by its parts and weights, what the name does, crime and inequality. Words, never a factor (ADR 0043).</summary>
    public static partial class WhyView
    {
        private static WhyVm LifeApproval(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TownLifeState st = TownLifeRules.State(sim);
            PetitionDef d = PetitionRules.Def(sim);
            WhyVm vm = New(ctx, "why.life.approval.title", Num(ctx, st.Approval));
            Row(vm, ctx, "why.life.approval.start", ctx.Fmt.Integer(TownLifeRules.Def(sim).ApprovalStart));
            Row(vm, ctx, "why.life.approval.happiness", Num(ctx, Sim.Core.People.HappinessRules.Town(sim)), "neutral", ctx.Fmt.Integer(d.NeutralHappiness));
            Row(vm, ctx, "why.life.approval.step", TownLifeSheet.Signed(ctx, (int)PetitionRules.Step(d, Sim.Core.People.HappinessRules.Town(sim))), "max", ctx.Fmt.Integer(d.StepMax));
            Row(vm, ctx, "why.life.approval.endings", ctx.Strings.Get("why.life.approval.endingsValue", "done", TownLifeSheet.Signed(ctx, d.Done), "kept", TownLifeSheet.Signed(ctx, d.Kept), "declined", TownLifeSheet.Signed(ctx, d.Declined), "ignored", TownLifeSheet.Signed(ctx, d.Ignored), "broken", TownLifeSheet.Signed(ctx, d.Broken)));
            Text(vm, ctx, "why.life.approval.text");
            return vm;
        }

        /// <summary>A petition's <em>Why?</em> (spec 026 §3.2): how many families, how many it takes, and what answers it.</summary>
        private static WhyVm LifePetition(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TownLifeState st = TownLifeRules.State(sim);
            PetitionDef d = PetitionRules.Def(sim);
            TownPetition p = st.Petitions.Find(x => x.Id == id);
            if (p == null) return New(ctx, "why.life.petition.title", "");
            WhyVm vm = New(ctx, "why.life.petition.title", ctx.Strings.Plural("petition.families", p.Households));
            Row(vm, ctx, "why.life.petition.count", ctx.Fmt.Integer(p.Households));
            Row(vm, ctx, "why.life.petition.needed", ctx.Fmt.Integer(PetitionRules.Needed(sim, d, TownLifeRules.Yours(sim).Count)));
            Row(vm, ctx, "why.life.petition.answer", ctx.Strings.Get("why.life.petition.answerValue"));
            Text(vm, ctx, "why.life.petition.text." + p.Topic);
            if (p.Protest) Text(vm, ctx, "why.life.petition.protest", "n", ctx.Fmt.Integer(ElectionRules.Def(sim).ProtestHappiness), "closes", ctx.Fmt.Integer(ElectionRules.Def(sim).ProtestCloses));
            return vm;
        }

        /// <summary>What a festival costs (spec 026 §3.1): so much for each of the town's people, at this year's prices.</summary>
        private static WhyVm Festival(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            int kind = (int)id;
            WhyVm vm = New(ctx, "why.festival.title", Money(ctx, FestivalRules.Cost(sim, kind)));
            Row(vm, ctx, "why.festival.perPerson", ctx.Fmt.PaiseCoins(Sim.Core.Market.MarketRules.Indexed(sim, FestivalRules.Def(sim).Kinds[kind].PerPerson * Sim.Core.Finance.Money.Coin)));
            Row(vm, ctx, "why.festival.people", ctx.Fmt.Integer(FestivalRules.People(sim)));
            Text(vm, ctx, "why.festival.text");
            return vm;
        }

        /// <summary>The day's happiness: inside the venue's reach and elsewhere, gone the next day.</summary>
        private static WhyVm FestivalLift(ViewContext ctx, long id)
        {
            FestivalDef d = FestivalRules.Def(ctx.Sim);
            WhyVm vm = New(ctx, "why.festivalLift.title", "+" + ctx.Fmt.Integer(d.InReach));
            int hall = FestivalRules.Reach(ctx.Sim, FestivalDef.Hall);
            if (hall >= UtilityDef.Whole) Row(vm, ctx, "why.festivalLift.hallAll", "+" + ctx.Fmt.Integer(d.InReach));
            else Row(vm, ctx, "why.festivalLift.hall", "+" + ctx.Fmt.Integer(d.InReach), "m", ctx.Fmt.Integer(hall));
            Row(vm, ctx, "why.festivalLift.square", "+" + ctx.Fmt.Integer(d.InReach), "m", ctx.Fmt.Integer(FestivalRules.Reach(ctx.Sim, FestivalDef.Square)));
            Row(vm, ctx, "why.festivalLift.else", "+" + ctx.Fmt.Integer(d.Outside));
            Text(vm, ctx, "why.festivalLift.text");
            return vm;
        }

        /// <summary>What sells more on the day, by the kind of shop.</summary>
        private static WhyVm FestivalShops(ViewContext ctx, long id)
        {
            FestivalDef d = FestivalRules.Def(ctx.Sim);
            WhyVm vm = New(ctx, "why.festivalShops.title", "+" + Pct(ctx, d.ShopChai));
            Row(vm, ctx, "why.festivalShops.chai", "+" + Pct(ctx, d.ShopChai));
            Row(vm, ctx, "why.festivalShops.veg", "+" + Pct(ctx, d.ShopVeg));
            Text(vm, ctx, "why.festivalShops.text");
            return vm;
        }

        /// <summary>The day of rest: its hours, who rests and what stays open.</summary>
        private static WhyVm FestivalDay(ViewContext ctx, long id)
        {
            WhyVm vm = New(ctx, "why.festivalDay.title", ctx.Strings.Get("festival.allDay"));
            Text(vm, ctx, "why.festivalDay.text");
            Text(vm, ctx, "why.festivalDay.open");
            return vm;
        }

        private static WhyVm LifeScore(ViewContext ctx, long id)
        {
            int i = (int)id;
            TownLifeDef d = TownLifeRules.Def(ctx.Sim);
            TownLifeState st = TownLifeRules.State(ctx.Sim);
            WhyVm vm = New(ctx, "why.life.score.title", Num(ctx, st.Reputation[i]), "name", ctx.Strings.Get("life.score." + i));
            vm.Kicker = ctx.Strings.Get("why.life.read"); // its figures are the last close's, not this minute's
            Fixed parts = Fixed.Zero;
            for (int k = 0; k < TownLifeDef.PartsEach; k++)
            {
                Fixed part = st.Parts[i * TownLifeDef.PartsEach + k];
                string label = ctx.Strings.Get("life.part." + i + "." + k, "v", Num(ctx, part)) + " · " + ctx.Strings.Get("why.life.weight", "w", ctx.Fmt.Integer(d.Weights[i][k]));
                parts += part.MulRatio(d.Weights[i][k], 100);
                vm.Rows.Add(new WhyRowVm(label, ctx.Strings.Get("why.life.contrib", "n", ctx.Fmt.Decimal1(part.MulRatio(d.Weights[i][k], 100)))));
            }
            // The founder's home (spec 034 §3.3, AC-14) as it was at the reading, so the rows add up to the score shown: a step finished
            // since counts from the next close (the sprint's review). The score's rest beyond its parts is the home's points.
            Fixed home = i == TownLifeDef.Livability ? st.Reputation[i] - parts : Fixed.Zero;
            if (home > Fixed.Zero)
            {
                int step = Sim.Core.Farm.HomeRules.StepIndex(ctx.Sim);
                var steps = Sim.Core.Farm.HomeRules.Def(ctx.Sim).Steps;
                for (int j = step; j > 0; j--) if (Fixed.FromInt(steps[j].Livability) == home) { step = j; break; } // the step lived in at the reading (a score capped at 100: the current one)
                vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("why.life.home", "home", ctx.Strings.Get("home.short." + step)), ctx.Strings.Get("why.life.contrib", "n", ctx.Fmt.Decimal1(home))));
            }
            // The environment score's rest beyond its parts, as at the reading: the solar park's points (spec 049 §3.4) less the dirty river's (spec 042 §3.6). The park gives 5 at most and a
            // river's state takes 8 or 15, so the sum says which of them it was.
            if (i == TownLifeDef.Scores - 1)
            {
                Fixed rest = st.Reputation[i] - parts, half = Fixed.FromRatio(1, 2), most = Fixed.FromInt(SolarRules.Def(ctx.Sim)?.Environment ?? 0);
                int river = 0;
                if (RiverRules.Def(ctx.Sim) != null)
                    foreach (int less in RiverRules.Def(ctx.Sim).Environment)
                    {
                        river = less;
                        if (rest + Fixed.FromInt(less) > -half) break;
                    }
                Fixed park = rest + Fixed.FromInt(river);
                if (park > most) park = most;
                if (park >= half) vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("solar.title"), ctx.Strings.Get("why.life.contrib", "n", ctx.Fmt.Decimal1(park))));
                if (river > 0) vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("why.life.river"), ctx.Strings.Get("why.life.riverLess", "n", ctx.Fmt.Integer(river))));
            }
            vm.Footnote = ctx.Strings.Get("why.life.score.text." + i);
            return vm;
        }

        private static WhyVm LifePull(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TownLifeState st = TownLifeRules.State(sim);
            Fixed pull = TownLifeRules.Pull(sim);
            WhyVm vm = New(ctx, "why.life.pull.title", Num(ctx, pull));
            Row(vm, ctx, "why.life.pull.approval", Num(ctx, st.Approval));
            Row(vm, ctx, "why.life.pull.mean", Num(ctx, TownLifeRules.Mean(st)));
            if (TitleRules.Held(sim) is TitleDef named && named.Pull > Fixed.Zero) vm.Rows.Add(new WhyRowVm(TitleSheet.HeldName(ctx), "+" + ctx.Fmt.Percent(named.Pull))); // spec 053 §3.4
            Row(vm, ctx, "why.life.pull.wait", ctx.Strings.Get("why.life.hours", "n", ctx.Fmt.Integer(GrowthLine.HoursBetween(sim)), "base", ctx.Fmt.Integer(GrowthLine.HoursBetween(sim, withPull: false))));
            Row(vm, ctx, "why.life.pull.grants", ctx.Fmt.Decimal1((TownLifeRules.GrantFactor(sim) - Fixed.One) * Fixed.FromInt(100)) + "%");
            Text(vm, ctx, "why.life.pull.text");
            return vm;
        }

        private static WhyVm LifeCrime(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TownLifeDef d = TownLifeRules.Def(sim);
            TownLifeState st = TownLifeRules.State(sim);
            WhyVm vm = New(ctx, "why.life.crime.title", Num(ctx, TownLifeRules.CrimeTown(sim)));
            Row(vm, ctx, "why.life.crime.base", ctx.Fmt.Integer(d.CrimeBase));
            Row(vm, ctx, "why.life.crime.unemployed", Num(ctx, d.CrimePerUnemployed * Fixed.FromRatio(st.UnemployedPermille, 10)), "n", ctx.Fmt.Decimal1(Fixed.FromRatio(st.UnemployedPermille, 10)));
            Row(vm, ctx, "why.life.crime.inequality", Num(ctx, d.CrimeInequalityShare * st.Score), "n", Num(ctx, st.Score));
            // The reading's rest beyond these three is the town's size (spec 043 §3.1).
            Fixed size = st.Crime - (Fixed.FromInt(d.CrimeBase) + d.CrimePerUnemployed * Fixed.FromRatio(st.UnemployedPermille, 10) + d.CrimeInequalityShare * st.Score);
            if (size >= Fixed.One) Row(vm, ctx, "why.life.crime.size", "+" + Num(ctx, size));
            Fixed watch = st.Crime - TownLifeRules.CrimeTown(sim);
            if (watch > Fixed.Zero) Row(vm, ctx, StationRules.IsOpen(sim, StationRules.Police) ? "why.life.crime.police" : "why.life.crime.watchman", "−" + Num(ctx, watch));
            Text(vm, ctx, "why.life.crime.text");
            return vm;
        }

        private static WhyVm LifeRatio(ViewContext ctx, long id)
        {
            TownLifeDef d = TownLifeRules.Def(ctx.Sim);
            TownLifeState st = TownLifeRules.State(ctx.Sim);
            if (!st.RatioKnown)
            {
                WhyVm few = New(ctx, "why.life.ratio.title", ctx.Strings.Get("life.ratioFewValue"));
                Text(few, ctx, "why.life.ratio.few", "n", ctx.Fmt.Integer(d.NeedsHouseholds));
                return few;
            }
            WhyVm vm = New(ctx, "why.life.ratio.title", ctx.Strings.Get("life.ratioValue", "n", ctx.Fmt.Decimal1(st.Ratio)));
            Row(vm, ctx, "why.life.ratio.rich", Money(ctx, st.RichestMean));
            Row(vm, ctx, "why.life.ratio.poor", Money(ctx, st.PoorestMean));
            Row(vm, ctx, "why.life.ratio.felt", ctx.Strings.Get("why.life.points", "n", ctx.Fmt.Integer(System.Math.Max(0, System.Math.Min(d.MaxPoints, (int)st.Ratio.FloorToLong() - d.HappinessAbove)))));
            Text(vm, ctx, "why.life.ratio.text", "n", ctx.Fmt.Integer(d.HappinessAbove), "max", ctx.Fmt.Integer(d.PushOutAt));
            return vm;
        }

        /// <summary>The crime overlay's card: the acre's crime, the town's, and what the watchman takes off here.</summary>
        internal static WhyVm LifeCrimeAcre(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            TownLifeState st = TownLifeRules.State(sim);
            Fixed here = TownLifeRules.CrimeAtTile(sim, (int)id);
            WhyVm vm = New(ctx, "why.life.acre.title", Num(ctx, here));
            Row(vm, ctx, "why.life.acre.town", Num(ctx, st.Crime));
            Row(vm, ctx, StationRules.IsOpen(sim, StationRules.Police) ? "why.life.acre.police" : "why.life.acre.watchman", ctx.Strings.Get("why.life.less", "n", Num(ctx, st.Crime - here)));
            Row(vm, ctx, "why.life.acre.value", ctx.Fmt.Decimal2(TownLifeRules.LandValueTerm(sim, (int)id)));
            Text(vm, ctx, "why.life.acre.text");
            return vm;
        }
    }
}
