using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;

namespace NighthalkCoven.TouhouFuujinroku.Levels.Level01
{
    /// <summary>
    /// Alternating fairy formations build toward a final crossing before the boss encounter.
    /// </summary>
    public sealed class Level01WaveScript : WaveScript
    {
        private const float OffLeft = -0.1f;
        private const float OffRight = 1.1f;
        private const float OffTop = -0.1f;

        protected override void Compose()
        {
            OpeningSweeps();
            AlternatingColumns();
            CrossingFormations();
        }

        private void OpeningSweeps()
        {
            var sweep = PathPattern.Polyline(
                new Vector2(OffLeft, 0.14f),
                new Vector2(0.32f, 0.24f),
                new Vector2(0.68f, 0.20f),
                new Vector2(OffRight, 0.10f));

            Spawn(time: 1.5f, count: 5, interval: 0.6f, path: sweep, enemyId: EnemyIds.SmallFairy);
            Spawn(time: 6f, count: 5, interval: 0.55f, path: sweep.Mirrored(), enemyId: EnemyIds.SmallFairy);
        }

        private void AlternatingColumns()
        {
            var dive = PathPattern.Polyline(
                new Vector2(0.22f, OffTop),
                new Vector2(0.31f, 0.32f),
                new Vector2(0.13f, 0.43f),
                new Vector2(OffLeft, 0.32f));

            var redSweep = PathPattern.Line(new Vector2(OffLeft, 0.18f), new Vector2(OffRight, 0.27f));

            Spawn(time: 11f, count: 5, interval: 0.5f, path: dive, enemyId: EnemyIds.SmallFairy);
            Spawn(time: 13f, count: 1, interval: 0f, path: redSweep.Mirrored(), enemyId: EnemyIds.RedFairy);
            Spawn(time: 17f, count: 5, interval: 0.5f, path: dive.Mirrored(), enemyId: EnemyIds.SmallFairy);
            Spawn(time: 19f, count: 1, interval: 0f, path: redSweep, enemyId: EnemyIds.RedFairy);
        }

        private void CrossingFormations()
        {
            var crossing = PathPattern.Sine(
                new Vector2(OffLeft, 0.16f), new Vector2(OffRight, 0.38f), amplitude: 0.07f, cycles: 1f);

            var redRetreat = PathPattern.Polyline(
                new Vector2(0.36f, OffTop),
                new Vector2(0.38f, 0.21f),
                new Vector2(0.18f, 0.29f),
                new Vector2(OffLeft, 0.17f));

            Spawn(time: 24f, count: 5, interval: 0.46f, path: crossing, enemyId: EnemyIds.SmallFairy);
            Spawn(time: 25.3f, count: 5, interval: 0.46f, path: crossing.Mirrored(), enemyId: EnemyIds.SmallFairy);

            Spawn(time: 31f, count: 1, interval: 0f, path: redRetreat, enemyId: EnemyIds.RedFairy);
            Spawn(time: 32.4f, count: 1, interval: 0f, path: redRetreat.Mirrored(), enemyId: EnemyIds.RedFairy);
            Spawn(time: 33.3f, count: 5, interval: 0.5f, path: crossing.Mirrored(), enemyId: EnemyIds.SmallFairy);
            Spawn(time: 34.6f, count: 5, interval: 0.5f, path: crossing, enemyId: EnemyIds.SmallFairy);
        }
    }
}
