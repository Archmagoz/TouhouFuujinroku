using Godot;

using TouhouFuujinroku.Interfaces;

namespace TouhouFuujinroku.Entities.Enemies.GenericEnemies.Weapons
{
    /// <summary>
    /// Base class for self-contained enemy weapons.
    /// <para>
    /// A weapon owns all of its combat configuration (cadence, shot quota, bullet prefab, audio) and is
    /// composed directly into the enemy scene, so no runtime instantiation is needed. The owning enemy only
    /// calls <see cref="TryFire"/>; how a shot is actually fired is defined by each derived weapon type
    /// through <see cref="Fire"/>.
    /// </para>
    /// </summary>
    public abstract partial class EnemyWeapon : Node2D
    {
        /// <summary>
        /// Projectile scene passed to the firing pattern when a shot is accepted.
        /// </summary>
        [ExportGroup("Configuration")]
        [Export] private PackedScene _bulletPrefab;

        /// <summary>
        /// Total shots fired before this weapon goes silent. A value of 0 disables the weapon.
        /// </summary>
        [Export] private int _shotCount;

        /// <summary>
        /// Seconds between shots.
        /// </summary>
        [Export] private float _fireRate;

        /// <summary>
        /// Sound played on every shot. Required: <see cref="TryFire"/> assumes it is assigned.
        /// </summary>
        [ExportGroup("Components")]
        [Export] private AudioStreamPlayer2D _shotSound;

        /// <summary>
        /// Shots left in the quota. Initialized from <c>_shotCount</c> on spawn.
        /// </summary>
        private int _remainingShots;

        /// <summary>
        /// Seconds until the next shot is allowed. Starts at 0, so the first shot is available immediately.
        /// </summary>
        private float _cooldown;

        /// <summary>Projectile configured by the scene, exposed to firing patterns.</summary>
        protected PackedScene BulletPrefab => _bulletPrefab;

        /// <summary>Seconds between accepted firing calls.</summary>
        protected float FireRate => _fireRate;

        /// <summary>Audio configured for this weapon.</summary>
        protected AudioStreamPlayer2D ShotSound => _shotSound;

        /// <summary>True when a derived repeating weapon can accept a shot.</summary>
        protected bool ReadyToFire => _remainingShots > 0 && _cooldown <= 0f && _bulletPrefab != null;

        /// <summary>
        /// Gets the pool available to derived weapons when firing.
        /// </summary>
        protected IProjectilePool ProjectilePool { get; private set; }

        /// <summary>
        /// Assigns the pool used to rent projectiles.
        /// </summary>
        /// <param name="projectilePool">The pool from which the weapon rents projectiles.</param>
        public void SetProjectilePool(IProjectilePool projectilePool) => ProjectilePool = projectilePool;

        /// <summary>
        /// Initializes the remaining shot quota from the configured shot count.
        /// </summary>
        public override void _Ready()
        {
            _remainingShots = _shotCount;
        }

        /// <summary>
        /// Counts down the cooldown before the next shot.
        /// </summary>
        /// <param name="delta">The elapsed physics time in seconds.</param>
        public override void _PhysicsProcess(double delta)
        {
            if (_cooldown > 0f) _cooldown -= (float)delta;
        }

        /// <summary>
        /// Attempts to fire a shot. Silently does nothing while on cooldown, once the shot quota
        /// is exhausted, or if no bullet prefab is assigned.
        /// Intended to be called every frame from the owning enemy's <c>_PhysicsProcess</c>.
        /// </summary>
        public virtual void TryFire()
        {
            if (_remainingShots <= 0 || _cooldown > 0f || _bulletPrefab == null) return;

            _cooldown = _fireRate;
            _remainingShots--;
            _shotSound?.Play();
            Fire(_bulletPrefab);
        }

        /// <summary>Replaces the finite quota for weapons whose pattern repeats indefinitely.</summary>
        protected void ResetShotQuota(int amount) => _remainingShots = amount;

        /// <summary>Returns the player angle from the weapon, or straight down when no player is available.</summary>
        protected float GetPlayerAngle()
        {
            var player = GetTree().GetFirstNodeInGroup("player") as Node2D;
            return player == null ? Mathf.Pi / 2f : GlobalPosition.AngleToPoint(player.GlobalPosition);
        }

        /// <summary>
        /// Fires a single shot. The firing pattern (direction, spread, spawn position) is defined by each weapon type.
        /// </summary>
        /// <param name="prefab">The configured projectile scene used by the firing pattern.</param>
        protected abstract void Fire(PackedScene prefab);
    }
}
