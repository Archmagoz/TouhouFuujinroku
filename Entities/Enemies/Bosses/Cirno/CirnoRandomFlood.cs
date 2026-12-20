using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Bosses.Cirno
{
    /// <summary>Cirno's chaotic spell: releases a dense ring of bullets with a changing random phase.</summary>
    [GlobalClass]
    public partial class CirnoRandomFlood : EnemyWeapon
    {
        #region Fields

        [ExportGroup("Flood Pattern")]
        [Export] private int _projectilesPerFlood = 30;

        [Export] private float _randomSpread = 0.35f;

        /// <summary>Each shot draws uniformly from the base projectile and these alternatives.</summary>
        [Export] private PackedScene[] _alternateProjectiles = [];

        private readonly RandomNumberGenerator _random = new();

        #endregion

        #region Godot

        public override void _Ready()
        {
            base._Ready();

            _random.Randomize();

            ResetShotQuota(int.MaxValue);
        }

        #endregion

        #region Protected Methods

        protected override void Fire(PackedScene prefab)
        {
            float phase = _random.RandfRange(0f, Mathf.Tau);
            for (int i = 0; i < _projectilesPerFlood; i++)
            {
                float angle = phase + Mathf.Tau * i / _projectilesPerFlood
                    + _random.RandfRange(-_randomSpread, _randomSpread);
                int index = _random.RandiRange(0, _alternateProjectiles.Length);
                PackedScene projectile = index == 0 ? prefab : _alternateProjectiles[index - 1] ?? prefab;
                ProjectilePool?.Rent(projectile, GlobalPosition, angle);
            }
        }

        #endregion
    }
}
