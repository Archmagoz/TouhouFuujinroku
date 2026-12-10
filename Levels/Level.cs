using Godot;

using SystemDict = System.Collections.Generic.Dictionary<Godot.PackedScene, int>;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;
using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses;
using NighthalkCoven.TouhouFuujinroku.Entities.PlayableCharacters.Reimu;
using NighthalkCoven.TouhouFuujinroku.Entities.Projectile;
using NighthalkCoven.TouhouFuujinroku.Global.Controllers;
using NighthalkCoven.TouhouFuujinroku.UI.Hud;

namespace NighthalkCoven.TouhouFuujinroku.Levels
{
    /// <summary>
    /// Coordinates the projectile pool, HUD and wave timeline. Connect the player signals in the level scene and call <c>base._Ready()</c> when overriding initialization.
    /// </summary>
    public abstract partial class Level : Node2D
    {
        /// <summary>
        /// Plays the level's enemy script. The level only chooses WHICH script runs.
        /// </summary>
        [ExportGroup("Level Nodes")]
        [Export] private WaveDirector _waveDirector;

        /// <summary>
        /// Playable character. Optional. Queried once for the initial lives, then observed through its
        /// <c>LivesChanged</c> signal (connected in the editor).
        /// </summary>
        [Export] private Reimu _player;

        /// <summary>
        /// Single entry point for everything displayed on the HUD. Optional. The level never reaches into its widgets.
        /// </summary>
        [Export] private Hud _hud;

        /// <summary>
        /// Level-scoped pool shared by player and enemy weapons.
        /// </summary>
        [Export] private ProjectilePool _projectilePool;

        /// <summary>
        /// Optional boss present in the level. Bosses use the same projectile pool as regular enemies.
        /// </summary>
        [Export] private Boss _boss;

        /// <summary>Player bullet prefab, prewarmed in the projectile pool.</summary>
        [ExportGroup("Projectile Pool Prewarm")]
        [Export] private PackedScene _reimuBulletPrefab;

        /// <summary>Common enemy bullet prefab, prewarmed in the projectile pool.</summary>
        [Export] private PackedScene _greenDotBulletPrefab;

        /// <summary>Inactive player bullets created up front. The player fires fast, so this is usually high.</summary>
        [Export] private int _reimuBulletPoolSize = 128;

        /// <summary>Inactive common enemy bullets created up front. Raise it for levels that put many enemies on screen at once.</summary>
        [Export] private int _greenDotBulletPoolSize = 128;

        /// <summary>
        /// Seconds before leaving after the boss dies, or after the final spawn in levels without a boss.
        /// </summary>
        [ExportGroup("Clear Timing")]
        [Export] private float _clearDelay = 6f;

        public override void _Ready()
        {
            MenuAudioController.Instance.StopMusic();
            PrewarmProjectilePool();
            _player?.SetProjectilePool(_projectilePool);
            _boss?.SetProjectilePool(_projectilePool);

            if (_boss == null)
                _waveDirector.ScriptFinished += LeaveAfterClearDelay;

            _waveDirector.SetProjectilePool(_projectilePool);
            ReportInitialLives();
            _waveDirector.Play(CreateWaveScript());
        }

        protected abstract WaveScript CreateWaveScript();

        /// <summary>
        /// Ends the level after the clear delay or when the player loses the last life. Returns to the main menu by default.
        /// Override it to show a clear screen, load another level, or stay in a sandbox.
        /// </summary>
        protected virtual void LeaveLevel() => SceneController.Instance.TransitionTo(Scene.MainMenu);

        private void OnPlayerLivesChanged(int current)
        {
            if (_hud == null) return;

            _hud.ReportLives(current);
        }

        private void OnGameOver()
        {
            LeaveLevel();
        }

        /// <summary>
        /// Clears remaining projectiles before enabling a boss staged with disabled processing.
        /// </summary>
        private void OnEnemiesCleared()
        {
            if (!IsInstanceValid(_boss) || !_boss.IsInsideTree() || _boss.IsQueuedForDeletion()) return;
            if (_boss.ProcessMode != ProcessModeEnum.Disabled) return;

            _projectilePool.ReturnAll();
            _boss.StartEncounter();
        }

        /// <summary>
        /// Defers returning projectiles to the pool because the boss can die during a collision callback.
        /// </summary>
        private void OnBossDefeated(long points)
        {
            OnEnemyDefeated(points);
            Callable.From(_projectilePool.ReturnAll).CallDeferred();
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
        /// Populates the projectile pool with inactive instances of each prefab, so the first shots
        /// do not allocate during gameplay.
        /// </summary>
        private void PrewarmProjectilePool()
        {
            var prewarmConfig = new SystemDict
            {
                { _reimuBulletPrefab, _reimuBulletPoolSize },
                { _greenDotBulletPrefab, _greenDotBulletPoolSize }
            };

            _projectilePool.Initialize(prewarmConfig);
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
    }
}
