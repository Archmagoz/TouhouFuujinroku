using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses.Cirno
{
    /// <summary>Cirno's aimed multi-row shotgun: several horizontal rows fan out toward the player.</summary>
    [GlobalClass]
    public partial class CirnoShotgun : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Spread Pattern")]
        [Export] private int _rows = 3;

        [Export] private int _roundsPerRow = 7;

        [Export] private float _spread = 0.8f;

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
            float aim = GetPlayerAngle();
            for (int row = 0; row < _rows; row++)
            {
                float rowOffset = (row - (_rows - 1) / 2f) * 0.16f;
                for (int round = 0; round < _roundsPerRow; round++)
                {
                    float progress = _roundsPerRow == 1 ? 0.5f : (float)round / (_roundsPerRow - 1);
                    float angle = aim + rowOffset + Mathf.Lerp(-_spread, _spread, progress);
                    ProjectilePool?.Rent(prefab, GlobalPosition, angle);
                }
            }
        }

        #endregion
    }
}
