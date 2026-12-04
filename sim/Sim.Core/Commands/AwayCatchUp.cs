using System;

namespace Sim.Core.Commands
{
    /// <summary>
    /// The away advance of a <see cref="Sync"/>, run in slices over frames behind the loader (spec 034 §3.2, US-289). It is one away period: the
    /// same state, events, away report and command-log entry as <c>Execute(new Sync(now))</c>, bit for bit, because the scheduler runs its items in
    /// due order whether it is stopped between them or not (spec 001 AC-10). Between <see cref="Begin"/> and <see cref="Finish"/> nothing else may
    /// touch the simulation: no command, no Sync, no <see cref="Simulation.DrainEvents"/>.
    /// </summary>
    public sealed class AwayCatchUp
    {
        private readonly Simulation _sim;
        private readonly long _now, _at, _from, _requested, _applied;
        private readonly bool _capped;
        private readonly int _firstEvent;

        private AwayCatchUp(Simulation sim, long nowWallUtc, long requested)
        {
            _sim = sim;
            _now = nowWallUtc;
            _at = sim.State.Clock.SimTime;
            _from = _at;
            _requested = requested;
            _applied = AwayCap.Apply(requested, sim.Clock);
            _capped = _applied != requested;
            _firstEvent = sim.PendingCount;
        }

        /// <summary>
        /// Starts the catch-up a <see cref="Sync"/> to <paramref name="nowWallUtc"/> would do; null when that Sync would be live or backwards (run it with
        /// <see cref="Simulation.Execute"/> as always).
        /// </summary>
        public static AwayCatchUp Begin(Simulation sim, long nowWallUtc)
        {
            if (sim == null) throw new ArgumentNullException(nameof(sim));
            long delta = nowWallUtc - sim.State.Clock.LastWallUtc;
            return delta > sim.Clock.AwayThresholdSeconds ? new AwayCatchUp(sim, nowWallUtc, delta) : null;
        }

        /// <summary>Seconds of game time to catch up (after the away cap).</summary>
        public long SecondsToDo { get { return _applied; } }

        /// <summary>Seconds caught up so far.</summary>
        public long SecondsDone { get { return _sim.State.Clock.SimTime - _from; } }

        public bool Done { get { return SecondsDone >= _applied; } }

        public bool Finished { get; private set; }

        /// <summary>Catches up at most <paramref name="seconds"/> more.</summary>
        public void Step(long seconds)
        {
            if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (Finished) throw new InvalidOperationException("The catch-up is finished.");
            _sim.StepAway(Math.Min(_from + _applied, _sim.State.Clock.SimTime + seconds));
        }

        /// <summary>Catches up whatever is left, then completes the away period as <see cref="Sync"/> does, and logs it as that Sync.</summary>
        public void Finish()
        {
            if (Finished) return;
            if (!Done) Step(_applied);
            _sim.EndAway(_from, _firstEvent, _requested, _applied, _capped);
            _sim.State.Clock.LastWallUtc = _now;
            _sim.State.CommandLog.Add(_at, new Sync(_now));
            Finished = true;
        }
    }
}
