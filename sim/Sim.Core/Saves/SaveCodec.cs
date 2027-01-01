using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Sim.Core.Commands;
using Sim.Core.Maths;

namespace Sim.Core.Saves
{
    public enum SaveError
    {
        None = 0,

        /// <summary>A checksum mismatch, a short or overlong file, or bytes that don't parse.</summary>
        CorruptSave,

        /// <summary>Written by a build with a newer schema than this one knows.</summary>
        SaveFromNewerVersion,

        /// <summary>Older than <c>minSchema</c> (3, frozen from the release candidate, ADR 0047): refused and kept (ADR 0041).</summary>
        SaveTooOld,

        /// <summary>The save names a content id (or a content section) this build's content lacks; a migration must map it.</summary>
        UnknownContentId,
    }

    /// <summary>The save header: readable without decompressing (the import list shows it; spec 007 §3.4).</summary>
    public sealed class SaveHeader
    {
        public int FormatVersion { get; internal set; }
        public int Schema { get; internal set; }
        public string SimVersion { get; internal set; }

        /// <summary>FNV-1a of the content files the save was written with: a save's log replays only on matching content.</summary>
        public ulong ContentFingerprint { get; internal set; }
        public long SavedAtWallUtc { get; internal set; }
        public long SimTime { get; internal set; }

        /// <summary>Money (1/100 coin), or 0 in a sim without a ledger.</summary>
        public long Cash { get; internal set; }
    }

    public sealed class LoadResult
    {
        public SaveError Error { get; internal set; }

        /// <summary>What went wrong, for the developer and bug reports (never shown raw to the player).</summary>
        public string Detail { get; internal set; }
        public SaveHeader Header { get; internal set; }
        public GameState State { get; internal set; }
        public bool Ok { get { return Error == SaveError.None; } }

        /// <summary>The save held the Phase 1 8 × 6 map and was moved into the 16 × 12 map (spec 010 §3.4): reset the camera.</summary>
        public bool MigratedMap { get; internal set; }

        /// <summary>Set when the farm lane took the save's parcel <c>s5</c>, for the one-time notice; else null.</summary>
        public RoadTake RoadTake { get; internal set; }
    }

    /// <summary>Thrown while reading when the save names content the running build doesn't have.</summary>
    public sealed class SaveContentException : Exception
    {
        public SaveContentException(string message) : base(message) { }
    }

    /// <summary>
    /// The save file (spec 007 §3.1): a header, then a gzip payload holding the content id tables, the state (written through
    /// each class's <c>WriteTo</c>, the same path as the hash), the replay base and the command log. A checksum (FNV-1a 64)
    /// covers the header and the compressed payload, so any damaged byte fails the load instead of loading a wrong town.
    /// </summary>
    public static class SaveCodec
    {
        public const int FormatVersion = 1;

        /// <summary>
        /// Raised whenever the state's fields change (spec 007 §3.1). From schema 3 on <c>minSchema</c> stays 3: a new schema ships a
        /// migration step in the readers (branch on <see cref="SaveReader.Schema"/>) and a frozen fixture save (ADR 0047 §3, AC-14).
        /// </summary>
        public const int FarmlandSchema = 39;

        public const int OperatorSchema = 40;
        /// <summary>The schema with a big building's houses taken down, on its build (spec 047 §3.3).</summary>
        public const int BigBuildingSchema = 43;
        /// <summary>The schema with the college and its students (spec 049).</summary>
        public const int CitySchema = 44;
        /// <summary>The schema with cotton, the textile mill's cleaning plant and the mall (specs 050 and 051).</summary>
        public const int CottonSchema = 45;
        /// <summary>The schema with the IT firm (spec 051 §3.5), and the rest of Sprint 57's.</summary>
        public const int ItFirmSchema = 46;
        /// <summary>The schema with the share market (spec 053), and the rest of Sprint 58's.</summary>
        public const int SharesSchema = 47;
        /// <summary>The schema with what a manager's day was at a season's start and end, for the report (spec 028 §3.2, ADR 0378).</summary>
        public const int ManagerDaySchema = 48;

