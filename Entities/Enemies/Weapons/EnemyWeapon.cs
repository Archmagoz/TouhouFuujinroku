using Godot;

using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons
{
    /// <summary>
    /// Owns the cooldown and shot quota. The owning enemy calls <see cref="TryFire"/> and derived weapons define the projectile pattern in <see cref="Fire"/>.
    /// </summary>
    public abstract partial class EnemyWeapon : Node2D
    {
        #region Fields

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

        /// <summary>Seconds of active processing before the first shot.</summary>
        [Export(PropertyHint.Range, "0,10,0.05,or_greater")] private float _initialFireDelay = 0.5f;

        /// <summary>
        /// Optional audio player used by the default shot playback.
        /// </summary>
        [ExportGroup("Shot Audio")]
        [Export] private AudioStreamPlayer2D _shotSound;

        /// <summary>Projectile configured by the scene, exposed to firing patterns.</summary>
        protected PackedScene BulletPrefab => _bulletPrefab;

        /// <summary>Seconds between accepted firing calls.</summary>
        protected float FireRate => _fireRate;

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
        /// Seconds until the next shot is allowed.
        /// </summary>
        private float _cooldown;

        #endregion

        #region Godot

        public override void _Ready()
        {
            _remainingShots = _shotCount;
            _cooldown = _initialFireDelay;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_cooldown > 0f) _cooldown -= (float)delta;
        }

        #endregion

        #region Public Methods

        public void SetProjectilePool(IProjectilePool projectilePool) => ProjectilePool = projectilePool;

        /// <summary>
        /// Consumes one unit of the shot quota and starts the cooldown only when the weapon can fire.
        /// </summary>
        public virtual void TryFire()
        {
            if (!ReadyToFire) return;

            _cooldown = _fireRate;
            _remainingShots--;
            _shotSound?.Play();
            Fire(_bulletPrefab);
        }

        #endregion

        #region Protected Methods

        /// <summary>Replaces the finite quota for weapons whose pattern repeats indefinitely.</summary>
        protected void ResetShotQuota(int amount) => _remainingShots = amount;

        /// <summary>Returns the player angle from the weapon, or straight down when no player is available.</summary>
        protected float GetPlayerAngle()
        {
            Node2D player = GetTree().GetFirstNodeInGroup("player") as Node2D;
            return player == null ? Mathf.Pi / 2f : GlobalPosition.AngleToPoint(player.GlobalPosition);
        }

        protected abstract void Fire(PackedScene prefab);

        #endregion
    }
}
