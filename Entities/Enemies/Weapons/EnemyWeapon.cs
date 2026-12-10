using Godot;

using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>
    /// Owns the cooldown and shot quota. The owning enemy calls <see cref="TryFire"/> and derived weapons define the projectile pattern in <see cref="Fire"/>.
    /// </summary>
    public abstract partial class EnemyWeapon : Node2D
    {
        /// <summary>
        /// Projectile scene passed to the firing pattern when a shot is accepted.
        /// </summary>
        [ExportGroup("Firing")]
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
        /// Optional audio player used by the default shot playback.
        /// </summary>
        [ExportGroup("Shot Audio")]
        [Export] private AudioStreamPlayer2D _shotSound;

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
        /// Shots left in the quota. Initialized from <c>_shotCount</c> on spawn.
        /// </summary>
        private int _remainingShots;

        /// <summary>
        /// Seconds until the next shot is allowed. Starts at 0, so the first shot is available immediately.
        /// </summary>
        private float _cooldown;

        public void SetProjectilePool(IProjectilePool projectilePool) => ProjectilePool = projectilePool;

        public override void _Ready()
        {
            _remainingShots = _shotCount;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_cooldown > 0f) _cooldown -= (float)delta;
        }

        /// <summary>
        /// Consumes one unit of the shot quota and starts the cooldown only when the weapon can fire.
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

        protected abstract void Fire(PackedScene prefab);
    }
}
