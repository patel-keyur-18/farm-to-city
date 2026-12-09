namespace Sim.View.Views
{
    public enum ToastKind { Milestone = 0, Codex = 1, Story = 2 }

    /// <summary>
    /// The three bottom toasts (a milestone, a Codex card, a citizen's story) share one place on the screen, so they show one at a time
    /// (US-299, F21.4): a toast shows only when no other toast is showing, and a kind goes after the kinds before it in <see cref="ToastKind"/>
    /// that still have something waiting.
    /// </summary>
    public static class ToastQueue
    {
        public static bool MayShow(ToastKind kind, bool milestoneShowing, bool codexShowing, bool storyShowing, int milestonesPending, int codexPending)
        {
            bool otherShowing = (kind != ToastKind.Milestone && milestoneShowing) || (kind != ToastKind.Codex && codexShowing) || (kind != ToastKind.Story && storyShowing);
            if (otherShowing) return false;
            if (kind == ToastKind.Milestone) return true;
            if (milestonesPending > 0) return false;
            return kind == ToastKind.Codex || codexPending == 0;
        }
    }
}
