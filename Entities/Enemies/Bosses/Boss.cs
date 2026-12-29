using Godot;

using NighthalkCoven.TouhouFuujinroku.Components;
using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses
{
    /// <summary>Runs the encounter lifecycle and delegates movement and attacks to each boss.</summary>
    public abstract partial class Boss : Area2D, IDamageable, IScoreable
    {
        #region Fields

        [ExportGroup("Entrance")]
        [Export(PropertyHint.Range, "0,10,0.05,or_greater")] private float _entranceDuration = 1.2f;

        [Export] private float _combatDepth = 62f;

        private Vector2 _entranceStart;
        private float _entranceTime;

        [ExportGroup("Scoring")]
        [Export] private long _pointValue;

        [ExportGroup("Combat Components")]
        [Export] private HealthComponent _health;

        [Export] private DamageFlashComponent _damageFlash;

        public long PointValue => _pointValue;

        protected Vector2 StartingPosition { get; private set; }

        #endregion

        #region Signals and Events

        [Signal] public delegate void DiedEventHandler(long points);

        #endregion

        #region Godot

        public override void _PhysicsProcess(double delta)
        {
            if (_health.IsDead) return;

            float elapsed = (float)delta;
            if (_entranceTime < _entranceDuration)
            {
                _entranceTime = Mathf.Min(_entranceTime + elapsed, _entranceDuration);
                float progress = _entranceTime / _entranceDuration;
                GlobalPosition = _entranceStart.Lerp(StartingPosition, progress * (2f - progress));
                return;
            }

            HandleMovement(elapsed);
            HandleAttacks(elapsed);
        }

        #endregion

        #region Public Methods

        /// <summary>Descends along the playfield centerline to the configured depth.</summary>
        public void StartEncounter(Rect2 playfield)
        {
            Vector2 topCenter = new(playfield.GetCenter().X, playfield.Position.Y);
            StartingPosition = topCenter + Vector2.Down * _combatDepth;
            _entranceStart = topCenter + Vector2.Up * 48f;
            _entranceTime = 0f;
            GlobalPosition = _entranceDuration > 0f ? _entranceStart : StartingPosition;
            ResetPhysicsInterpolation();
            ProcessMode = ProcessModeEnum.Inherit;
            Show();
        }

        public void ApplyDamage(int amount)
        {
            if (ProcessMode == ProcessModeEnum.Disabled || _health.IsDead) return;

            _health.ApplyDamage(amount);
            if (!_health.IsDead)
                _damageFlash.Flash();
        }

        public abstract void SetProjectilePool(IProjectilePool projectilePool);

        #endregion

        #region Protected Methods

        protected abstract void HandleMovement(float elapsed);

        protected abstract void HandleAttacks(float elapsed);

        #endregion

        #region Private Methods

        private void OnDeath()
        {
            SetPhysicsProcess(false);
            QueueFree();
            EmitSignal(SignalName.Died, PointValue);
        }

        #endregion
    }
}
