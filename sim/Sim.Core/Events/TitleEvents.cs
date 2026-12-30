namespace Sim.Core.Events
{
    /// <summary>The City has a title for a year (spec 053 §3.4). Again: it held the same one the year before. Got: what the year gave, in the goal's own unit.</summary>
    public sealed class TitleGiven : SimEvent
    {
        public string Title { get; }
        public bool Again { get; }
        public long Got { get; }

        public TitleGiven(long simTime, string title, bool again, long got) : base(simTime) { Title = title; Again = again; Got = got; }

        protected override string Describe() { return "TitleGiven(" + Title + "," + Again + "," + Got + ")"; }
    }

    /// <summary>A Winter with no goal reached: no title this year. Held: the one the City had, or null; and the nearest, with its per cent.</summary>
    public sealed class TitleLost : SimEvent
    {
        public string Held { get; }
        public string Nearest { get; }
        public int Percent { get; }

        public TitleLost(long simTime, string held, string nearest, int percent) : base(simTime) { Held = held; Nearest = nearest; Percent = percent; }

        protected override string Describe() { return "TitleLost(" + Held + "," + Nearest + "," + Percent + ")"; }
    }

    /// <summary>Several goals were reached: the title is yours to choose, until the next close.</summary>
    public sealed class TitleToChoose : SimEvent
    {
        public int Count { get; }

        public TitleToChoose(long simTime, int count) : base(simTime) { Count = count; }

        protected override string Describe() { return "TitleToChoose(" + Count + ")"; }
    }
}
