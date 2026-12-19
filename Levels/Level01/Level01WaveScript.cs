using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;

namespace NighthalkCoven.TouhouFuujinroku.Levels.Level01
{
    /// <summary>
    /// Alternating fairy formations build toward a final crossing before the boss encounter.
    /// </summary>
    public sealed class Level01WaveScript : WaveScript
    {
        #region Fields

        private const float OffLeft = -0.1f;

        private const float OffRight = 1.1f;

        private const float OffTop = -0.1f;

        #endregion

        #region Protected Methods

        protected override void Compose()
        {
            OpeningSweeps();
            AlternatingColumns();
            CrossingFormations();
        }

        #endregion

        #region Private Methods

        private void OpeningSweeps()
        {
            PathPattern sweep = PathPattern.Polyline(
                new Vector2(OffLeft, 0.14f),
                new Vector2(0.32f, 0.24f),
                new Vector2(0.68f, 0.20f),
                new Vector2(OffRight, 0.10f));

            Spawn(time: 1f, count: 3, interval: 0.8f, path: sweep, enemyId: EnemyIds.BlueFairy);
            Spawn(time: 4f, count: 3, interval: 0.8f, path: sweep.Mirrored(), enemyId: EnemyIds.BlueFairy);
        }

        private void AlternatingColumns()
        {
            PathPattern dive = PathPattern.Polyline(
                new Vector2(0.22f, OffTop),
                new Vector2(0.31f, 0.32f),
                new Vector2(0.13f, 0.43f),
                new Vector2(OffLeft, 0.32f));

            PathPattern redSweep = PathPattern.Line(
                new Vector2(OffLeft, 0.18f),
                new Vector2(OffRight, 0.27f));

            Spawn(time: 7f, count: 4, interval: 0.8f, path: dive, enemyId: EnemyIds.BlueFairy);
            Spawn(time: 11f, count: 1, interval: 0f, path: redSweep.Mirrored(), enemyId: EnemyIds.RedFairy);
            Spawn(time: 13f, count: 1, interval: 0f, path: redSweep, enemyId: EnemyIds.RedFairy);
        }

        private void CrossingFormations()
        {
            PathPattern crossing = PathPattern.Sine(
                new Vector2(OffLeft, 0.16f),
                new Vector2(OffRight, 0.38f),
                amplitude: 0.07f,
                cycles: 1f);

            Spawn(time: 16f, count: 3, interval: 0.8f, path: crossing, enemyId: EnemyIds.BlueFairy);
            Spawn(time: 17.5f, count: 3, interval: 0.8f, path: crossing.Mirrored(), enemyId: EnemyIds.BlueFairy);
        }

        #endregion
    }
}