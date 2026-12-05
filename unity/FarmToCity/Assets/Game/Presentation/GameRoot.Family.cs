using Sim.Core.Commands;
using Sim.Core.People;
using Sim.View.Views;

namespace Game.Presentation
{
    /// <summary>
    /// The founder's family (spec 035, US-292): Dadi's page about the match, then its card (the bride's name, <b>Hold the wedding</b>,
    /// <b>Not yet</b>). The page is due while <see cref="FamilyRules.MatchDue"/>; either answer ends it until the next match.
    /// </summary>
    public sealed partial class GameRoot
    {
        /// <summary>The match's page or card is up: the letter waits.</summary>
        private bool _matching;

        private void MaybeMatchLetter()
        {
            if (_matching || Guide.FirstSessionActive(Sim) || !FamilyRules.MatchDue(Sim)) return;
            LetterVm vm = FamilyView.MatchLetter(_ctx);
            _letterOpen = _matching = true;
            UpdateNudge();
            _sheet.Letter(vm, button =>
            {
                _letterOpen = false;
                UpdateNudge();
                AskMatch();
            });
        }

        /// <summary>A newborn's naming card (§3.7): one button; the name in the box is kept. The next unnamed child's card follows.</summary>
        private void AskChildName()
        {
            Citizen child = FamilyRules.Unnamed(Sim);
            if (child == null) return;
            _matching = true;
            _safeRoot.schedule.Execute(() => _sheet.NameCard(NamingCard.Child(_ctx, child), vm => NamingCard.Check(_ctx, vm), (field, roll) => NamingCard.Suggest(_ctx, field, roll), vm =>
            {
                _matching = false;
                Run(new[] { NamingCard.Command(vm, Sim.State.Clock.SimTime) });
                SaveNow();
                Refresh(false);
                _safeRoot.schedule.Execute(MaybeOpenLetter);
            }, null));
        }

        /// <summary>A grown child's match (§3.6): Hold the wedding, or Not yet (it lapses). The next card follows.</summary>
        private void AskChildMatch()
        {
            Citizen child = FamilyRules.PendingMatch(Sim);
            if (child == null) return;
            _matching = true;
            void Done(Command c)
            {
                _matching = false;
                Run(new[] { c });
                SaveNow();
                Refresh(false);
                _safeRoot.schedule.Execute(MaybeOpenLetter);
            }
            _safeRoot.schedule.Execute(() => _sheet.NameCard(NamingCard.ChildMatch(_ctx, child), vm => NamingCard.Check(_ctx, vm), (field, roll) => "",
                vm => Done(NamingCard.Command(vm, Sim.State.Clock.SimTime)), () => Done(new AnswerMatch(Sim.State.Clock.SimTime, child.Id, false))));
        }

        /// <summary>The match card, from Dadi's page or *Find a match*: Not yet is sent only while the match is due (§3.2), else it just closes.</summary>
        private void AskMatch()
        {
            _matching = true;
            _safeRoot.schedule.Execute(() => _sheet.NameCard(NamingCard.Match(_ctx), vm => NamingCard.Check(_ctx, vm), (field, roll) => NamingCard.Suggest(_ctx, field, roll), vm =>
            {
                _matching = false;
                Run(new[] { NamingCard.Command(vm, Sim.State.Clock.SimTime) });
                SaveNow();
                Refresh(false);
            }, () =>
            {
                _matching = false;
                if (FamilyRules.MatchDue(Sim)) Run(new Command[] { new NotYet(Sim.State.Clock.SimTime) });
                Refresh(false);
            }));
        }
    }
}
