using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Components
{
    /// <summary>
    /// Tracks one-hit lives and restores health after a configurable respawn delay.
    /// </summary>
    [GlobalClass]
    public partial class PlayerHealthComponent : HealthComponent
    {
        #region Fields

        /// <summary>
        /// Number of lives the player starts with, assigned via the editor.
        /// Also the baseline restored by <see cref="Restart"/>. Clamped to at least 1 on ready.
        /// </summary>
        [ExportGroup("Lives and Respawn")]
        [Export] public int MaxLives { get; private set; } = 5;

        /// <summary>
        /// Seconds the entity stays dead before reviving, assigned via the editor.
        /// Negative values are treated as zero.
        /// </summary>
        [Export] public float RespawnDelay { get; private set; } = 1.5f;

        /// <summary>
        /// Runtime lives state, managed exclusively by this component.
        /// Includes the life currently in play.
        /// </summary>
        public int CurrentLives { get; private set; }

        /// <summary>
        /// Identifies the latest death or restart. A pending respawn only proceeds if its
        /// token is still current, so a stale timer can never revive the entity early.
        /// </summary>
        private int _respawnToken;

        #endregion

        #region Signals and Events

        /// <summary>
        /// Emitted whenever the number of remaining lives actually changes.
        /// Not emitted on initialization, so listeners should read <see cref="CurrentLives"/> once when connecting.
        /// </summary>
        /// <param name="current">Remaining lives after the change.</param>
        [Signal] public delegate void LivesChangedEventHandler(int current);

        /// <summary>
        /// Emitted after the respawn delay, once health has been fully restored.
        /// </summary>
        [Signal] public delegate void RespawnedEventHandler();

        /// <summary>
        /// Emitted when the last life is lost. No respawn follows and the entity stays dead
        /// until <see cref="Restart"/> is called.
        /// </summary>
        [Signal] public delegate void GameOverEventHandler();

        #endregion

        #region Godot

        public override void _Ready()
        {
            base._Ready();

            MaxLives = Mathf.Max(1, MaxLives);
            RespawnDelay = Mathf.Max(0f, RespawnDelay);

            // Initialize directly (not through UpdateLives) so no signal is emitted during setup.
            CurrentLives = MaxLives;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Restores all lives and full health and invalidates any pending respawn.
        /// </summary>
        public void Restart()
        {
            _respawnToken++;

            UpdateLives(MaxLives);
            Reset();
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Emits <see cref="HealthComponent.Death"/> before consuming a life. The last life ends the run. Otherwise, the respawn timer pauses with the scene tree.
        /// </summary>
        protected override async void OnDeath()
        {
            base.OnDeath();

            int token = ++_respawnToken;

            UpdateLives(CurrentLives - 1);

            if (CurrentLives <= 0)
            {
                EmitSignal(SignalName.GameOver);
                return;
            }

            // IsDead stays true for the whole delay, giving the death animation time to play
            // and keeping the entity locked out of damage and control until it revives.
            await ToSignal(GetTree().CreateTimer(RespawnDelay, processAlways: false), SceneTreeTimer.SignalName.Timeout);

            // Abort if the node was freed (e.g. scene change), the respawn was superseded
            // by a newer death or a restart, or the entity was revived externally while waiting.
            if (!IsInstanceValid(this) || token != _respawnToken || !IsDead)
                return;

            Reset();
            EmitSignal(SignalName.Respawned);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Emits <see cref="LivesChanged"/> only when the clamped life count differs from the current value.
        /// </summary>
        private void UpdateLives(int value)
        {
            int oldLives = CurrentLives;

            CurrentLives = Mathf.Clamp(value, 0, MaxLives);

            if (CurrentLives != oldLives)
                EmitSignal(SignalName.LivesChanged, CurrentLives);
        }

        #endregion
    }
}
