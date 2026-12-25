using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// Tenders on a council work's sheet and card (spec 041 §3.8, US-167, ADR 0253, Preview 35): <b>Who builds it</b> with your firm's three bids, the confirm card for a bid, and the toast that tells how it came out.
    /// Views: they read the state, and a card's preview never draws the outside bids.
    /// </summary>
    public static class TenderSheet
    {
        public const string Why = "tender";
        public const int Bid = 0, Estimate = 1, Disclosure = 2;

        /// <summary>
        /// The <em>Who builds it</em> rows of a work: the town's masons (the plain Build) when <paramref name="masonsRow"/>, then your firm's bids. Nothing without a construction firm, for a work no mason builds
        /// or in opposition. Returns true when the masons' row was drawn, so the sheet leaves out its own Build button.
        /// </summary>
        public static bool Rows(ViewContext ctx, SheetVm vm, string workId, bool masonsRow)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!ElectionRules.On(sim) || ElectionRules.InOpposition(sim) || TenderRules.KindOf(sim, workId) == null) return false;
            TenderOffer o = TenderRules.Offer(sim, workId);
            if (o.Why == FirmWhy.NoFirm || o.Why == FirmWhy.NotForCouncil) return false;
            ElectionDef d = ElectionRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("tender.header")));
            if (masonsRow)
            {
                var masons = new LineVm(s.Get(o.Gang ? "tender.gang" : "tender.masons"), null, Why, Estimate) { Icon = "coin", Note = s.Get("tender.masonsNote", "amount", ctx.Fmt.Coins(o.Estimate)) };
                masons.Action = ActionVm.Checked(ctx, "commission", s.Get("tender.build"), null, ActionKind.Primary, at => new CommissionWorks(at, workId));
                vm.Lines.Add(masons);
            }
            if (!o.Open)
            {
                vm.Lines.Add(new LineVm(s.Get("tender.cannot"), null, Why, Bid) { Icon = "coin", Note = Reason(ctx, o), NoteTone = Tone.Warn, Dim = true });
                return masonsRow;
            }
            for (int i = 0; i < o.Percents.Length; i++)
            {
                int pct = o.Percents[i];
                var line = new LineVm(s.Get("tender.bid", "pct", ctx.Fmt.Integer(pct)), null, Why, Bid * 100 + i) { Icon = "coin" };
                line.Note = s.Get("tender.bidNote", "price", ctx.Fmt.Coins(o.Prices[i]), "chance", ctx.Fmt.Integer(o.Chances[i]), "points", ctx.Fmt.Integer(d.TenderWinPoints));
                line.Action = ActionVm.Checked(ctx, "bid:" + pct, s.Get("tender.bidButton", "pct", ctx.Fmt.Integer(pct)), null, ActionKind.Secondary, at => new CommissionWorks(at, workId, 0, 0, false, 0, 0, pct));
                vm.Lines.Add(line);
            }
            vm.Lines.Add(new LineVm(s.Get("tender.note", "low", ctx.Fmt.Integer(d.OutsideLow), "high", ctx.Fmt.Integer(d.OutsideHigh)), null) { Banner = true });
            return masonsRow;
        }

        /// <summary>Why your firm cannot bid now, in words.</summary>
        internal static string Reason(ViewContext ctx, TenderOffer o)
        {
            var s = ctx.Strings;
            switch (o.Why)
            {
                case FirmWhy.Short: return s.Get("tender.why.short", "left", ctx.Fmt.Integer(o.PoolLeft), "days", ctx.Fmt.Integer(o.Days));
                case FirmWhy.NoForeman: return s.Get("tender.why.noForeman");
                default: return s.Get("tender.why.closed");
            }
        }

        // ---- a road's paving ----

        /// <summary>Your firm's bids on a road's paving (a petition: the council's share now, the district's part when it is sanctioned).</summary>
        public static void RoadRows(ViewContext ctx, SheetVm vm, int road, long cash, long share, long lanes)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!ElectionRules.On(sim) || ElectionRules.InOpposition(sim)) return;
            TenderOffer o = TenderRules.Offer(sim, RoadWayRules.Quote(sim, road));
            if (o.Why == FirmWhy.NoFirm || o.Why == FirmWhy.NotForCouncil) return;
            ElectionDef d = ElectionRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("tender.header")));
            if (!o.Open)
            {
                vm.Lines.Add(new LineVm(s.Get("tender.cannot"), null, Why, Bid) { Icon = "coin", Note = Reason(ctx, o), NoteTone = Tone.Warn, Dim = true });
                return;
            }
            for (int i = 0; i < o.Percents.Length; i++)
            {
                int pct = o.Percents[i];
                var line = new LineVm(s.Get("tender.bid", "pct", ctx.Fmt.Integer(pct)), null, Why, Bid * 100 + i) { Icon = "coin" };
                line.Note = s.Get("tender.roadNote", "price", ctx.Fmt.Coins(o.Prices[i]), "chance", ctx.Fmt.Integer(o.Chances[i]), "points", ctx.Fmt.Integer(d.TenderWinPoints));
                line.Action = ActionVm.Checked(ctx, "bidRoad:" + pct, s.Get("tender.bidButton", "pct", ctx.Fmt.Integer(pct)), null, ActionKind.Secondary, at => new PaveRoad(at, road, false, 0, pct));
                vm.Lines.Add(line);
            }
            vm.Lines.Add(new LineVm(s.Get("tender.roadBanner"), null) { Banner = true });
        }

        // ---- the town's books ----

        /// <summary>What the treasury paid your firm by tender this season (the one disclosed way town money reaches a business of yours), or 0.</summary>
        public static long PaidByTender(Simulation sim)
        {
            long sum = 0;
            if (!ElectionRules.On(sim)) return 0;
            foreach (Sim.Core.Finance.JournalEntry e in sim.State.Treasury.Ledger.Entries)
            {
                if (e.Period != sim.Period || e.Reference == null || !e.Reference.StartsWith("tender:", System.StringComparison.Ordinal)) continue;
                foreach (Sim.Core.Finance.Posting p in e.Postings) if (p.Account == Sim.Core.Finance.Account.Buildings && p.Amount > 0) sum += p.Amount;
            }
            return sum;
        }

        /// <summary>A row on the This-season tab: works built by your firm by tender, tagged <em>Related party</em>. Nothing when there were none.</summary>
        public static void BooksRow(ViewContext ctx, SheetVm vm)
        {
            long paid = PaidByTender(ctx.Sim);
            if (paid <= 0) return;
            var s = ctx.Strings;
            vm.Lines.Add(new LineVm(s.Get("tender.books"), ctx.Fmt.Coins(paid), Why, Disclosure) { Icon = "coin", Note = s.Get("tender.booksNote"), NoteTone = Tone.Warn });
        }

        // ---- the bid's card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks c)
        {
            var s = ctx.Strings;
            TenderOffer o = TenderRules.Offer(sim, c.WorkId);
            ElectionDef d = ElectionRules.Def(sim);
            long cash = sim.State.Treasury.Cash, ifLose = after.State.Treasury.Cash, materials = ConstructionRules.Quote(sim, TenderRules.KindOf(sim, c.WorkId).Id, BuildProject.Town, 1, false).Materials;
            int at = System.Array.IndexOf(o.Percents, c.Tender);
            long price = at >= 0 ? o.Prices[at] : o.Estimate;
            int work = ConflictRules.WorkPoints(sim, c.WorkId);
            vm.Title = s.Get("tender.cardTitle", "pct", ctx.Fmt.Integer(c.Tender), "work", PeopleWords.Mid(DebtSheet.Work(ctx, c.WorkId)));
            vm.Subtitle = s.Get("tender.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowEstimate"), ctx.Fmt.Coins(o.Estimate)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowBid", "pct", ctx.Fmt.Integer(c.Tender)), ctx.Fmt.Coins(price)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowIfWin"), ctx.Fmt.Coins(cash - materials - price)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowIfLose"), ctx.Fmt.Coins(ifLose)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("tender.rowChance"), s.Get("tender.rowChanceValue", "n", ctx.Fmt.Integer(at >= 0 ? o.Chances[at] : 0))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("conflict.cardRow"), work > 0 ? s.Get("tender.rowScoreWork", "work", ctx.Fmt.Integer(work), "n", ctx.Fmt.Integer(d.TenderWinPoints)) : s.Get("tender.rowScoreValue", "n", ctx.Fmt.Integer(d.TenderWinPoints)), total: true));
        }

        /// <summary>A work's name for a sentence: the road's paving, a utility, a building, else "the council's work".</summary>
        public static string WorkName(ViewContext ctx, string workId)
        {
            var s = ctx.Strings;
            if (workId.StartsWith("road_", System.StringComparison.Ordinal)) return s.Get("tender.road");
            return UtilityRules.OfWork(ctx.Sim, workId) >= 0 || s.Has("build.kind." + workId) ? DebtSheet.Work(ctx, workId) : s.Get("tender.work");
        }

        // ---- how it came out ----

        /// <summary>The toast after a tender is decided: a win or a loss, with the outside bids now shown.</summary>
        public static string Toast(ViewContext ctx, TenderDecided e)
        {
            var s = ctx.Strings;
            string work = PeopleWords.Mid(WorkName(ctx, e.WorkId));
            string high = ctx.Fmt.Integer(System.Math.Max(e.Outside1, e.Outside2)), low = ctx.Fmt.Integer(System.Math.Min(e.Outside1, e.Outside2));
            return e.Won
                ? s.Get("tender.toastWon", "work", work, "pct", ctx.Fmt.Integer(e.Percent), "price", ctx.Fmt.Coins(e.Price), "low", low, "high", high)
                : s.Get("tender.toastLost", "work", work, "pct", ctx.Fmt.Integer(e.Percent), "low", low, "high", high);
        }
    }

    /// <summary>
    /// The conflict score on screen (spec 041 §3.9, US-167, Preview 35): the Town life section, your share of a work's gain and what it adds on the work's sheet and card, the newspaper card of a scandal and the held grant.
    /// </summary>
    public static class ConflictSheet
    {
        public const string Why = "conflictScore", ShareWhy = "conflictShare", HeldWhy = "heldGrant", Kind = "Scandal";
        public const int Score = 0, Chance = 1, Scandals = 2, Held = 3;

        /// <summary>A work's index among the treasury's works (its <em>Why?</em> id), or -1.</summary>
        internal static int WorkIndex(Simulation sim, string workId)
        {
            var works = sim.Config.Game.Treasury.Works;
            for (int i = 0; i < works.Count; i++) if (works[i].Id == workId) return i;
            return -1;
        }

        public static string Band(ViewContext ctx, int chance)
        {
            return ctx.Strings.Get(chance == 0 ? "conflict.band.none" : chance < 20 ? "conflict.band.some" : "conflict.band.high", "n", ctx.Fmt.Integer(chance));
        }

        // ---- the Town life tab ----

        public static void Rows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!ElectionRules.On(sim)) return;
            var s = ctx.Strings;
            PoliticsState st = ElectionRules.State(sim);
            ElectionDef d = ElectionRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("conflict.header")));
            int chance = ConflictRules.Chance(sim);
            vm.Lines.Add(new LineVm(s.Get("conflict.score"), s.Get("conflict.scoreValue", "n", ctx.Fmt.Integer(st.Conflict), "band", Band(ctx, chance)), Why, Score) { Note = s.Get(ElectionRules.InOpposition(sim) ? "conflict.scoreOpposition" : "conflict.scoreNote", "fade", ctx.Fmt.Integer(d.Fade)) });
            vm.Lines.Add(new LineVm(s.Get("conflict.scandals"), ctx.Fmt.Integer(st.TermScandals), Why, Scandals)
                { Note = s.Get("conflict.scandalsNote", "n", ctx.Fmt.Integer(d.ScandalPoints)), Action = st.ScandalUnseen ? ActionVm.Open("news", s.Get("conflict.read"), new SheetRequest(Kind, 0)) : null });
            HeldRow(ctx, vm);
        }

        /// <summary>The grant an inquiry holds, or is about to hold, on the Town life tab and the This-season tab.</summary>
        public static void HeldRow(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            PoliticsState st = ElectionRules.State(sim);
            if (st == null || (st.HeldGrant <= 0 && !st.HoldNextGrant)) return;
            var s = ctx.Strings;
            TreasuryRules.GrantsNow(sim, out long untied, out long tied, out _);
            long amount = st.HoldNextGrant ? untied + tied + st.HeldGrant : st.HeldGrant;
            vm.Lines.Add(new LineVm(s.Get("conflict.held"), ctx.Fmt.Coins(amount), HeldWhy, 0) { Icon = "coin", Note = s.Get(st.HoldNextGrant ? "conflict.heldComing" : "conflict.heldPaid"), NoteTone = Tone.Warn });
        }

        // ---- a work's sheet and card ----

        /// <summary>Your share of what a work does for land and what it adds to your score; before you commission it. Nothing in opposition or before the Town.</summary>
        public static void ShareRows(ViewContext ctx, SheetVm vm, string workId)
        {
            Simulation sim = ctx.Sim;
            if (!ConflictRules.Counts(sim) || WorkIndex(sim, workId) < 0) return;
            AddShare(ctx, vm, workId, ConflictRules.Share(sim, workId), WorkIndex(sim, workId), HighwayRules.IsWork(sim, workId));
        }

        /// <summary>A road's share, as <see cref="RoadRows"/> reads it: your acres' gain with the paving standing (−1 when you have no say).</summary>
        internal static int RoadShare(Simulation sim, int road)
        {
            if (!ConflictRules.Counts(sim) || !LandValueRules.On(sim)) return -1;
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            RoadWayRules.SetPaved(copy, road, false);
            return ConflictRules.LandShare(sim, copy);
        }

        /// <summary>The same for a road's paving.</summary>
        public static void RoadRows(ViewContext ctx, SheetVm vm, int road)
        {
            Simulation sim = ctx.Sim;
            if (!ConflictRules.Counts(sim) || !LandValueRules.On(sim)) return;
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            RoadWayRules.SetPaved(copy, road, false);
            AddShare(ctx, vm, null, ConflictRules.LandShare(sim, copy), 1000 + road, false);
        }

        private static void AddShare(ViewContext ctx, SheetVm vm, string workId, int share, long whyId, bool junction)
        {
            var s = ctx.Strings;
            ElectionDef d = ElectionRules.Def(ctx.Sim);
            int points = share < 0 ? 0 : ConflictRules.PointsOf(ctx.Sim, share);
            vm.Lines.Add(LineVm.Header(s.Get("conflict.hdr")));
            if (share < 0)
            {
                vm.Lines.Add(new LineVm(s.Get("conflict.share"), s.Get("conflict.shareNone"), ShareWhy, whyId) { Note = s.Get("conflict.shareNoneNote") });
                return;
            }
            vm.Lines.Add(new LineVm(s.Get("conflict.share"), ctx.Fmt.Integer(share) + "%", ShareWhy, whyId) { Note = s.Get(junction ? "conflict.junctionNote" : "conflict.shareNote") });
            vm.Lines.Add(new LineVm(s.Get("conflict.adds"), "+" + ctx.Fmt.Integer(points), Why, Score)
            {
                Note = s.Get("conflict.addsNote", "high", ctx.Fmt.Integer(d.ShareHigh), "hp", ctx.Fmt.Integer(d.PointsHigh), "mid", ctx.Fmt.Integer(d.ShareMid), "mp", ctx.Fmt.Integer(d.PointsMid), "t", ctx.Fmt.Integer(d.TenderWinPoints)),
                NoteTone = points > 0 ? Tone.Warn : Tone.Plain,
            });
        }

        /// <summary>A row at the foot of a commission card when the work adds to your score, and the plain words about it.</summary>
        internal static void CardRow(ViewContext ctx, ConfirmCardVm vm, string workId)
        {
            CardPoints(ctx, vm, ConflictRules.WorkPoints(ctx.Sim, workId));
        }

        /// <summary>The same for any action that adds points (widening onto your own parcel, paving a road): what it adds, before you confirm (spec 041 §3.9).</summary>
        internal static void CardPoints(ViewContext ctx, ConfirmCardVm vm, int points)
        {
            if (points <= 0) return;
            vm.Rows.Add(new ConfirmRowVm(ctx.Strings.Get("conflict.cardRow"), "+" + ctx.Fmt.Integer(points)));
            vm.Warning = (vm.Warning == null ? "" : vm.Warning + " ") + ctx.Strings.Get("conflict.cardWarn");
        }

        // ---- the newspaper ----

        /// <summary>The newspaper card of a scandal: what it costs, in plain words, and one button.</summary>
        public static SheetVm Scandal(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("scandal.title") };
            PoliticsState st = ElectionRules.State(sim);
            if (st == null || !st.ScandalUnseen) { vm.Subtitle = s.Get("scandal.none"); return vm; }
            ElectionDef d = ElectionRules.Def(sim);
            vm.Subtitle = s.Get("scandal.sub", "season", FieldSheets.SeasonName(ctx, sim.Period));
            vm.Lines.Add(new LineVm(s.Get("scandal.headline"), null) { Banner = true, NoteTone = Tone.Warn });
            vm.Lines.Add(new LineVm(s.Get("scandal.body", "score", ctx.Fmt.Integer(st.ScandalScore)), null));
            TownLifeState life = TownLifeRules.State(sim);
            if (life != null && life.Read) vm.Lines.Add(new LineVm(s.Get("scandal.approval"), s.Get("scandal.approvalValue", "n", ctx.Fmt.Integer(d.ScandalApproval), "now", ctx.Fmt.Integer(life.Approval.RoundToLong())), Why, Scandals));
            vm.Lines.Add(new LineVm(s.Get("scandal.card"), "−" + ctx.Fmt.Integer(d.ScandalPoints), Why, Scandals));
            vm.Lines.Add(new LineVm(s.Get("scandal.score"), s.Get("scandal.scoreValue", "from", ctx.Fmt.Integer(st.ScandalScore), "to", ctx.Fmt.Integer(st.ScandalScore / 2)), Why, Score));
            if (st.ScandalInquiry)
            {
                TreasuryRules.GrantsNow(sim, out long untied, out long tied, out _);
                vm.Lines.Add(new LineVm(s.Get("scandal.inquiry"), s.Get("scandal.inquiryValue", "amount", ctx.Fmt.Coins(untied + tied)), HeldWhy, 0) { NoteTone = Tone.Warn });
            }
            vm.Actions.Add(ActionVm.Checked(ctx, "see", s.Get("scandal.understood"), null, ActionKind.Primary, at => new SeeScandal(at)));
            return vm;
        }
    }

    public static partial class WhyView
    {
        /// <summary>The score's <em>Why?</em>: what built it, the fade, and the chance and effects of a scandal.</summary>
        private static WhyVm ConflictScoreWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ElectionDef d = ElectionRules.Def(sim);
            PoliticsState st = ElectionRules.State(sim);
            var vm = New(ctx, "why.conflictScore.title", ctx.Fmt.Integer(st.Conflict));
            Row(vm, ctx, "why.conflictScore.adds", ctx.Strings.Get("why.conflictScore.addsValue", "high", ctx.Fmt.Integer(d.PointsHigh), "hs", ctx.Fmt.Integer(d.ShareHigh), "mid", ctx.Fmt.Integer(d.PointsMid), "ms", ctx.Fmt.Integer(d.ShareMid), "widen", ctx.Fmt.Integer(d.WidenPoints), "tender", ctx.Fmt.Integer(d.TenderWinPoints)));
            Row(vm, ctx, "why.conflictScore.fade", ctx.Fmt.Integer(d.Fade));
            Row(vm, ctx, "why.conflictScore.chance", ctx.Fmt.Integer(ConflictRules.Chance(sim)), "bar", ctx.Fmt.Integer(d.Threshold));
            Row(vm, ctx, "why.conflictScore.scandals", ctx.Fmt.Integer(st.TermScandals), "n", ctx.Fmt.Integer(d.ScandalPoints));
            Text(vm, ctx, "why.conflictScore.text", "bar", ctx.Fmt.Integer(d.Threshold), "approval", ctx.Fmt.Integer(d.ScandalApproval), "card", ctx.Fmt.Integer(d.ScandalPoints), "inquiry", ctx.Fmt.Integer(d.InquiryAbove));
            return vm;
        }

        /// <summary>A work's share <em>Why?</em>: how it was read, and the points it earns.</summary>
        private static WhyVm ConflictShareWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            ElectionDef d = ElectionRules.Def(sim);
            string work = id >= 1000 ? null : sim.Config.Game.Treasury.Works[(int)id].Id;
            int share = work != null ? ConflictRules.Share(sim, work) : ConflictSheet.RoadShare(sim, (int)id - 1000); // a road's is read as its row does
            var vm = New(ctx, "why.conflictShare.title", share < 0 ? ctx.Strings.Get("conflict.shareNone") : ctx.Fmt.Integer(share) + "%");
            if (work != null && HighwayRules.IsWork(sim, work)) Text(vm, ctx, "why.conflictShare.junction");
            else if (share < 0) Text(vm, ctx, "why.conflictShare.none");
            else Text(vm, ctx, "why.conflictShare.text");
            Row(vm, ctx, "why.conflictShare.points", ctx.Strings.Get("why.conflictShare.pointsValue", "high", ctx.Fmt.Integer(d.PointsHigh), "hs", ctx.Fmt.Integer(d.ShareHigh), "mid", ctx.Fmt.Integer(d.PointsMid), "ms", ctx.Fmt.Integer(d.ShareMid)));
            return vm;
        }

        /// <summary>The held grant's <em>Why?</em>.</summary>
        private static WhyVm HeldGrantWhy(ViewContext ctx, long id)
        {
            PoliticsState st = ElectionRules.State(ctx.Sim);
            var vm = New(ctx, "why.held.title", ctx.Fmt.Coins(st.HeldGrant));
            Text(vm, ctx, "why.held.text");
            return vm;
        }

        /// <summary>A bid row's <em>Why?</em>: the estimate, the menu and the draw.</summary>
        private static WhyVm TenderWhy(ViewContext ctx, long id)
        {
            ElectionDef d = ElectionRules.Def(ctx.Sim);
            if (id == TenderSheet.Disclosure)
            {
                var books = New(ctx, "why.tender.books.title", ctx.Fmt.Coins(TenderSheet.PaidByTender(ctx.Sim)));
                Text(books, ctx, "why.tender.books.text");
                return books;
            }
            var vm = New(ctx, "why.tender.title", "");
            Text(vm, ctx, "why.tender.text", "low", ctx.Fmt.Integer(d.OutsideLow), "high", ctx.Fmt.Integer(d.OutsideHigh), "step", ctx.Fmt.Integer(d.OutsideStep), "points", ctx.Fmt.Integer(d.TenderWinPoints));
            return vm;
        }
    }
}
