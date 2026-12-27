using Sim.Core;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Your title from the Town (spec 036 §3.9 item 4, ADR 0264 G16): "Mayor" while you hold the council's chair, "Founder" in opposition.
    /// It heads the Town sheet, sub-heads the Founder sheet, sits on the council hall's sheet and names the round council button's badge.
    /// </summary>
    public static class Mayor
    {
        public const string Why = "mayor";

        /// <summary>The title applies from the Town, once the council's politics are running.</summary>
        public static bool On(Simulation sim) { return ElectionRules.On(sim); }

        public static string Title(ViewContext ctx) { return ctx.Strings.Get(ElectionRules.InOpposition(ctx.Sim) ? "mayor.founder" : "mayor.mayor"); }

        /// <summary>"Mayor Sanjay", or "Founder Sanjay" in opposition.</summary>
        public static string Named(ViewContext ctx) { return ctx.Sim.State.Farm.Founder.Name == null ? Title(ctx) : ctx.Strings.Get("mayor.named", "title", Title(ctx), "name", ctx.Sim.State.Farm.Founder.Name); }

        /// <summary>The Founder sheet's subtitle: "Mayor · Chandanwadi".</summary>
        public static string Subtitle(ViewContext ctx) { string town = ctx.Sim.State.Farm.Founder.TownName; return town == null ? Title(ctx) : ctx.Strings.Get("mayor.founderSubtitle", "title", Title(ctx), "town", town); }

        /// <summary>The Town sheet's heading: "Mayor Sanjay · Chandanwadi".</summary>
        public static string Heading(ViewContext ctx) { string town = ctx.Sim.State.Farm.Founder.TownName; return town == null ? Named(ctx) : ctx.Strings.Get("mayor.heading", "named", Named(ctx), "town", town); }

        /// <summary>What waits for you at the council: open petitions you answer and a staged budget change put to a hostile council's vote (the round button's badge).</summary>
        public static int Waiting(Simulation sim)
        {
            if (!TreasuryRules.IsOpen(sim) || ElectionRules.InOpposition(sim)) return 0; // a rival chair answers petitions and holds the vote
            int n = 0;
            if (TownLifeRules.Known(sim))
                foreach (TownPetition p in TownLifeRules.State(sim).Petitions) if (p.Status == PetitionStatus.Open) n++;
            if (CouncilRules.NeedsVote(sim) && CouncilRules.StagedCount(sim) > 0) n++;
            return n;
        }

        /// <summary>Where the round button leads: the treasury (the budget and the vote, the petitions), on the tab of what waits.</summary>
        public static SheetRequest Open(Simulation sim)
        {
            bool petition = false;
            if (TownLifeRules.Known(sim) && !ElectionRules.InOpposition(sim))
                foreach (TownPetition p in TownLifeRules.State(sim).Petitions) if (p.Status == PetitionStatus.Open) petition = true;
            if (petition) return new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.LifeTab);
            if (CouncilRules.NeedsVote(sim) && CouncilRules.StagedCount(sim) > 0) return new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab);
            return new SheetRequest(TreasurySheet.Kind, 0);
        }

        /// <summary>The council hall's sheet: who sits in the chair, and you as Mayor or Founder.</summary>
        public static void HallRow(ViewContext ctx, SheetVm vm)
        {
            if (!On(ctx.Sim)) return;
            var s = ctx.Strings;
            bool out_ = ElectionRules.InOpposition(ctx.Sim);
            vm.Lines.Add(new LineVm(s.Get(out_ ? "mayor.you" : "mayor.chair"), Named(ctx), Why, 0) { Icon = "person_founder" });
        }

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool opp = ElectionRules.InOpposition(sim);
            var vm = new WhyVm { Title = s.Get(opp ? "why.mayor.titleFounder" : "why.mayor.title"), Value = Title(ctx) };
            vm.Rows.Add(new WhyRowVm(s.Get(opp ? "why.mayor.textFounder" : "why.mayor.text"), null));
            vm.Rows.Add(new WhyRowVm(s.Get("why.mayor.vote", "n", ctx.Fmt.Integer(ElectionRules.Def(sim).EverySeasons)), null));
            return vm;
        }
    }
}