        /// <summary>Two small shops on an acre and more workers (ADR 0387).</summary>
        public const int SmallShopsSchema = 49;
        public const int SchemaVersion = SmallShopsSchema; // 49: a small shop's place beside another on your acre, and the helpers of a shop or kitchen (ADR 0387); 48: a manager sets every daily choice (ADR 0378) and the report compares the season's start with its end; 47: Sprint 58 (spec 053): the share market, what you hold and a report's shares (US-357); 46: Sprint 57 (spec 051 §3.5): the IT firm's desks, outsiders and client roll (US-355); spec 052: what was made of the goods other cities want, their trust and the season contracts (US-356); 45: Sprint 56 (specs 050 and 051): the textile mill's cleaning plant and a business's second acre (US-353), the mall, its tenants and who asks, and the shops of the mall among the town's (US-354); cotton (US-352): a new crop and its goods change what is drawn, so an older town's history can't replay and it becomes its own replay base (as 13); 44: Sprint 55 (spec 049): the college, the hospital, their repairs and a citizen's course (US-348, US-349, US-351), the City's goals (US-338), account 4110; 43: Sprint 54 (spec 047): a big building's houses taken down and used again (US-345), each public building's enlarging (US-346); spec 049: the solar park, the power used and its repair (US-350), a business's evening light (US-362), account 4659; 42: spec 047 (US-344): the residents a Town's day of growth goes by; spec 048 (US-347): everyone's family name, the founder's as he typed it; 41: specs 045 and 046 (US-341, US-342): a family's water and electricity set aside, each town building's repair clock, accounts 4641, 4642 and 5982; 40: Sprint 49 (spec 044, US-326; spec 043 §3.8, US-329; spec 042 §3.5, US-330): who works the plough and the tractor, the tailor's and carpenter's counts, a family's furniture wish and the pieces ordered, account 4658 (sorted waste); 39: Sprint 48 (spec 037, US-325): the stall's evening round, the milk round, each field's takings less seed and fertiliser; 38: Sprint 47 (spec 038 §3.6, ADR 0276): steel in a build, the trader's steel today and the hardware store; 37: Sprint 46 (specs 036 and 043, US-313, US-104, US-314, US-315): the secondary school and a citizen's years at it, the Town gate, the police and fire stations, the river and the treatment and sewage builds; 36: Sprint 45 (specs 041 and 042, US-167, US-311, US-162, US-312): the conflict score, the scandals this term, a held grant, an unseen scandal, the firm's council contracts, a road's tender, a hostile council's staged budget changes and a petition's protest, the food plant (its lines, own crop, day and idle flag), the sixth policy (the pollution limits) and account 5850 (compliance); 35: Sprint 44 (specs 040 and 041, US-309, US-163, US-164, US-310): the highway junction's progress, later the poll, the chair and the rival, your town bonds' lots, the tax rates and jobs each close kept; 34: Sprint 43 (specs 039 and 040, US-161, US-307, US-166, US-308): what a business has paid to have its goods carried, the truck company's trucks, rate and the day's kilos, the bus company's buses, roads and fare, the town's debts, bond reserve and rating, the market fee in force and pending, and the fee a shop has held for the town; 33: Sprint 42 (spec 039, US-306): the six roads' state (condition, renewal clock, a step held while away, a petition's or repair's job) and a build's road; 32: Sprint 42 (spec 038, US-305): the construction firm's pool and season, and whether a build was the firm's; 31: Sprint 42 (specs 038 and 039): Rice (a shop's or kitchen's old rice becomes it); 30: Sprint 41 (specs 036 and 037): each parcel's place in the town plan and its estate lease; 29: Sprint 40 (spec 036 §3.1, ADR 0229): the 32 × 24 map: the Town ring's 336 tiles and 62 parcels follow the 24 × 18 map's ids (an older save's land is padded from content, locked until the Town); 28: Sprint 37 (spec 035, ADR 0213): the founder's family (his wife, the wish for a child, the last birth, the match's return; a citizen's given name, agelessness, family work and match; the founder's household); 27: Sprint 36 (spec 034, US-290, ADR 0210): the founder's home step and when the step being built is ready; 26: Sprint 36 (spec 034, ADR 0207): the founder's and the town's names and their one paid rename each; 25: Sprint 28 (spec 030, ADR 0172, 0175): a business's supply (Manual or Automatic, the caps, today's grams from you and bought, the days bought for the stall order); 24: Sprint 26 (specs 029 and 028, ADR 0165, 0166): the town's Chronicle (its lines, the once-only kinds written, each crop's season and best), later the Almanac, the stories, supervisors and HR events' deadlines, the shops' marketing and khata; 23: Sprint 25 (spec 028, ADR 0155): invoices between businesses (a trade payable, the open invoices and the terms), later growth fields; 22: Sprint 24 (specs 026 and 027, ADR 0127, 0141): town life (approval, the five reputation scores, crime, inequality, petitions, festivals), events, insurance and forward contracts; 21: Sprint 23 (spec 025, ADR 0125): the 24 × 18 map: the ring's 240 tiles and 43 parcels follow the 16 × 12 map's ids (an older save's land is padded from content, locked until the Township), built lane sections; 20: Sprint 22 (specs 023 and 024, ADRs 0116, 0120–0123): the Township's road, clinic, doctor, gate, old-village cohort and civic posts; land values, zones, slow sales, leases and builders' homes on parcels and buildings; the turned-away counter; account 4210 (rent from leased land); 19: Sprint 21 (spec 021, spec 022, ADR 0108, 0109): the town treasury's own ledger, budget, conditions, works and reports, and the Township era; 18: Sprint 20 (spec 014 §3.14, ADR 0107 §8, ADR 0110): each household's lease (start, rent, the answer to its renewal, goodwill) and the season it settled, so rent is a fixed lease and a settled family is patient; 17: Sprint 18 (ADR 0105): a field crop part-harvested keeps the grams already taken; 16: Sprint 18 (spec 019, ADR 0101): each season's report keeps its cash flow rows, Your people and the savings deposit in net worth; the ledger keeps 8 seasons (US-137); 15: Sprint 17 (spec 018, spec 017; ADR 0095): the school, pupils' years and the adult class (US-131, US-132); newcomers and the rivals' price cuts, each shop's season at its price (US-122); a literate adult's outside pay and the shops change, so an older history can't replay; 14: Sprint 16 (spec 013, spec 017; ADR 0076, 0087): your godown in the mandi town, rented warehouse space and letting (US-130); 13: the crop ladder: no new field, but new crops change which orders are drawn, so an older town's history can't replay and it becomes its own replay base (spec 020 §3.10, ADR 0084); 12: the sales record and the seasons' first entries (spec 019 §3.9, ADR 0083); 11: a business's day's mix (spec 016 §3.9c, ADR 0076), the hiring board's posts, workers, references, reputation, a crafting skill, tiredness, long days, courses, HR events and their records (spec 015); 10: housing in kind on a hand (spec 014 §3.6); 9: citizens and households, the Village content table (spec 014); 8: the inherited cattle acre (ADR 0064); 7: cattle, the shed and the livestock accounts (spec 012); 6: the trader's truck, daily prices and supermarket orders (spec 011); 5: the 16 × 12 village map, tile ids remapped (spec 010, ADR 0052); 4: labourers hired for a crop, a neighbour's tile and until (ADR 0048); 3: the guidance and era state (spec 009, ADR 0045); 2: the weather run's start (ADR 0043); below 3 refused and kept (ADR 0041 §2)

