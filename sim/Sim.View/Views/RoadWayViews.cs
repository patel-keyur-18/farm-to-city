using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The six roads on screen (spec 039, US-306): names and, with the sheet, each road's condition, upkeep and renewal.</summary>
    public static class RoadWayViews
    {
        /// <summary>A road's name ("Village lane").</summary>
        public static string Name(ViewContext ctx, int road)
        {
            var def = RoadWayRules.Def(ctx.Sim);
            return def == null || road < 0 || road >= def.Roads.Count ? "" : ctx.Strings.Get(def.Roads[road].NameKey);
        }
    }
}
