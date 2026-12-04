namespace Sim.View.Views
{
    /// <summary>
    /// Which pictures sit on a paper plate in a list (spec 033 §3.7, gap 1): a map picture (a building, stall, machine, place, crop or
    /// tree) does, so its pale walls and half-built frames don't fade into the cream; an icon, a portrait or a star was rendered for the
    /// UI and stays bare.
    /// </summary>
    public static class ListPictures
    {
        public static bool Plated(string spriteName)
        {
            return !string.IsNullOrEmpty(spriteName) && !spriteName.StartsWith("icon_", System.StringComparison.Ordinal)
                && !spriteName.StartsWith("portrait_", System.StringComparison.Ordinal);
        }
    }
}
