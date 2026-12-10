using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;

namespace NighthalkCoven.TouhouFuujinroku.Levels.Level01
{
    /// <summary>
    /// Runs the Stage 1 wave schedule.
    /// </summary>
    public partial class Level01 : Level
    {
        protected override WaveScript CreateWaveScript() => new Level01WaveScript();
    }
}
