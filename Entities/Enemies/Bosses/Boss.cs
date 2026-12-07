using Godot;

using System;

using TouhouFuujinroku.Components;
using TouhouFuujinroku.Interfaces;

namespace TouhouFuujinroku.Entities.Enemies.Bosses
{
    /// <summary>Runs the encounter lifecycle and delegates movement and attacks to each boss.</summary>
    public abstract partial class Boss : Area2D, IDamageable, IScoreable
    {
        public event Action<long> Died;

        [Export] private long _pointValue;

        [ExportGroup("Components")]
        [Export] private HealthComponent _health;
        [Export] private DamageFlashComponent _damageFlash;

        protected Vector2 StartingPosition { get; private set; }

        public long PointValue => _pointValue;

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

        /// <summary>Handles the health component's Death signal, connected in the boss scene.</summary>
        private void OnDeath()
        {
            SetPhysicsProcess(false);
            QueueFree();
            Died?.Invoke(PointValue);
        }
    }
}
