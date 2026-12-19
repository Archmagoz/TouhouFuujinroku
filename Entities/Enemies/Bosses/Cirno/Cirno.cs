using Godot;

using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses.Cirno
{
    /// <summary>Cirno boss controller that alternates between her two spell patterns.</summary>
    [GlobalClass]
    public partial class Cirno : Boss
    {
        #region Fields

        [ExportGroup("Attack Weapons")]
        [Export] private CirnoShotgun _shotgun;

        [Export] private CirnoRandomFlood _randomFlood;

        [ExportGroup("Attack Cycle")]
        [Export] private float _shotgunDuration = 8f;

        [Export] private float _floodDuration = 4f;

        [ExportGroup("Movement")]
        [Export] private float _horizontalRange = 150f;

        [Export] private float _movementSpeed = 1.2f;

        private float _attackTime;

        private float _movementTime;

        private bool _flooding;

        #endregion

        #region Public Methods

        public override void SetProjectilePool(IProjectilePool projectilePool)
        {
            _shotgun.SetProjectilePool(projectilePool);
            _randomFlood.SetProjectilePool(projectilePool);
        }

        #endregion

        #region Protected Methods

        protected override void HandleMovement(float elapsed)
        {
            _movementTime += elapsed * _movementSpeed;
            GlobalPosition = new Vector2(
                StartingPosition.X + Mathf.Sin(_movementTime) * _horizontalRange,
                StartingPosition.Y
            );
        }

        protected override void HandleAttacks(float elapsed)
        {
            _attackTime += elapsed;
            if (!_flooding && _attackTime >= _shotgunDuration)
            {
                _flooding = true;
                _attackTime = 0f;
            }
            else if (_flooding && _attackTime >= _floodDuration)
            {
                _flooding = false;
                _attackTime = 0f;
            }

            if (_flooding) _randomFlood.TryFire();
            else _shotgun.TryFire();
        }

        #endregion
    }
}
