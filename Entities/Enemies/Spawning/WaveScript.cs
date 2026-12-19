using System.Collections.Generic;
using System.Linq;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning
{
    /// <summary>
    /// Defines a level timeline through <see cref="Spawn"/> calls. <see cref="Build"/> sorts the events by time and preserves the order of groups scheduled at the same time.
    /// </summary>
    public abstract class WaveScript
    {
        #region Fields

        private readonly List<WaveEvent> _events = [];

        #endregion

        #region Public Methods

        /// <summary>
        /// Composes the script and returns its events ordered by spawn time.
        /// Called once by the level before preparing enemies.
        /// </summary>
        /// <returns>Events sorted by <see cref="WaveEvent.Time"/>.</returns>
        public IReadOnlyList<WaveEvent> Build()
        {
            _events.Clear();
            Compose();

            // OrderBy is stable, so events sharing the same time keep their authored order.
            return _events.OrderBy(e => e.Time).ToList();
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Describes the script timeline. Override and call <see cref="Spawn"/> for each spawn group.
        /// </summary>
        protected abstract void Compose();

        /// <summary>
        /// Schedules a group of enemies sharing the same trajectory.
        /// </summary>
        /// <param name="time">Time in seconds, since the script started, when the first enemy spawns.</param>
        /// <param name="count">Number of enemies in the group.</param>
        /// <param name="interval">Seconds between consecutive enemies (0 = all at once).</param>
        /// <param name="path">Trajectory shared by every enemy in the group.</param>
        /// <param name="enemyId">Enemy identifier, see <see cref="EnemyIds"/>.</param>
        protected void Spawn(float time, int count, float interval, PathPattern path, string enemyId = EnemyIds.BlueFairy)
        {
            _events.Add(new WaveEvent(time, count, interval, path, enemyId));
        }

        #endregion
    }
}
