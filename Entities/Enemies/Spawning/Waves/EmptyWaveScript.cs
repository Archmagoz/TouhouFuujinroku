using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning.Waves
{
    /// <summary>
    /// A wave script that spawns no enemies. Used for testing and debugging.
    /// </summary>
    public sealed class EmptyWaveScript : WaveScript
    {

        /// <summary>
        /// Produces an empty schedule for a level without scripted spawns.
        /// </summary>
        protected override void Compose()
        {

        }
    }
}
