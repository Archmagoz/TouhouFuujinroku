using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>Repeats fire for a configurable duration.</summary>
    [GlobalClass]
    public partial class MachineGun : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Firing Cycle")]
        [Export] private float _activeDuration = 2f;

        [Export] private float _restDuration = 1f;

        private float _activeTime;

        private float _restTime;

        #endregion

        #region Godot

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

        #endregion

        #region Public Methods

        public override void TryFire()
        {
            if (_restTime > 0f || !ReadyToFire) return;
            if (_activeTime <= 0f) _activeTime = _activeDuration;
            base.TryFire();
        }

        #endregion

        #region Protected Methods

        protected override void Fire(PackedScene prefab) =>
            ProjectilePool?.Rent(prefab, GlobalPosition, GetPlayerAngle());

        #endregion
    }
}
