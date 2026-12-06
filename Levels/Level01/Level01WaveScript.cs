using Godot;

using TouhouFuujinroku.Entities.Enemies.Spawning;

namespace TouhouFuujinroku.Levels.Level01
{
    /// <summary>
    /// Three easy waves of small fairies followed by three medium waves of mixed formations.
    /// Positions are normalized to the playfield (see <see cref="PathPattern"/>).
    /// </summary>
    public sealed class Level01WaveScript : WaveScript
    {
        // Normalized coordinates just outside each playfield edge, where enemies enter and leave.

        /// <summary>
        /// Normalized horizontal coordinate beyond the left edge of the playfield.
        /// </summary>
        private const float OffLeft = -0.1f;

        /// <summary>
        /// Normalized horizontal coordinate beyond the right edge of the playfield.
        /// </summary>
        private const float OffRight = 1.1f;

        /// <summary>
        /// Normalized vertical coordinate above the playfield.
        /// </summary>
        private const float OffTop = -0.1f;

        /// <summary>
        /// Normalized vertical coordinate below the playfield.
        /// </summary>
        private const float OffBottom = 1.1f;

        /// <summary>
        /// Builds the stage schedule by composing its waves in order.
        /// </summary>
        protected override void Compose()
        {
            Wave01();
            Wave02();
            Wave03();
            Wave04();
            Wave05();
            Wave06();
        }

        /// <summary>
        /// Wave 1 (t = 2s, 4 enemies): a short sweep from the left to ease the player in.
        /// </summary>
        private void Wave01()
        {
            var sweep = PathPattern.Line(new Vector2(OffLeft, 0.18f), new Vector2(OffRight, 0.18f));

            Spawn(time: 2f, count: 4, interval: 0.8f, path: sweep, enemyId: EnemyIds.SmallFairy);
        }

        /// <summary>
        /// Wave 2 (t = 9s, 6 enemies): the sweep reflected, entering from the right and a little lower.
        /// </summary>
        private void Wave02()
        {
            var sweep = PathPattern.Line(new Vector2(OffLeft, 0.3f), new Vector2(OffRight, 0.3f));

            Spawn(time: 9f, count: 6, interval: 0.6f, path: sweep.Mirrored(), enemyId: EnemyIds.SmallFairy);
        }

        /// <summary>
        /// Wave 3 (t = 17s, 8 enemies): a column snaking down through the center.
        /// </summary>
        private void Wave03()
        {
            var snake = PathPattern.Sine(new Vector2(0.5f, OffTop), new Vector2(0.5f, OffBottom), amplitude: 0.15f, cycles: 2f);

            Spawn(time: 17f, count: 8, interval: 0.6f, path: snake, enemyId: EnemyIds.SmallFairy);
        }

        /// <summary>
        /// Wave 4 (t = 28s, 10 enemies): two diagonal lines crossing in an X over the middle of the screen.
        /// </summary>
        private void Wave04()
        {
            var diagonal = PathPattern.Line(new Vector2(OffLeft, OffTop), new Vector2(OffRight, OffBottom));

            SpawnInterleaved(time: 28f, count: 5, interval: 0.45f, path: diagonal);
            SpawnInterleaved(time: 28f, count: 5, interval: 0.45f, path: diagonal.Mirrored());
        }

        /// <summary>
        /// Wave 5 (t = 38s, 12 enemies): a single column zig-zagging down the playfield.
        /// </summary>
        private void Wave05()
        {
            var zigzag = PathPattern.Polyline(
                new Vector2(0.25f, OffTop),
                new Vector2(0.75f, 0.2f),
                new Vector2(0.25f, 0.4f),
                new Vector2(0.75f, 0.6f),
                new Vector2(0.25f, 0.8f),
                new Vector2(0.5f, OffBottom));

            SpawnInterleaved(time: 38f, count: 12, interval: 0.4f, path: zigzag);
        }

        /// <summary>
        /// Wave 6 (t = 56s, 14 enemies): the first orbit. Enemies enter from the left, circle the center
        /// clockwise, and exit to the right.
        /// </summary>
        private void Wave06()
        {
            SpawnInterleaved(time: 56f, count: 14, interval: 0.45f, path: CenterOrbit(turns: 1.5f));
        }

        /// <summary>
        /// Orbit around the screen center, entering from the left and exiting to the right.
        /// A half-integer number of turns ends the orbit on the right edge of the circle, so the exit is a clean line.
        /// </summary>
        /// <param name="turns">Number of revolutions. Positive is clockwise.</param>
        /// <returns>The orbit pattern.</returns>
        private static PathPattern CenterOrbit(float turns) => PathPattern.Circle(
            from: new Vector2(OffLeft, 0.4f),
            center: new Vector2(0.5f, 0.4f),
            radius: 0.2f,
            turns: turns,
            to: new Vector2(OffRight, 0.4f));

        /// <summary>
        /// Schedules the same formation with small and red fairies alternating one spawn at a time.
        /// </summary>
        private void SpawnInterleaved(float time, int count, float interval, PathPattern path)
        {
            for (int i = 0; i < count; i++)
            {
                string enemyId = i % 2 == 0 ? EnemyIds.SmallFairy : EnemyIds.RedFairy;
                Spawn(time: time + i * interval, count: 1, interval: 0f, path: path, enemyId: enemyId);
            }
        }
    }
}
