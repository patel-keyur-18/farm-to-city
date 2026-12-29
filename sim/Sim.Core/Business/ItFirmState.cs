using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>The IT firm's desks and this season's work (spec 051 §3.5, US-355). Your graduates at its desks are its crew's members; hashed once a firm exists (schema 46).</summary>
    public sealed class ItFirmState
    {
        /// <summary>Desks set to projects this season, and from the next close; the rest do steady work.</summary>
        public int Projects { get; internal set; }
        public int NextProjects { get; internal set; }

        /// <summary>People from other cities at its desks this season, and whether the empty desks are offered to them at the next close.</summary>
        public int Outsiders { get; internal set; }
        public bool Bring { get; internal set; } = true;

        /// <summary>The last season whose client roll was made, and whether this season's client walked away.</summary>
        public long RolledSeason { get; internal set; } = -1;
        public bool Left { get; internal set; }

        /// <summary>Desk-hours worked this season on each kind of work, by the head's output; the hours people sat there (its power) and its opening hours (the plot's rent).</summary>
        public Fixed SteadyHours { get; internal set; }
        public Fixed ProjectHours { get; internal set; }
        public long PowerHours { get; internal set; }
        public long PlotHours { get; internal set; }

        /// <summary>It stood without power in its last opening hour.</summary>
        public bool Idle { get; internal set; }

        internal ItFirmState Clone() { return (ItFirmState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Projects); h.WriteInt(NextProjects); h.WriteInt(Outsiders); h.WriteBool(Bring); h.WriteLong(RolledSeason); h.WriteBool(Left);
            h.WriteFixed(SteadyHours); h.WriteFixed(ProjectHours); h.WriteLong(PowerHours); h.WriteLong(PlotHours); h.WriteBool(Idle);
        }

        internal static ItFirmState ReadFrom(SaveReader r)
        {
            return new ItFirmState
            {
                Projects = r.ReadInt(), NextProjects = r.ReadInt(), Outsiders = r.ReadInt(), Bring = r.ReadBool(), RolledSeason = r.ReadLong(), Left = r.ReadBool(),
                SteadyHours = r.ReadFixed(), ProjectHours = r.ReadFixed(), PowerHours = r.ReadLong(), PlotHours = r.ReadLong(), Idle = r.ReadBool(),
            };
        }
    }
}
