using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>Generic rotating ring that adds a small angle offset on every salvo.</summary>
    [GlobalClass]
    public partial class SpiralWeapon : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Spiral Pattern")]
        [Export] private int _projectilesPerSalvo = 6;

        [Export] private float _angleStep = 0.22f;

        private float _rotation;

        #endregion

        #region Godot

        public override void _Ready()
        {
            base._Ready();
            ResetShotQuota(int.MaxValue);
        }

        #endregion

        #region Protected Methods

        protected override void Fire(PackedScene prefab)
        {
            float center = GetPlayerAngle() + _rotation;
            for (int i = 0; i < _projectilesPerSalvo; i++)
            {
                float angle = center + Mathf.Tau * i / _projectilesPerSalvo;
                ProjectilePool?.Rent(prefab, GlobalPosition, angle);
            }
            _rotation += _angleStep;
        }

        #endregion
    }
}
