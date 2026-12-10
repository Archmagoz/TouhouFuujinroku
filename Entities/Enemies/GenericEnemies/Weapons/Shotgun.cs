using Godot;

using System.Collections.Generic;

using TouhouFuujinroku.Entities.Projectile;

namespace TouhouFuujinroku.Entities.Enemies.GenericEnemies.Weapons
{
	/// <summary>
	/// Spread-shot weapon that fires one projectile per <see cref="Marker2D"/> child in a single salvo.
	/// <para>
	/// Markers define shot directions only; every projectile spawns at the weapon's origin.
	/// Spread patterns are authored in the scene by placing markers, with no code changes needed.
	/// </para>
	/// </summary>
	public partial class Shotgun : EnemyWeapon
	{
		protected override void Fire(PackedScene prefab)
		{
			foreach (var (position, angle) in GetFireData())
				ProjectilePool?.Rent(prefab, position, angle);
		}

		private IEnumerable<(Vector2 position, float angle)> GetFireData()
		{
			foreach (var child in GetChildren())
				if (child is Marker2D marker)
					yield return (GlobalPosition, marker.Position.Angle());
		}
	}
}
