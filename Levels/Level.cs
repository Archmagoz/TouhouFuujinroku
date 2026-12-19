using System.Collections.Generic;
using System.IO;

using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses;
using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.GenericEnemies;
using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;
using NighthalkCoven.TouhouFuujinroku.Entities.PlayableCharacters;
using NighthalkCoven.TouhouFuujinroku.Entities.Projectiles;
using NighthalkCoven.TouhouFuujinroku.Global.Controllers;
using NighthalkCoven.TouhouFuujinroku.UI.Hud;

using GodotCollections = Godot.Collections;

namespace NighthalkCoven.TouhouFuujinroku.Levels
{
    /// <summary>
    /// Coordinates the projectile pool, HUD and wave timeline. Connect the player signals in the level scene and call <c>base._Ready()</c> when overriding initialization.
    /// </summary>
    public abstract partial class Level : Node2D
    {
        #region Fields

        /// <summary>
        /// Executes the timeline returned by <see cref="CreateWaveScript"/>.
        /// </summary>
        [ExportGroup("Level Nodes")]
        [Export] private WaveDirector _waveDirector;

        /// <summary>
        /// Level-scoped pool shared by player and enemy weapons.
        /// </summary>
        [Export] private ProjectilePool _projectilePool;

        /// <summary>
        /// Playable character. Optional. Queried once for the initial lives, then observed through its
        /// <c>LivesChanged</c> signal (connected in the editor).
        /// </summary>
        [Export] private PlayableCharacter _player;

        /// <summary>
        /// Single entry point for everything displayed on the HUD. Optional. The level never reaches into its widgets.
        /// </summary>
        [Export] private Hud _hud;

        /// <summary>Enemy scene filenames match the IDs requested by the timeline.</summary>
        [ExportGroup("Encounters")]
        [Export] private GodotCollections.Array<PackedScene> _enemyScenes = [];

        /// <summary>Bosses appear in array order after the last wave clears.</summary>
        [Export] private GodotCollections.Array<PackedScene> _bossScenes = [];

        /// <summary>Projectile scenes and the number of inactive instances to create for each at startup.</summary>
        [ExportGroup("Projectile Pool Prewarm")]
        [Export] private GodotCollections.Dictionary<PackedScene, int> _projectilePrewarm = [];

        /// <summary>
        /// Seconds before leaving after the boss dies, or after the final spawn in levels without a boss.
        /// </summary>
        [ExportGroup("Clear Timing")]
        [Export] private float _clearDelay = 6f;

        private readonly Dictionary<string, Queue<GenericEnemy>> _enemies = [];

        private readonly Vector2 _bossPosition = new(-98f, -150f);

        private readonly Queue<Boss> _bosses = new();

        #endregion

        #region Signals and Events

        /// <summary>
        /// Emitted after awarding the boss score so scene listeners can request cleanup
        /// before the next encounter starts without coupling the boss to level effects.
        /// </summary>
        [Signal] public delegate void BossDefeatedEventHandler();

        #endregion

        #region Godot

        public override void _Ready()
        {
            MenuAudioController.Instance.StopMusic();
            _projectilePool.Initialize(_projectilePrewarm);
            _player?.SetProjectilePool(_projectilePool);

            IReadOnlyList<WaveEvent> events = CreateWaveScript().Build();
            PrepareEnemies(events, CreateReserve("InactiveEnemies"));
            Node2D inactiveBosses = CreateReserve("InactiveBosses");
            foreach (PackedScene scene in _bossScenes)
            {
                if (scene == null) continue;

                Boss boss = scene.Instantiate<Boss>();
                boss.Position = _bossPosition;
                inactiveBosses.AddChild(boss);
                _bosses.Enqueue(boss);
            }

            if (_bosses.Count == 0)
                _waveDirector.ScriptFinished += LeaveAfterClearDelay;

            _waveDirector.SetProjectilePool(_projectilePool);
            ReportInitialLives();
            _waveDirector.Play(events, TakeEnemy);
        }

        #endregion

        #region Protected Methods

        protected abstract WaveScript CreateWaveScript();

