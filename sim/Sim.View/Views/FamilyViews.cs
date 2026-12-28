using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>The founder's family on screen (spec 035 §7): Dadi's page about the match and the *Your family* rows of *You and your family*.</summary>
    public static class FamilyView
    {
        public const string MatchChapter = "match";

        /// <summary>Dadi's page "A match for you" (§3.2, Preview 47): not a chapter of the guide; due while <see cref="FamilyRules.MatchDue"/>, its card answers it.</summary>
        public static LetterVm MatchLetter(ViewContext ctx)
        {
            var s = ctx.Strings;
            Simulation sim = ctx.Sim;
            var vm = new LetterVm
            {
                ChapterId = MatchChapter,
                Title = s.Get("family.match.title"),
                Text = s.Get("family.match.letter", "name", sim.State.Farm.Founder.Name ?? "", "village", Village(ctx),
                    "cost", ctx.Fmt.Amount((FamilyRules.WeddingCost(sim) + 50_000) / 100_000 * 100_000)), // "about": to the nearest thousand
                Signature = s.Get("letter.signature"),
                Footer = s.Get("family.match.footer"),
            };
            vm.Buttons.Add(new CardButton(LetterIds.Continue, s.Get("letter.continue"), ActionKind.Primary));
            return vm;
        }

        /// <summary>The wedding's toast: "You married Sita of Rampur."</summary>
        public static string Married(ViewContext ctx, Sim.Core.Events.FounderMarried e)
        {
            Citizen wife = ctx.Sim.State.Citizens.Citizen(e.Wife);
            return ctx.Strings.Get("family.married", "name", wife == null ? "" : TownWords.First(ctx, wife),
                "village", ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[e.Village]));
        }

        /// <summary>The village of the match on offer now.</summary>
        public static string Village(ViewContext ctx)
        {
            return ctx.Strings.Get("village." + ctx.Sim.Config.Game.Population.Villages[FamilyRules.MatchVillage(ctx.Sim)]);
        }

        /// <summary>
        /// *Your family* (§7), after *Your home*: from the match's era, <b>Find a match</b> while unmarried (the card at any time, G1), else
        /// each member with what they do.
        /// </summary>
        public static void Lines(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!FamilyRules.On(sim)) return;
            var s = ctx.Strings;
            if (!FamilyRules.Married(sim))
            {
                if (sim.State.Era == null || sim.State.Era.Current < FamilyRules.Defs(sim).UnlockEra) return;
                vm.Lines.Add(LineVm.Header(s.Get("family.title")));
                vm.Lines.Add(new LineVm(s.Get("family.match.title"), s.Get("family.findValue", "village", Village(ctx)))
                {
                    Action = new ActionVm(NamingCard.MatchId, s.Get("family.find"), ctx.Fmt.Coins(FamilyRules.WeddingCost(sim)), ActionKind.Primary, true, null, null),
                });
                return;
            }
            vm.Lines.Add(LineVm.Header(s.Get("family.title")));
            vm.Lines.Add(new LineVm(null, null) { Tree = Tree(ctx) });
            foreach (Citizen c in FamilyRules.Members(sim))
            {
                string label = c.Ageless ? s.Get("family.wife", "name", TownWords.First(ctx, c))
                    : s.Get("family.member", "name", TownWords.First(ctx, c), "age", ctx.Fmt.Integer(CitizenRules.Age(sim, c)));
                vm.Lines.Add(new LineVm(label, Doing(ctx, c), DoingWhy(ctx, c), c.Id)
                {
                    Note = DoingWhy(ctx, c) == "familyFields" ? FamilyCard.FieldsFull(ctx, c) : null,
                    Icon = TownWords.Portrait(ctx, c), Opens = new SheetRequest("Citizen", c.Id),
                    Action = ActionVm.Open("citizen:" + c.Id, s.Get("action.see"), new SheetRequest("Citizen", c.Id)),
                });
            }
            bool on = sim.State.Farm.Founder.WantChild;
            vm.Lines.Add(new LineVm(s.Get("family.wish"), Wish(ctx), "familyChild")
            {
                Action = new ActionVm("wish", s.Get(on ? "settings.on" : "settings.off"), null, on ? ActionKind.Primary : ActionKind.Secondary, true, null, at => new SetWantChild(at, !on)),
            });
            int plan = sim.State.Farm.Founder.DietPlan, pct = FamilyRules.ScalePct(sim);
            Sim.Core.Definitions.DietPlanDef p = sim.Config.Game.Farm.DietPlans[plan];
            string living = p.CostPerSeason == 0 // the bare minimum: nothing to multiply
                ? s.Get("family.livingFree", "plan", s.Get(p.NameKey), "n", ctx.Fmt.Integer(FamilyRules.AtHome(sim)))
                : s.Get("family.livingValue", "plan", s.Get(p.NameKey), "cost", ctx.Fmt.Amount(Sim.Core.Market.MarketRules.Indexed(sim, p.CostPerSeason)),
                    "scale", ctx.Fmt.Decimal1(Sim.Core.Maths.Fixed.FromRatio(pct, 100)), "n", ctx.Fmt.Integer(FamilyRules.AtHome(sim)), "total", ctx.Fmt.Amount(FamilyRules.LivingCost(sim, plan)));
            vm.Lines.Add(new LineVm(s.Get("family.living"), living, "diet", plan));
        }

        /// <summary>
        /// The founder's household as a tree (§7): you and your wife at the top, your children below, a son's wife beside him and their
        /// children below them. You are not a citizen: your place opens this sheet.
        /// </summary>
        public static FamilyTreeVm Tree(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            FamilyTreeVm tree = HouseholdSheet.Tree(ctx, sim.State.Citizens.Family);
            if (tree.Generations.Count == 0) tree.Generations.Add(new System.Collections.Generic.List<TreePersonVm>());
            System.Collections.Generic.List<TreePersonVm> top = tree.Generations[0];
            int wife = top.FindIndex(p => p.CitizenId == sim.State.Farm.Founder.WifeId);
            TreePersonVm her = wife < 0 ? null : top[wife];
            if (her != null) top.RemoveAt(wife);
            top.Insert(0, new TreePersonVm(ctx.Strings.Get("family.you", "name", sim.State.Farm.Founder.Name ?? ""), "portrait_founder", Citizen.FounderId));
            if (her != null) top.Insert(1, new TreePersonVm(her.Text, her.Icon, her.CitizenId) { SpouseOfPrevious = true });
            return tree;
        }

        /// <summary>What a member is doing (§7): the wife's or a grown member's work, a child at school (the year) or at home.</summary>
        public static string Doing(ViewContext ctx, Citizen c)
        {
            if (!HouseholdRules.IsChild(ctx.Sim, c)) return Work(ctx, c);
            return CitizenSheet.SchoolingKey(ctx.Sim, c) == "pupil" ? CitizenSheet.Schooling(ctx, c) : ctx.Strings.Get("family.atHome");
        }

        /// <summary>The *Why?* behind <see cref="Doing"/>'s number: their hours on your fields, their pay outside, their school year; none without one.</summary>
        public static string DoingWhy(ViewContext ctx, Citizen c)
        {
            if (HouseholdRules.IsChild(ctx.Sim, c)) return CitizenSheet.SchoolingKey(ctx.Sim, c) == "pupil" ? "citizen.school" : null;
            if (!c.Ageless && HouseholdRules.IsElder(ctx.Sim, c)) return null;
            if (Sim.Core.Town.CollegeRules.Studying(c)) return FamilyCollegeSheet.CollegeWhy;
            if (FamilyCollegeSheet.PostNow(ctx, c) != null) return FamilyCollegeSheet.PostWhy;
            return c.FamilyWork == FamilyWork.Outside ? "familyOutside" : c.FamilyWork == FamilyWork.Fields ? "familyFields" : null;
        }

        /// <summary>The wish's row (§3.5): on with its chance, waiting for the spacing, all children born, or no room (with the next home's room); off.</summary>
        public static string Wish(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!sim.State.Farm.Founder.WantChild) return s.Get("family.wishOff");
            Sim.Core.Definitions.FamilyDefs d = FamilyRules.Defs(sim);
            if (FamilyRules.Children(sim) >= d.MaxChildren) return s.Get("family.wishAll", "n", ctx.Fmt.Integer(d.MaxChildren));
            if (!FamilyRules.HasRoom(sim))
            {
                return s.Get("family.noRoom", "n", ctx.Fmt.Integer(FamilyRules.AtHome(sim)), "room", ctx.Fmt.Integer(FamilyRules.Room(sim))) + NextRoom(ctx);
            }
            long left = FamilyRules.SpacingLeft(sim);
            if (left > 0) return s.Plural("family.wishWait", left);
            if (d.BirthChance <= Sim.Core.Maths.Fixed.Zero) return s.Get("settings.on"); // a valley tuned to no births (spec 035 §4 allows 0)
            long oneIn = (Sim.Core.Maths.Fixed.One / d.BirthChance).RoundToLong();
            return s.Get("family.wishOn", "n", ctx.Fmt.Integer(oneIn));
        }

        /// <summary>". A khaprail house has room for 6" (the next home step's room), or "" at the top.</summary>
        public static string NextRoom(ViewContext ctx)
        {
            Sim.Core.Definitions.HomeStepDef next = Sim.Core.Farm.HomeRules.Next(ctx.Sim);
            return next == null ? "" : ctx.Strings.Get("family.noRoomNext", "home", ctx.Strings.Get("home.short." + (Sim.Core.Farm.HomeRules.StepIndex(ctx.Sim) + 1)), "room", ctx.Fmt.Integer(next.FamilyRoom));
        }

        /// <summary>What a member does today: hours on your fields, outside (a day's pay) or at home; an elder rests.</summary>
        public static string Work(ViewContext ctx, Citizen c)
        {
            var d = FamilyRules.Defs(ctx.Sim);
            if (!c.Ageless && HouseholdRules.IsElder(ctx.Sim, c)) return ctx.Strings.Get("town.job.retired");
            if (Sim.Core.Town.CollegeRules.Studying(c)) return ctx.Strings.Get("town.job.college", "subject", CollegeSheet.Trade(ctx, c.Subject).ToLowerInvariant());
            if (FamilyCollegeSheet.PostNow(ctx, c) is string post) return post;
            if (c.FamilyWork == FamilyWork.Outside) return ctx.Strings.Get("family.work.outside", "pay", ctx.Fmt.Amount(FamilyCard.OutsidePay(ctx, c)));
            if (c.FamilyWork != FamilyWork.Fields) return ctx.Strings.Get("family.work.home");
            var hours = c.Ageless ? (FamilyRules.Nursing(ctx.Sim, c) ? d.NursingHours : d.WifeHours) : d.GrownHours;
            return ctx.Strings.Get("family.work.fields", "hours", Hours(ctx, hours));
        }

        /// <summary>"4" for whole hours, "4.5" otherwise.</summary>
        public static string Hours(ViewContext ctx, Sim.Core.Maths.Fixed hours)
        {
            string h = ctx.Fmt.Decimal1(hours);
            return h.EndsWith(".0", System.StringComparison.Ordinal) ? h.Substring(0, h.Length - 2) : h;
        }
    }
}