        public const int DefaultMaxLogEntries = 100_000;

        private static readonly byte[] Magic = { (byte)'F', (byte)'T', (byte)'C', (byte)'1' };

        /// <summary>
        /// The save bytes of <paramref name="state"/>. When the command log has reached <paramref name="maxLogEntries"/>, the
        /// current state becomes the replay base and the log restarts first (spec 007 §3.2): history only, the town is untouched.
        /// <paramref name="schema"/> is for tests of newer saves.
        /// </summary>
        public static byte[] Write(GameState state, SimConfig config, long savedAtWallUtc, ulong contentFingerprint = 0,
            int maxLogEntries = DefaultMaxLogEntries, int schema = SchemaVersion)
        {
            if (state.CommandLog.Entries.Count >= maxLogEntries)
                state.CommandLog.Checkpoint(Encode(state, config, savedAtWallUtc, contentFingerprint, schema, false));
            return Encode(state, config, savedAtWallUtc, contentFingerprint, schema, true);
        }

        public static LoadResult Read(byte[] bytes, SimConfig config, int minSchema = 1)
        {
            var result = new LoadResult();
            int payloadAt;
            try
            {
                result.Header = ParseHeader(bytes, out payloadAt);
            }
            catch (Exception e) when (e is SaveFormatException || e is EndOfStreamException || e is ArgumentException || e is DecoderFallbackException)
            {
                return Fail(result, SaveError.CorruptSave, e.Message);
            }
            if (result.Header.Schema > SchemaVersion) return Fail(result, SaveError.SaveFromNewerVersion, "schema " + result.Header.Schema);
            if (result.Header.Schema < minSchema) return Fail(result, SaveError.SaveTooOld, "schema " + result.Header.Schema);

            try
            {
                using (var payload = new MemoryStream())
                {
                    using (var gz = new GZipStream(new MemoryStream(bytes, payloadAt, bytes.Length - payloadAt), CompressionMode.Decompress))
                        gz.CopyTo(payload);
                    payload.Position = 0;
                    SaveReader r = ReadTables(payload, result.Header.Schema, config);
                    GameState state = GameState.ReadFrom(r, config);
                    state.CommandLog.Base = r.ReadBytes();
                    int n = r.ReadCount();
                    for (int i = 0; i < n; i++)
                    {
                        long t = r.ReadLong();
                        state.CommandLog.Add(t, CommandCodec.Read(r));
                    }
                    if (payload.Position != payload.Length) throw new SaveFormatException("bytes after the command log");
                    if (r.OldMap)
                    {
                        result.MigratedMap = true;
                        result.RoadTake = MapMigration.TakeFarmLane(Simulation.FromState(config, state));
                    }
                    bool cattleAcre = result.Header.Schema < CattleAcreMigration.Schema && CattleAcreMigration.Apply(Simulation.FromState(config, state));
                    bool citizens = result.Header.Schema < 9 && People.CitizenRules.Migrate(Simulation.FromState(config, state)); // spec 014 §3.11
                    bool workers = result.Header.Schema < 11 && People.HiringRules.Migrate(Simulation.FromState(config, state)); // spec 015 AC-10
                    // Leases (US-240): a tenant's lease starts at the migration at its present rent; an old history would replay into other rents.
                    bool leases = result.Header.Schema < 18 && state.Citizens != null && People.LeaseRules.Migrate(Simulation.FromState(config, state));
                    // Spec 044 §3.8: an older town's plough and tractor work on unnamed to the season's end; its history had no operators.
                    bool machines = result.Header.Schema < OperatorSchema && Equipment.OperatorRules.Migrate(state, config);
                    bool sales = result.Header.Schema < 12 && state.Finance != null;
                    if (sales) Finance.FinanceSystem.MigrateSeasons(Simulation.FromState(config, state)); // spec 019 AC-16
                    // Spec 038 §3.2: the food a shop sells or cooks is Rice now; what it stocked as rice was that. An older history would replay differently.
                    bool milled = result.Header.Schema < 31 && Business.BusinessRules.RenameRice(state, config); // on the state alone: a Simulation would mend the town
                    // Specs 045 and 046: a town with a treasury now has bills and repairs (their clocks start at its next hour); its history had neither, so it can't replay.
                    bool repairs = result.Header.Schema < Town.RepairState.Schema && state.Treasury != null && state.Treasury.Opened;
                    // Spec 048 §3.5: everyone gets a family name; the draws of an older history gave other names, so it can't replay. After every step above that hires or moves people.
                    bool names = result.Header.Schema < People.PersonName.Schema && People.NameRules.NameEveryone(Simulation.Unmended(config, state));
                    if (names) People.NameRules.NameTheChronicle(Simulation.Unmended(config, state));
                    // ADR 0378: a manager sets more than an older history's did, so it would replay into other days.
                    bool managed = result.Header.Schema >= Town.TownshipState.GrowthSchema && result.Header.Schema < ManagerDaySchema && config.Game?.Managers != null && state.People != null && state.Businesses != null;
                    // ADR 0387: a shop puts out what its workers can serve and a road brings custom, so an older history with a shop would replay into other sales.
                    bool shops = result.Header.Schema >= 15 && result.Header.Schema < SmallShopsSchema && state.Shops != null && state.Businesses != null && state.Businesses.Businesses.Count > 0;
                    // The old history can't replay on the new map or under the truck's rules: the migrated town becomes the
                    // replay base (spec 007 AC-6). Cattle's places change where compost is kept, so a schema-6 history does too (spec 012),
                    // and the cattle acre changes the map (ADR 0064). Citizens' draws would differ from an old history's hires (spec 014).
                    // An old history would replay its sales into a record the save didn't have (spec 019 AC-16).
                    // New crops change which supermarket orders are drawn, so an older history means something else (spec 020 §3.10).
                    bool ladder = result.Header.Schema < 13 && state.Market != null;
                    // A schema-13 history may predate ADR 0085's drying (shipped within schema 13), so it needn't replay today (spec 013, schema 14).
                    bool farm = result.Header.Schema < 14 && state.Market != null;
                    // A literate adult earns more outside (spec 018 §3.2), newcomers and the grocer's cuts change the shops (spec 017
                    // §3.7) and the Village's gate opens by itself (spec 018 §3.6), so a schema-14 town's history would replay into another town.
                    bool literacy = result.Header.Schema < 15 && (state.Citizens != null && config.Game?.School != null || state.Shops != null || state.Businesses != null);
                    if (r.OldMap || cattleAcre || citizens || (result.Header.Schema < 6 && config.Game?.Market.Truck != null) || (result.Header.Schema < 7 && config.Game?.Livestock != null) || (result.Header.Schema < 10 && config.Game?.Population != null) || workers || sales || ladder || farm || literacy || leases || names || milled || repairs || machines || managed || shops)
                        state.CommandLog.Checkpoint(Encode(state, config, result.Header.SavedAtWallUtc, result.Header.ContentFingerprint, SchemaVersion, false));
                    result.State = state;
                }
            }
            catch (SaveContentException e)
            {
                return Fail(result, SaveError.UnknownContentId, e.Message);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                // The checksum passed, so this is a bug or a deliberate forgery: either way the town isn't loaded wrong.
                return Fail(result, SaveError.CorruptSave, e.GetType().Name + ": " + e.Message);
            }
            return result;
        }