        /// <summary>
        /// Ends the level after the clear delay or when the player loses the last life. Returns to the main menu by default.
        /// Override it to show a clear screen, load another level, or stay in a sandbox.
        /// </summary>
        protected virtual void LeaveLevel() => SceneController.Instance.TransitionTo(Scene.MainMenu);

        #endregion

        #region Private Methods

        /// <summary>
        /// Keeps prepared entities in the level hierarchy. Inherited disabled processing
        /// also removes their areas from the physics space until they are reparented.
        /// </summary>
        private Node2D CreateReserve(string name)
        {
            Node2D reserve = new Node2D
            {
                Name = name,
                Visible = false,
                ProcessMode = ProcessModeEnum.Disabled,
            };
            AddChild(reserve);
            return reserve;
        }

        private void OnPlayerLivesChanged(int current) => _hud?.ReportLives(current);

        private void OnGameOver() => LeaveLevel();

        private void PrepareEnemies(IReadOnlyList<WaveEvent> events, Node2D reserve)
        {
            Dictionary<string, PackedScene> scenes = new Dictionary<string, PackedScene>();
            foreach (PackedScene scene in _enemyScenes)
            {
                if (scene == null) continue;

                string id = Path.GetFileNameWithoutExtension(scene.ResourcePath);
                if (!scenes.TryAdd(id, scene))
                    GD.PushWarning($"Duplicate enemy scene ID '{id}' in {Name}.");
            }

            foreach (WaveEvent group in events)
            {
                if (!scenes.TryGetValue(group.EnemyId, out PackedScene scene))
                {
                    GD.PushWarning($"Missing enemy scene '{group.EnemyId}' in {Name}.");
                    continue;
                }

                if (!_enemies.TryGetValue(group.EnemyId, out Queue<GenericEnemy> queue))
                    _enemies[group.EnemyId] = queue = new Queue<GenericEnemy>();

                for (int i = 0; i < group.Count; i++)
                {
                    GenericEnemy enemy = scene.Instantiate<GenericEnemy>();
                    reserve.AddChild(enemy);
                    queue.Enqueue(enemy);
                }
            }
        }

        private GenericEnemy TakeEnemy(string id) =>
            _enemies.TryGetValue(id, out Queue<GenericEnemy> queue) && queue.TryDequeue(out GenericEnemy enemy) ? enemy : null;

        private void OnEnemiesCleared()
        {
            if (_bosses.Count > 0)
                Callable.From(StartNextBoss).CallDeferred();
        }

        private void StartNextBoss()
        {
            if (!IsInsideTree() || !_bosses.TryDequeue(out Boss boss)) return;

            boss.Died += OnBossDefeated;
            boss.SetProjectilePool(_projectilePool);
            boss.Reparent(this, keepGlobalTransform: false);
            boss.StartEncounter(_waveDirector.Playfield.Position.Y);
        }

        private void OnBossDefeated(long points)
        {
            OnEnemyDefeated(points);
            EmitSignal(SignalName.BossDefeated);
            // Collision callbacks cannot safely change the physics tree.
            if (_bosses.Count > 0)
            {
                Callable.From(StartNextBoss).CallDeferred();
                return;
            }

            LeaveAfterClearDelay();
        }

        private void OnEnemyDefeated(long points) => _hud?.ReportScore(points);

        /// <summary>
        /// Starts the clear delay after the final spawn or boss defeat. Leaves the level if it is still active
        /// when the timer expires.
        /// </summary>
        private async void LeaveAfterClearDelay()
        {
            await ToSignal(GetTree().CreateTimer(_clearDelay, processAlways: false), SceneTreeTimer.SignalName.Timeout);

            // The level may have been left in the meantime (e.g. by a game over transition).
            if (!IsInstanceValid(this) || !IsInsideTree()) return;

            LeaveLevel();
        }

        /// <summary>
        /// Pushes the starting lives to the HUD. The player does not emit <c>LivesChanged</c> on initialization,
        /// so the starting state has to be sent manually. Does nothing if the level has no player or no HUD.
        /// </summary>
        private void ReportInitialLives()
        {
            if (_player == null || _hud == null) return;

            _hud.ReportLives(_player.Lives);
        }

        #endregion
    }
}
