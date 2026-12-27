using System.Collections.Generic;
using System.Globalization;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>What a petition says outside its own page (ADR 0336): the bell, the short message on the screen, the away card and the phone's note.</summary>
    public static class PetitionNotes
    {
        /// <summary>"a community hall", "clean water near": what a topic asks for.</summary>
        public static string Topic(ViewContext ctx, int topic) { return ctx.Strings.Get("chronicle.topic." + topic.ToString(CultureInfo.InvariantCulture)); }

        /// <summary>"Promise kept: a community hall. Approval +6."</summary>
        public static string Ended(ViewContext ctx, int topic, PetitionStatus how)
        {
            return ctx.Strings.Get("petition.note." + how, "topic", Topic(ctx, topic), "n", TownLifeSheet.Signed(ctx, TownLifeSheet.Points(ctx, how)));
        }

        /// <summary>The message for an event, or null when it says nothing (you declined it yourself, or a rival chair answers petitions).</summary>
        public static string Toast(ViewContext ctx, SimEvent e)
        {
            if (ElectionRules.InOpposition(ctx.Sim)) return null;
            if (e is PetitionDue d) return ctx.Strings.Plural(d.Promised ? "toast.promiseDue" : "toast.petitionDue", d.Days, "topic", Topic(ctx, d.Topic));
            return e is PetitionEnded x && x.Status != PetitionStatus.Declined ? Ended(ctx, x.Topic, x.Status) : null;
        }

        /// <summary>
        /// The bell: a petition waiting for an answer, a promise the coming close would break with the time left, and for a day how one ended. Under a rival chair none: they
        /// answer petitions.
        /// </summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Sim.Core.Simulation sim = ctx.Sim;
            if (!TownLifeRules.Known(sim) || ElectionRules.InOpposition(sim)) return;
            var s = ctx.Strings;
            PetitionDef d = PetitionRules.Def(sim);
            long left = sim.Clock.SecondsPerSeason - ctx.Now % sim.Clock.SecondsPerSeason;
            bool soon = left <= 2 * ClockDef.SecondsPerDay;
            string votes = ElectionRules.On(sim) ? s.Get("alert.petitionVotes") : "";
            foreach (TownPetition p in TownLifeRules.State(sim).Petitions)
            {
                ActionVm open = ActionVm.Open("petition:" + p.Id, s.Get("action.open"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.LifeTab));
                if (p.Protest) list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = s.Get("alert.protest", "text", TownLifeSheet.Text(ctx, p), "n", ctx.Fmt.Integer(ElectionRules.Def(sim).ProtestHappiness)), Action = open });
                else if (p.Status == PetitionStatus.Open)
                {
                    bool last = soon && PetitionRules.Lapsing(sim, p);
                    list.Add(new AlertVm
                    {
                        Level = last ? AlertLevel.Urgent : AlertLevel.Decision,
                        Text = last ? s.Get("alert.petitionLast", "time", ctx.Fmt.Duration(left), "n", ctx.Fmt.Integer(-d.Ignored), "votes", votes, "text", TownLifeSheet.Text(ctx, p)) : s.Get("alert.petition", "text", TownLifeSheet.Text(ctx, p)),
                        Action = open,
                    });
                }
                else if (PetitionRules.Lapsing(sim, p))
                    list.Add(new AlertVm
                    {
                        Level = soon ? AlertLevel.Urgent : AlertLevel.Decision,
                        Text = s.Get("alert.promiseDue", "time", ctx.Fmt.Duration(left), "topic", Topic(ctx, p.Topic), "n", ctx.Fmt.Integer(-d.Broken), "votes", votes),
                        Action = TownLifeSheet.Answer(ctx, p.Topic)?.Action ?? open, // the plot, where the thing is built or staffed
                    });
                else if (p.Ended && p.Status != PetitionStatus.Declined && ctx.Now - p.ClosedAt < ClockDef.SecondsPerDay)
                    list.Add(new AlertVm { Level = AlertLevel.Info, Text = Ended(ctx, p.Topic, p.Status), Action = open });
            }
        }
    }
}
