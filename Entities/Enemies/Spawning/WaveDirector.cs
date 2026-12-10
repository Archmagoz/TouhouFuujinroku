using System.Collections.Generic;

using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.GenericEnemies;
using NighthalkCoven.TouhouFuujinroku.Interfaces;

using EnemySceneMap = Godot.Collections.Dictionary<string, Godot.PackedScene>;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning
{
    /// <summary>
    /// Spawns groups on the physics clock. Spawning completion and removal of the last tracked enemy are reported by separate signals.
    /// </summary>
    public partial class WaveDirector : Node
    {
        /// <summary>
        /// Emitted when the timeline has no pending spawn groups.
        /// </summary>
        [Signal]
        public delegate void ScriptFinishedEventHandler();

        /// <summary>
        /// Emitted once per script after spawning ends and every tracked enemy exits the tree.
        /// </summary>
        [Signal]
        public delegate void AllEnemiesClearedEventHandler();

        /// <summary>
        /// Emitted for a kill. Enemies that exit the tree along their path award no points.
        /// </summary>
        [Signal]
        public delegate void EnemyDefeatedEventHandler(long points);

        /// <summary>
        /// Maps <see cref="EnemyIds"/> keys to prefabs. Every id used by a script must be registered here.
        /// </summary>
        [ExportGroup("Spawning")]
        [Export]
        private EnemySceneMap _enemyPrefabs = [];

        /// <summary>
        /// Rectangle, in level-local coordinates, that normalized path points are mapped onto.
        /// Adjust it to match the actual gameplay area.
        /// </summary>
        [Export]
        private Rect2 _playfield = new(-254f, -212f, 312f, 424f);

        /// <summary>
        /// Gets whether any spawned enemy remains tracked in the scene tree, including during its death animation.
        /// </summary>
        public bool HasLiveEnemies => _liveEnemies > 0;

        /// <summary>
        /// Pool supplied by the owning level. The director does not resolve global services.
        /// </summary>
        private IProjectilePool _projectilePool;

        /// <summary>Current script timeline, sorted by time.</summary>
        private IReadOnlyList<WaveEvent> _events = [];

        /// <summary>Cursor of the first event that has not started yet.</summary>
        private int _nextEventIndex;

        /// <summary>Groups that have started but still owe enemies.</summary>
        private readonly List<ActiveGroup> _activeGroups = [];

        /// <summary>Seconds elapsed since <see cref="Play"/>, driven by physics delta.</summary>
        private float _elapsed;

        /// <summary>
        /// Counts spawned enemies whose departure from the scene tree has yet to be reported.
        /// </summary>
        private int _liveEnemies;

        /// <summary>
        /// Indicates whether the current script has finished spawning enemies.
        /// </summary>
        private bool _scriptFinished;

        /// <summary>
        /// Records whether the clear event has already been raised for the current script.
        /// </summary>
        private bool _clearedReported;

        public override void _Ready()
        {
            SetPhysicsProcess(false);
        }

        public override void _PhysicsProcess(double delta)
        {
            _elapsed += (float)delta;

            StartDueEvents();
            SpawnDueEnemies();
            CheckCompletion();
        }

        public void SetProjectilePool(IProjectilePool projectilePool) => _projectilePool = projectilePool;

        /// <summary>
        /// Starts a timeline from time zero and discards pending spawn groups.
        /// </summary>
        public void Play(WaveScript script)
        {
            _events = script.Build();
            _nextEventIndex = 0;
            _elapsed = 0f;
            _activeGroups.Clear();
            _liveEnemies = 0;
            _scriptFinished = false;
            _clearedReported = false;

            SetPhysicsProcess(true);
        }

        /// <summary>
        /// Aborts the current script. Pending spawns are discarded; living enemies are untouched.
        /// </summary>
        public void Stop()
        {
            _activeGroups.Clear();
            _nextEventIndex = _events.Count;
            SetPhysicsProcess(false);
        }

        /// <summary>
        /// Discards pending spawns in active groups. Future groups keep their scheduled start times.
        /// </summary>
        public void CancelCurrentWave()
        {
            _activeGroups.Clear();
        }

        /// <summary>
        /// Frees every enemy currently alive, without awarding score. Pending spawns are untouched, so the
        /// script timeline keeps running. Each enemy's Path2D is freed together with it.
        /// </summary>
        public void ClearEnemies()
        {
            foreach (var child in GetChildren())
                if (child is GenericEnemy enemy)
                    enemy.QueueFree();
        }

        private void StartDueEvents()
        {
            while (_nextEventIndex < _events.Count && _events[_nextEventIndex].Time <= _elapsed)
            {
                _activeGroups.Add(new ActiveGroup { Event = _events[_nextEventIndex] });
                _nextEventIndex++;
            }
        }

        /// <summary>
        /// Walks backward through the active groups so completed groups can be removed in place.
        /// </summary>
        private void SpawnDueEnemies()
        {
            for (int i = _activeGroups.Count - 1; i >= 0; i--)
            {
                var group = _activeGroups[i];

                // Catch-up loop: a long tick may owe more than one enemy to the same group.
                while (group.Spawned < group.Event.Count && _elapsed >= group.NextDueTime)
                {
                    SpawnEnemy(group.Event);
                    group.Spawned++;
                }

                if (group.Spawned >= group.Event.Count)
                    _activeGroups.RemoveAt(i);
            }
        }

        private void CheckCompletion()
        {
            if (_nextEventIndex < _events.Count || _activeGroups.Count > 0) return;

            SetPhysicsProcess(false);
            if (_scriptFinished) return;

            _scriptFinished = true;
            EmitSignal(SignalName.ScriptFinished);
            TryReportCleared();
        }

        /// <summary>
        /// Allocates a private path for each enemy because <see cref="PathFollow2D"/> stores mutable progress. Releases the path when the enemy exits the tree.
        /// </summary>
        private void SpawnEnemy(WaveEvent spawnEvent)
        {
            if (!_enemyPrefabs.TryGetValue(spawnEvent.EnemyId, out var prefab) || prefab == null)
            {
                GD.PushWarning($"WaveDirector: no prefab registered for enemy id '{spawnEvent.EnemyId}'.");
                return;
            }

            var path = new Path2D { Curve = BuildCurve(spawnEvent.Path) };

            // Loop is disabled so the enemy stops at the end of the trajectory instead of wrapping around.
            var follow = new PathFollow2D { Loop = false };
            path.AddChild(follow);
            AddChild(path);

            var enemy = prefab.Instantiate<GenericEnemy>();
            AddChild(enemy);
            enemy.SetPath(follow);
            enemy.SetProjectilePool(_projectilePool);
            _liveEnemies++;

            // The validity check guards against scene teardown, where the Path2D may already be gone.
            enemy.TreeExited += () =>
            {
                if (GodotObject.IsInstanceValid(path))
                    path.QueueFree();

                _liveEnemies = Mathf.Max(0, _liveEnemies - 1);
                TryReportCleared();
            };

            enemy.Died += OnEnemyDied;
        }

        private void OnEnemyDied(long points) => EmitSignal(SignalName.EnemyDefeated, points);

        private void TryReportCleared()
        {
            if (_scriptFinished && _liveEnemies == 0 && !_clearedReported)
            {
                _clearedReported = true;
                EmitSignal(SignalName.AllEnemiesCleared);
            }
        }

        private Curve2D BuildCurve(PathPattern pattern)
        {
            var curve = new Curve2D();

            foreach (var point in pattern.GetPoints(_playfield))
                curve.AddPoint(point);

            return curve;
        }

        /// <summary>
        /// Runtime state of a group that has started but has not yet spawned all of its enemies.
        /// </summary>
        private sealed class ActiveGroup
        {
            /// <summary>Scripted event this group is playing.</summary>
            public WaveEvent Event { get; init; }

            /// <summary>Number of enemies already spawned.</summary>
            public int Spawned { get; set; }

            /// <summary>
            /// Absolute script time at which the next enemy is due.
            /// Computed from the event start instead of accumulated, so float error never drifts.
            /// </summary>
            public float NextDueTime => Event.Time + Spawned * Event.Interval;
        }
    }
}