        /// <summary>The header of a save whose checksum is good, or null.</summary>
        public static SaveHeader ReadHeader(byte[] bytes)
        {
            try { return ParseHeader(bytes, out _); }
            catch (Exception e) when (e is SaveFormatException || e is EndOfStreamException || e is ArgumentException || e is DecoderFallbackException)
            {
                return null;
            }
        }

        /// <summary>
        /// Replays a loaded save's history: from its replay base (or the new game) through its command log. A bug report
        /// reproduces with it; it must end at the loaded state's hash (spec 007 AC-6).
        /// </summary>
        public static Simulation Replay(LoadResult loaded, SimConfig config)
        {
            var commands = new List<Command>();
            foreach (CommandLogEntry e in loaded.State.CommandLog.Entries) commands.Add(e.Command);
            if (loaded.State.CommandLog.Base == null) return Simulation.Replay(config, commands);
            LoadResult b = Read(loaded.State.CommandLog.Base, config);
            if (!b.Ok) throw new InvalidOperationException("The replay base doesn't load: " + b.Error + " " + b.Detail);
            Simulation sim = Simulation.FromState(config, b.State);
            for (int i = 0; i < commands.Count; i++)
            {
                CommandResult r = sim.Execute(commands[i]);
                if (!r.Accepted) throw new InvalidOperationException("Replay diverged: command " + i + " (" + commands[i].GetType().Name + ") was " + r + ".");
            }
            return sim;
        }

