using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Town;

namespace Sim.Core.Commands
{
    /// <summary>
    /// Your gift of the council's share of the secondary school (spec 036 §3.6, ADR 0262), in place of the treasury's: from cash, a gift to the village (outside farm profit).
    /// The district builds the school in <c>buildHours</c>.
    /// </summary>
    public sealed class GiftSecondarySchool : TimedCommand
    {
        public GiftSecondarySchool(long at) : base(at) { }

        protected override CommandResult ApplyAt(Simulation sim)
        {
            RejectReason r = SecondarySchoolRules.CanCommission(sim);
            if (r != RejectReason.None) return CommandResult.Reject(r);
            long share = SecondarySchoolRules.Share(sim);
            if (!sim.State.Ledger.CanAfford(share)) return CommandResult.Reject(RejectReason.InsufficientFunds);
            long t = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(t, sim.Period, "ledger.giftSecondarySchool", "secondary", new Posting(Account.GiftsToVillage, share), new Posting(Account.Cash, -share));
            SecondarySchoolRules.OnCommissioned(sim, share, true);
            return CommandResult.Ok;
        }
    }
}
