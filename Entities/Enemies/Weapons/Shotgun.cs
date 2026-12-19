using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>Fires an evenly spaced fan centered on the player's position.</summary>
    public partial class Shotgun : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Spread Pattern")]
        [Export(PropertyHint.Range, "1,32,1")] private int _projectilesPerShot = 5;

        /// <summary>Total angle between the outermost projectiles, in degrees.</summary>
        [Export(PropertyHint.Range, "0,180,0.1,suffix:°")] private float _spreadDegrees = 43.6f;

        #endregion

        #region Protected Methods

        protected override void Fire(PackedScene prefab)
        {
            float aim = GetPlayerAngle();
            float halfSpread = Mathf.DegToRad(_spreadDegrees) * 0.5f;

            for (int index = 0; index < _projectilesPerShot; index++)
            {
                float progress = _projectilesPerShot == 1 ? 0.5f : (float)index / (_projectilesPerShot - 1);
                float angle = aim + Mathf.Lerp(-halfSpread, halfSpread, progress);
                ProjectilePool?.Rent(prefab, GlobalPosition, angle);
            }
        }

        #endregion
    }
}