        // ---- Writing ----

        private static byte[] Encode(GameState state, SimConfig config, long savedAtWallUtc, ulong fingerprint, int schema, bool withHistory)
        {
            byte[] payload;
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
                using (var buffered = new BufferedStream(gz, 1 << 16))
                {
                    var w = new SaveWriter(buffered) { Schema = schema };
                    w.WriteInt(ContentTables.Count);
                    for (int t = 0; t < ContentTables.Count; t++)
                    {
                        string[] ids = ContentTables.Ids(config, (ContentTable)t);
                        w.WriteInt(ids.Length);
                        foreach (string id in ids) w.WriteString(id);
                    }
                    state.WriteTo(w);
                    w.WriteBytes(withHistory ? state.CommandLog.Base : null);
                    IReadOnlyList<CommandLogEntry> log = withHistory ? state.CommandLog.Entries : (IReadOnlyList<CommandLogEntry>)new CommandLogEntry[0];
                    w.WriteInt(log.Count);
                    foreach (CommandLogEntry e in log)
                    {
                        w.WriteLong(e.SimTime);
                        CommandCodec.Write(w, e.Command);
                    }
                    w.Flush();
                }
                payload = ms.ToArray();
            }

            using (var file = new MemoryStream())
            {
                var w = new SaveWriter(file);
                foreach (byte b in Magic) w.WriteByte(b);
                w.WriteInt(FormatVersion);
                w.WriteInt(schema);
                w.WriteString(SimInfo.Version);
                w.WriteULong(fingerprint);
                w.WriteLong(savedAtWallUtc);
                w.WriteLong(state.Clock.SimTime);
                w.WriteLong(state.Ledger == null ? 0 : state.Ledger.Cash);
                w.WriteLong(payload.Length);
                w.Flush();
                w.WriteULong(Checksum(file.GetBuffer(), (int)file.Length, payload));
                w.Flush();
                file.Write(payload, 0, payload.Length);
                return file.ToArray();
            }
        }

