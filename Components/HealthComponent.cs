using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Components
{
    /// <summary>
    /// Clamps health to the configured range and emits <see cref="Death"/> once per transition to zero.
    /// </summary>
    [GlobalClass]
    public partial class HealthComponent : Component
    {
        #region Fields

        /// <summary>
        /// Maximum health value, assigned via the editor. Also the initial value on spawn
        /// and the baseline restored by <see cref="Reset"/>. Clamped to at least 1 on ready.
        /// Derived components may override it before <c>base._Ready()</c> runs.
        /// </summary>
        [ExportGroup("Health")]
        [Export] public int MaxHealth { get; protected set; } = 100;

        /// <summary>
        /// Runtime health state, managed exclusively by this component.
        /// Always between 0 and <see cref="MaxHealth"/>.
        /// </summary>
        public int CurrentHealth { get; private set; }

        /// <summary>True once health has reached zero.</summary>
        public bool IsDead => CurrentHealth <= 0;

        #endregion

        #region Signals and Events

        /// <summary>
        /// Emitted whenever the current health value actually changes.
        /// Not emitted on initialization, so listeners should read <see cref="CurrentHealth"/> once when connecting.
        /// </summary>
        /// <param name="current">Health value after the change.</param>
        /// <param name="max">Maximum health value.</param>
        [Signal] public delegate void HealthChangedEventHandler(int current, int max);

        /// <summary>
        /// Emitted exactly once each time health transitions from alive to dead.
        /// Emitted after <see cref="HealthChanged"/> for the same change.
        /// </summary>
        [Signal] public delegate void DeathEventHandler();

        #endregion

        #region Godot

        public override void _Ready()
        {
            MaxHealth = Mathf.Max(1, MaxHealth);

            // Initialize directly (not through UpdateHealth) so no signal is emitted during setup.
            CurrentHealth = MaxHealth;
        }

        #endregion

        #region Public Methods

        public void ApplyDamage(int damage)
        {
            if (IsDead) return;

            UpdateHealth(CurrentHealth - Mathf.Max(0, damage));
        }

        public void Heal(int amount)
        {
            if (IsDead) return;

            UpdateHealth(CurrentHealth + Mathf.Max(0, amount));
        }

        public void SetHealth(int value) =>
            UpdateHealth(value);

        public void Reset() =>
            UpdateHealth(MaxHealth);

        public void Kill()
        {
            if (IsDead) return;

            UpdateHealth(0);
        }

        #endregion

        #region Protected Methods

        protected virtual void OnDeath() =>
            EmitSignal(SignalName.Death);

        #endregion

        #region Private Methods

        private void UpdateHealth(int value)
        {
            int oldHealth = CurrentHealth;

            CurrentHealth = Mathf.Clamp(value, 0, MaxHealth);

            // No-op writes (e.g. damaging at zero, healing at full) must stay silent.
            if (CurrentHealth == oldHealth)
                return;

            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);

            if (CurrentHealth == 0 && oldHealth > 0)
                OnDeath();
        }

        #endregion
    }
}
