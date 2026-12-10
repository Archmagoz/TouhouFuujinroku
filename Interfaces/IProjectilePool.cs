using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Projectile;

namespace NighthalkCoven.TouhouFuujinroku.Interfaces
{

    /// <summary>
    /// Provides reusable projectiles and controls when they return to storage.
    /// </summary>
    public interface IProjectilePool
    {

        /// <summary>
        /// Activates a projectile at the requested position and angle.
        /// </summary>
        /// <param name="prefab">The scene whose root is a projectile.</param>
        /// <param name="position">The spawn position.</param>
        /// <param name="angle">The travel direction in radians.</param>
        /// <returns>The activated projectile, or <see langword="null"/> if a projectile cannot be provided.</returns>
        Projectile Rent(PackedScene prefab, Vector2 position, float angle);

        /// <summary>
        /// Deactivates a rented projectile and makes it available for reuse.
        /// </summary>
        /// <param name="projectile">The projectile to return to its owning pool.</param>
        void Return(Projectile projectile);

        /// <summary>
        /// Returns every currently rented projectile to the pool.
        /// </summary>
        void ReturnAll();
    }
}
