using Godot;

using NighthalkCoven.TouhouFuujinroku.Components;
using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Weapons;
using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Enemies.GenericEnemies
{
    /// <summary>
    /// Follows a trajectory supplied by the wave director. Each enemy scene configures its weapon, health, speed and hit feedback through exports.
    /// </summary>
    public abstract partial class GenericEnemy : Area2D, IDamageable, IScoreable
    {
        #region Fields

        /// <summary>
        /// Points awarded to the player on death. Each variant declares its own value directly in the scene.
        /// </summary>
        [ExportGroup("Scoring")]
        [Export] private long _pointValue;

        /// <summary>
        /// Weapon node composed directly into this scene — configured entirely on the weapon side.
        /// </summary>
        [ExportGroup("Combat Components")]
        [Export] private EnemyWeapon _weapon;

        /// <summary>Sprite that plays the movement visuals and the "death" animation.</summary>
        [Export] private AnimatedSprite2D _sprite;

        /// <summary>Health state. Its Death signal drives <see cref="OnDeath"/>.</summary>
        [Export] private HealthComponent _health;

        /// <summary>Source of the movement speed, in path pixels per second.</summary>
        [Export] private SpeedComponent _speed;

        /// <summary>
        /// Blinks the sprite on every hit that does not kill the enemy. Optional: variants without it
        /// simply give no hit feedback.
        /// </summary>
        [Export] private DamageFlashComponent _damageFlash;

        /// <summary>Points awarded to the player on death.</summary>
        public long PointValue => _pointValue;

        /// <summary>
        /// PathFollow2D owned exclusively by this enemy, created by the spawner together with its Path2D.
        /// Freed alongside the enemy on despawn or death.
        /// </summary>
        private PathFollow2D _pathFollow;

        /// <summary>
        /// Locks movement and firing during the death animation. Set when the Death signal is handled.
        /// </summary>
        private bool _dying;

        #endregion

        #region Signals and Events

        /// <summary>
        /// Raised once on death, carrying the point value. Subscribed to by score listeners (e.g. the HUD).
        /// Not raised when the enemy despawns by reaching the end of its path.
        /// </summary>
        [Signal] public delegate void DiedEventHandler(long points);

        #endregion

        #region Godot

        public override void _PhysicsProcess(double delta)
        {
            if (_dying) return;

            HandleMovement(delta);
            _weapon.TryFire();
        }

        #endregion

        #region Public Methods

        public void SetProjectilePool(IProjectilePool projectilePool) =>
            _weapon.SetProjectilePool(projectilePool);

        /// <summary>
        /// Flashes only on nonfatal hits. The synchronous health signal starts the death animation before this method returns.
        /// </summary>
        public void ApplyDamage(int amount)
        {
            _health.ApplyDamage(amount);

            if (!_dying && _damageFlash != null)
                _damageFlash.Flash();
        }

        /// <summary>
        /// Assigns the trajectory this enemy follows and snaps it to the starting point.
        /// The PathFollow2D must already be inside the scene tree and owned exclusively by this enemy.
        /// Called by the spawner immediately after instantiation.
        /// </summary>
        /// <param name="pathFollow">Exclusive PathFollow2D whose Path2D parent holds the trajectory curve.</param>
        public void SetPath(PathFollow2D pathFollow)
        {
            _pathFollow = pathFollow;
            _pathFollow.Progress = 0f;
            GlobalPosition = _pathFollow.GlobalPosition;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Awards points before starting the death animation. The wave director tracks the enemy until the animation finishes and the node leaves the tree.
        /// </summary>
        private void OnDeath()
        {
            _dying = true;
            _pathFollow?.QueueFree();

            EmitSignal(SignalName.Died, PointValue);

            _sprite.Play("death");
            _sprite.AnimationFinished += QueueFree;
        }

        private void HandleMovement(double delta)
        {
            if (_pathFollow == null) return;

            _pathFollow.Progress += _speed.CurrentSpeed * (float)delta;
            GlobalPosition = _pathFollow.GlobalPosition;

            if (_pathFollow.ProgressRatio >= 1f)
            {
                _pathFollow.QueueFree();
                QueueFree();
            }
        }

        #endregion
    }
}
