using System;
using Sim.View.Views;
using UnityEngine.UIElements;

namespace Game.Presentation
{
    /// <summary>Pop-ups that open by themselves, one at a time and never over what the player is using (ADR 0315). A card the player asked for (an import's warning, "Sell the rest") opens at once, as before.</summary>
    public sealed partial class GameRoot
    {
        private readonly PopUpQueue _popUps = new PopUpQueue();
        private int _cardsDue; // cards asked for that open on the next UI tick

        private void StartPopUps() { _safeRoot.schedule.Execute(ShowPopUp).Every(250); }

        /// <summary>Something is open, or about to be: nothing opens by itself until it is put away.</summary>
        private bool PopUpBusy
        {
            get
            {
                return _letterOpen || _celebrating || _naming || _matching || _cardsDue > 0 || _placeBar != null || _overlay != OverlayKind.None || _overlayUi.ChooserOpen
                    || _sheet.OnScreen || _sheet.OverlayOpen || _sheet.WhyOpen;
            }
        }

        private void ShowPopUp()
        {
            if (_popUps.Count == 0 || Sim == null || PopUpBusy) return;
            _popUps.ShowNext();
        }

        /// <summary>A card that opens by itself: built when its turn comes, passed over if there is nothing left to answer.</summary>
        private void QueueCard(Func<CardVm> build, Action<string> onButton, PopUp kind = PopUp.Card)
        {
            _popUps.Add(kind, () =>
            {
                CardVm card = build();
                if (card != null) ShowCard(card, onButton);
                return card != null;
            });
        }

        /// <summary>A sheet that opens by itself (an event, an offer); <paramref name="stands"/> says whether it still has something to answer.</summary>
        private void QueueSheet(SheetRequest request, Func<bool> stands)
        {
            _popUps.Add(PopUp.Card, () =>
            {
                if (!stands()) return false;
                OpenSheet(request);
                return true;
            });
        }
    }
}
