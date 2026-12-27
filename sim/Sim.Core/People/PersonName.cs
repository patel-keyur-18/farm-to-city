using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.People
{
    /// <summary>
    /// A person's name (spec 048): a first name and a family name, each an index into the content's lists. The name of somebody who has gone, on an old report say, may have no
    /// family name; the founder's household carries the one the player typed (<see cref="Farm.FounderState.FamilyName"/>).
    /// </summary>
    public readonly struct PersonName
    {
        /// <summary><see cref="Family"/>: none known, or the founder's.</summary>
        public const int NoFamily = -1, Founders = -2;

        /// <summary>The save schema that added family names (US-347).</summary>
        public const int Schema = 42;

        /// <summary>Index into <see cref="Definitions.PeopleDefs.Names"/>, or −1 for nobody.</summary>
        public int First { get; }

        /// <summary>Index into <see cref="Definitions.PeopleDefs.FamilyNames"/>, <see cref="NoFamily"/> or <see cref="Founders"/>.</summary>
        public int Family { get { return _family - 1; } }

        private readonly int _family; // one more than the index, so that a name nobody set has no family

        public PersonName(int first, int family = NoFamily)
        {
            First = first;
            _family = family + 1;
        }

        public PersonName With(int family) { return new PersonName(First, family); }

        /// <summary>Both in one number, for the Chronicle's lines; a first name alone is its own index, as the older lines hold it.</summary>
        public long Packed { get { return First + (Family == NoFamily ? 0L : (Family == Founders ? 1L : Family + 2L) << 20); } }

        public static PersonName Unpack(long packed)
        {
            long family = packed >> 20;
            return new PersonName((int)(packed & 0xFFFFF), family == 0 ? NoFamily : family == 1 ? Founders : (int)family - 2);
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteRef(ContentTable.Name, First);
            WriteFamily(h);
        }

        internal static PersonName ReadFrom(SaveReader r)
        {
            int first = r.ReadRef(ContentTable.Name);
            return new PersonName(first, ReadFamily(r));
        }

        /// <summary>The family name alone, for a record that has always written its first name another way; hashed once there is one.</summary>
        internal void WriteFamily(IStateWriter h)
        {
            if (h.Hashing ? Family != NoFamily : !(h is SaveWriter w && w.Schema < Schema)) h.WriteRef(ContentTable.FamilyName, Family);
        }

        internal static int ReadFamily(SaveReader r) { return r.Schema >= Schema ? r.ReadRef(ContentTable.FamilyName) : NoFamily; }
    }
}