        // ---- Reading ----

        private static SaveHeader ParseHeader(byte[] bytes, out int payloadAt)
        {
            if (bytes == null) throw new SaveFormatException("no bytes");
            using (var ms = new MemoryStream(bytes, false))
            {
                var r = new SaveReader(ms, 0, null, null);
                for (int i = 0; i < Magic.Length; i++)
                    if (r.ReadByte() != Magic[i]) throw new SaveFormatException("not a Farm to City save");
                var h = new SaveHeader { FormatVersion = r.ReadInt(), Schema = r.ReadInt(), SimVersion = r.ReadString() };
                h.ContentFingerprint = r.ReadULong();
                h.SavedAtWallUtc = r.ReadLong();
                h.SimTime = r.ReadLong();
                h.Cash = r.ReadLong();
                long length = r.ReadLong();
                int checksumAt = (int)ms.Position;
                ulong checksum = r.ReadULong();
                payloadAt = (int)ms.Position;
                if (length != bytes.Length - payloadAt) throw new SaveFormatException("the payload is " + (bytes.Length - payloadAt) + " bytes, not " + length);
                var payload = new byte[length];
                Array.Copy(bytes, payloadAt, payload, 0, length);
                if (Checksum(bytes, checksumAt, payload) != checksum) throw new SaveFormatException("checksum mismatch");
                if (h.FormatVersion != FormatVersion) throw new SaveFormatException("format " + h.FormatVersion);
                return h;
            }
        }

        private static SaveReader ReadTables(Stream payload, int schema, SimConfig config)
        {
            var bootstrap = new SaveReader(payload, schema, null, null);
            int tables = bootstrap.ReadCount();
            if (tables > ContentTables.Count) throw new SaveFormatException(tables + " content tables");
            var remap = new int[ContentTables.Count][];
            var counts = new int[ContentTables.Count];
            for (int t = 0; t < ContentTables.Count; t++)
            {
                string[] current = ContentTables.Ids(config, (ContentTable)t);
                counts[t] = current.Length;
                int n = t < tables ? bootstrap.ReadCount() : 0;
                remap[t] = new int[n];
                for (int i = 0; i < n; i++)
                {
                    string id = bootstrap.ReadString();
                    int at = Array.IndexOf(current, id);
                    if (at < 0) throw new SaveContentException(((ContentTable)t).ToString().ToLowerInvariant() + " '" + id + "'");
                    remap[t][i] = at;
                }
            }
            return new SaveReader(payload, schema, remap, counts);
        }

        private static ulong Checksum(byte[] header, int headerLength, byte[] payload)
        {
            var h = new StateHasher();
            for (int i = 0; i < headerLength; i++) h.WriteByte(header[i]);
            foreach (byte b in payload) h.WriteByte(b);
            return h.Value;
        }

        private static LoadResult Fail(LoadResult r, SaveError error, string detail)
        {
            r.Error = error;
            r.Detail = detail;
            r.State = null;
            return r;
        }
    }
}
