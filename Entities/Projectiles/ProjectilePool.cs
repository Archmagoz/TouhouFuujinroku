using System.Collections.Generic;

using Godot;

using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.Projectiles
{
    /// <summary>
    /// Reuses projectiles by prefab. Active and inactive instances are children of the pool so Godot releases both during level teardown.
    /// </summary>
    [GlobalClass]
    public partial class ProjectilePool : Node, IProjectilePool
    {
        #region Fields

        private Rect2 _cullBounds;

        /// <summary>
        /// Inactive instances grouped by prefab to preserve each projectile type.
        /// </summary>
        private readonly Dictionary<PackedScene, Queue<Projectile>> _pools = [];

        /// <summary>
        /// Every projectile currently rented out. Guards <see cref="Return"/> against being called
        /// more than once for the same instance (double-return).
        /// </summary>
        private readonly HashSet<Projectile> _rented = [];

        /// <summary>
        /// Guards <see cref="Rent"/> against being called outside a level context.
        /// </summary>
        private bool _initialized;

        #endregion

        #region Public Methods

        /// <summary>
        /// Marks the pool as ready to serve projectiles. Calls <see cref="Clear"/> first,
        /// so re-entering a level starts from a clean state.
        /// </summary>
        /// <param name="playfield">World bounds shared with the wave director.</param>
        /// <param name="prewarm">
        /// Prefab and count pairs instantiated immediately to avoid first-use stutter. Optional.
        /// </param>
        public void Initialize(Rect2 playfield, IEnumerable<KeyValuePair<PackedScene, int>> prewarm = null)
        {
            Clear();
            // Allow shots from enemies entering just outside the field.
            _cullBounds = playfield.Grow(96f);
            _initialized = true;

            if (prewarm == null) return;

            foreach ((PackedScene prefab, int count) in prewarm)
            {
                if (prefab == null || count <= 0) continue;

                for (int i = 0; i < count; i++)
                {
                    Projectile projectile = CreateProjectile(prefab);
                    if (projectile == null) break;

                    Return(projectile);
                }
            }
        }

        /// <summary>
        /// Frees every projectile node, both active and pooled, then resets the pool state.
        /// Safe to call mid-level: <c>GetChildren()</c> also covers nodes currently rented out
        /// (which are outside any queue).
        /// </summary>
        public void Clear()
        {
            foreach (Node child in GetChildren())
                child.QueueFree();

            _pools.Clear();
            _rented.Clear();
            _initialized = false;
        }

        /// <summary>
        /// Pops or creates a projectile, re-enables all its systems, and initializes its position and angle.
        /// </summary>
        /// <param name="prefab">Projectile scene to rent. Its root node must be a <see cref="Projectile"/>.</param>
        /// <param name="position">Spawn position of the projectile.</param>
        /// <param name="angle">Travel direction in radians.</param>
        /// <returns>
        /// The activated projectile, or null (with a warning) if called outside an active level
        /// or if the prefab could not be instantiated as a <see cref="Projectile"/>.
        /// </returns>
        public Projectile Rent(PackedScene prefab, Vector2 position, float angle)
        {
            if (!_initialized)
            {
                GD.PushWarning("ProjectilePool.Rent: called outside an active level — returning null.");
                return null;
            }

            Projectile projectile = GetOrCreate(prefab);
            if (projectile == null) return null;

            _rented.Add(projectile);

            projectile.Initialize(position, angle, _cullBounds);
            SetProjectileActive(projectile, true);

            return projectile;
        }

        /// <summary>
        /// Disables all projectile systems and re-enqueues the projectile for reuse.
        /// The node stays in the tree as a child of this pool: it is never reparented or freed.
        /// Duplicate returns and projectiles created outside the pool are rejected with a diagnostic.
        /// </summary>
        /// <param name="projectile">Projectile to give back to the pool.</param>
        public void Return(Projectile projectile)
        {
            if (projectile.Prefab == null)
            {
                GD.PushError("ProjectilePool.Return: projectile has no Prefab reference — " +
                             "was it created outside the pool?");
                return;
            }

            // A duplicate queue entry would let two callers rent the same active projectile.
            if (!_rented.Remove(projectile))
            {
                GD.PushWarning("ProjectilePool.Return: projectile was already returned — ignoring duplicate call.");
                return;
            }

            SetProjectileActive(projectile, false);

            if (!_pools.TryGetValue(projectile.Prefab, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>();
                _pools[projectile.Prefab] = queue;
            }

            queue.Enqueue(projectile);
        }

        /// <summary>
        /// Returns every projectile currently in flight to the pool, e.g. to clear the screen.
        /// Must not run inside a physics callback such as <c>area_entered</c>, because the engine blocks disabling
        /// collision there. When reacting to a collision, defer the call (<c>CallDeferred</c>).
        /// </summary>
        public void ReturnAll()
        {
            // Snapshot the rented set because Return removes entries from it.
            foreach (Projectile projectile in new List<Projectile>(_rented))
                Return(projectile);
        }

        #endregion

        #region Private Methods

        private Projectile GetOrCreate(PackedScene prefab)
        {
            if (_pools.TryGetValue(prefab, out Queue<Projectile> queue) && queue.Count > 0)
                return queue.Dequeue();

            return CreateProjectile(prefab);
        }

        /// <summary>
        /// Instantiates a node, verifies its root is a <see cref="Projectile"/>, stamps its prefab reference,
        /// and adopts it as a permanent child in a disabled state.
        /// The caller is responsible for enqueuing it via <see cref="Return"/> or activating it via <see cref="Rent"/>.
        /// </summary>
        /// <param name="prefab">Projectile scene to instantiate.</param>
        /// <returns>The new disabled projectile, or null (with an error) if the root node is not a <see cref="Projectile"/>.</returns>
        private Projectile CreateProjectile(PackedScene prefab)
        {
            Node node = prefab.Instantiate();

            if (node is not Projectile projectile)
            {
                node.QueueFree();
                GD.PushError($"ProjectilePool: prefab root is not a Projectile — got {node.GetType().Name}. " +
                             "Verify the scene's root node type and attached script.");
                return null;
            }

            projectile.Prefab = prefab;
            projectile.Pool = this;

            // Mark new projectiles as rented so prewarming can return them through the normal pool path.
            _rented.Add(projectile);

            // Attach the node before changing its processing state.
            AddChild(projectile);
            SetProjectileActive(projectile, false);
            return projectile;
        }

        /// <summary>
        /// Toggles every system that would let a disabled projectile affect the simulation:
        /// visibility, per-frame callbacks, and both collision roles.
        /// </summary>
        /// <param name="projectile">Projectile to enable or disable.</param>
        /// <param name="active">True to enable all systems, false to disable them.</param>
        private void SetProjectileActive(Projectile projectile, bool active)
        {
            projectile.Visible = active;
            projectile.SetProcess(active);
            projectile.SetPhysicsProcess(active);
            projectile.Monitoring = active;
            projectile.Monitorable = active;
        }

        #endregion
    }
}
