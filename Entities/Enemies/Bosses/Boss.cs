using Godot;

using NighthalkCoven.TouhouFuujinroku.Components;
using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses
{
    /// <summary>Runs the encounter lifecycle and delegates movement and attacks to each boss.</summary>
    public abstract partial class Boss : Area2D, IDamageable, IScoreable
    {
        [Signal]
        public delegate void DiedEventHandler(long points);

        [ExportGroup("Scoring")]
        [Export]
        private long _pointValue;

        [ExportGroup("Combat Components")]
        [Export]
        private HealthComponent _health;

        [Export]
        private DamageFlashComponent _damageFlash;

        public long PointValue => _pointValue;

        protected Vector2 StartingPosition { get; private set; }

        public override void _Ready()
        {
            StartingPosition = GlobalPosition;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_health.IsDead) return;

            float elapsed = (float)delta;
            HandleMovement(elapsed);
            HandleAttacks(elapsed);
        }

        /// <summary>Reveals the boss and enables combat after the waves clear.</summary>
        public void StartEncounter()
        {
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

        protected abstract void HandleMovement(float elapsed);

        protected abstract void HandleAttacks(float elapsed);

        private void OnDeath()
        {
            SetPhysicsProcess(false);
            QueueFree();
            EmitSignal(SignalName.Died, PointValue);
        }
    }
}
