using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>
    /// What one business has paid to have its goods moved (spec 039 §3.4, US-161): this season's and last season's kilograms carried (grams), what they cost it and what it saved by
    /// using your own truck instead of hiring a lorry. Made with the first haulage; save schema 34, hashed once a business has one.
    /// </summary>
    public sealed class HaulState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 34;

        /// <summary>This season's grams carried, the coins paid for it (hired lorries or your truck) and the coins saved against the hired rate.</summary>
        public long Grams { get; internal set; }
        public long Paid { get; internal set; }
        public long Saved { get; internal set; }

        /// <summary>Last season's, for the sheet's comparison.</summary>
        public long LastGrams { get; internal set; }
        public long LastPaid { get; internal set; }
        public long LastSaved { get; internal set; }

        internal HaulState Clone() { return (HaulState)MemberwiseClone(); }

        /// <summary>At each close: the season is kept and a new one starts.</summary>
        internal void Close()
        {
            LastGrams = Grams; LastPaid = Paid; LastSaved = Saved;
            Grams = Paid = Saved = 0;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Grams); h.WriteLong(Paid); h.WriteLong(Saved);
            h.WriteLong(LastGrams); h.WriteLong(LastPaid); h.WriteLong(LastSaved);
        }

        internal static HaulState ReadFrom(SaveReader r)
        {
            return new HaulState { Grams = r.ReadLong(), Paid = r.ReadLong(), Saved = r.ReadLong(), LastGrams = r.ReadLong(), LastPaid = r.ReadLong(), LastSaved = r.ReadLong() };
        }
    }
}
