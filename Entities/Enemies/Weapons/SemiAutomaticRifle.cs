using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>Fires aimed bursts with a configurable rest between bursts.</summary>
    [GlobalClass]
    public partial class SemiAutomaticRifle : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Burst Pattern")]
        [Export] private int _roundsPerBurst = 5;

        [Export] private float _burstRest = 1.25f;

        private int _roundsFired;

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
            if (_restTime > 0f) _restTime -= (float)delta;
        }

        #endregion

        #region Public Methods

        public override void TryFire()
        {
            if (_restTime > 0f) return;
            if (!ReadyToFire) return;
            base.TryFire();
            _roundsFired++;
            if (_roundsFired >= _roundsPerBurst)
            {
                _roundsFired = 0;
                _restTime = _burstRest;
            }
        }

        #endregion

        #region Protected Methods

        protected override void Fire(PackedScene prefab) =>
            ProjectilePool?.Rent(prefab, GlobalPosition, GetPlayerAngle());

        #endregion
    }
}
