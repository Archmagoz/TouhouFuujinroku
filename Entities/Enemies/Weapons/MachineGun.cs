using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>Repeating automatic fire that stays active for a configurable two-second window.</summary>
    [GlobalClass]
    public partial class MachineGun : EnemyWeapon
    {
        [ExportGroup("Firing Cycle")]
        [Export]
        private float _activeDuration = 2f;

        [Export]
        private float _restDuration = 1f;

        private float _activeTime;

        private float _restTime;

        public override void _Ready()
        {
            base._Ready();
            ResetShotQuota(int.MaxValue);
        }

        public override void _PhysicsProcess(double delta)
        {
            base._PhysicsProcess(delta);
            if (_activeTime > 0f)
            {
                _activeTime -= (float)delta;
                if (_activeTime <= 0f) _restTime = _restDuration;
            }
            if (_restTime > 0f) _restTime -= (float)delta;
        }

        public override void TryFire()
        {
            if (_restTime > 0f) return;
            if (_activeTime <= 0f) _activeTime = _activeDuration;
            if (!ReadyToFire) return;
            base.TryFire();
        }

        protected override void Fire(PackedScene prefab) =>
            ProjectilePool?.Rent(prefab, GlobalPosition, GetPlayerAngle());
    }
}
