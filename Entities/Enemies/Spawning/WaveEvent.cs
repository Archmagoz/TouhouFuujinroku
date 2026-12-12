namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning
{
    /// <summary>
    /// Describes a group of enemies that share a trajectory and spawn interval.
    /// </summary>
    /// <param name="Time">Time in seconds, since the script started, when the group starts spawning.</param>
    /// <param name="Count">Number of enemies in the group.</param>
    /// <param name="Interval">Seconds between consecutive enemies (0 = all at once).</param>
    /// <param name="Path">Trajectory shared by every enemy in the group.</param>
    /// <param name="EnemyId">Enemy identifier used to take a prepared instance from the level.</param>
    public sealed record WaveEvent(float Time, int Count, float Interval, PathPattern Path, string EnemyId);
}
