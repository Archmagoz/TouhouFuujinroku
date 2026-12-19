using Godot;

using NighthalkCoven.TouhouFuujinroku.Entities.Enemies.Spawning;
using NighthalkCoven.TouhouFuujinroku.Entities.Projectiles;

namespace NighthalkCoven.TouhouFuujinroku.Levels.Tools
{
    /// <summary>
    /// Coordinates the screen flash and playfield cleanup. The player handles its own respawn position.
    /// </summary>
    [GlobalClass]
    public partial class PlayfieldClearer : CanvasLayer
    {
        #region Fields

        [ExportGroup("Playfield Nodes")]
        [Export] private WaveDirector _waveDirector;

        /// <summary>
        /// Pool whose active projectiles are returned on either clear.
        /// </summary>
        [Export] private ProjectilePool _projectilePool;

        /// <summary>
        /// Color of the flash. Its alpha channel is ignored.
        /// </summary>
        [ExportGroup("Flash Overlay")]
        [Export] private Color _flashColor = Colors.White;

        /// <summary>
        /// Maximum opacity of the flash, from 0 (invisible) to 1 (fully opaque).
        /// </summary>
        [Export(PropertyHint.Range, "0,1,0.05")] private float _peakAlpha = 0.85f;

        /// <summary>
        /// Seconds to reach the peak opacity.
        /// </summary>
        [Export] private float _fadeInDuration = 0.05f;

        /// <summary>
        /// Seconds to fade back to transparent.
        /// </summary>
        [Export] private float _fadeOutDuration = 0.5f;

        /// <summary>
        /// Overlay layer: above gameplay and HUD, below the scene transition fade (128).
        /// </summary>
        private const int OverlayLayerIndex = 100;

        /// <summary>
        /// Full-screen rectangle whose opacity is animated.
        /// </summary>
        private ColorRect _overlay;

        /// <summary>
        /// Current flash animation, retained so a new flash can restart it cleanly.
        /// </summary>
        private Tween _tween;

        #endregion

        #region Godot

        public override void _Ready()
        {
            Layer = OverlayLayerIndex;

            BuildOverlay();
        }

        public override void _ExitTree()
        {
            _tween?.Kill();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Restarts the overlay animation from zero opacity when called during an active flash.
        /// </summary>
        public void Flash()
        {
            _tween?.Kill();

            _overlay.Color = new Color(_flashColor, 0f);
            _overlay.Visible = true;

            _tween = CreateTween();

            _tween.TweenProperty(
                _overlay,
                "color:a",
                _peakAlpha,
                _fadeInDuration
            );

            _tween.TweenProperty(
                _overlay,
                "color:a",
                0f,
                _fadeOutDuration
            )
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);

            _tween.TweenCallback(
                Callable.From(() => _overlay.Visible = false)
            );
        }

        /// <summary>
        /// Flashes the screen, cancels pending spawns in the current wave and removes active enemies
        /// and projectiles so the player can respawn without facing the same attack.
        /// </summary>
        public void ClearWaveAndProjectiles() => ClearWithFlash(clearWave: true);

        /// <summary>
        /// Flashes the screen and returns all active projectiles to the pool. This clears lingering
        /// shots after a boss defeat while preserving active enemies and the wave schedule.
        /// </summary>
        public void ClearProjectilesOnly() => ClearWithFlash(clearWave: false);

        #endregion

        #region Private Methods

        private void ClearWithFlash(bool clearWave)
        {
            Flash();
            // Death signals can arrive while Godot is flushing physics queries. Defer collision changes until it finishes.
            Callable.From(() =>
            {
                if (clearWave)
                {
                    _waveDirector.CancelCurrentWave();
                    _waveDirector.ClearEnemies();
                }

                _projectilePool?.ReturnAll();
            }).CallDeferred();
        }

        private void BuildOverlay()
        {
            _overlay = new ColorRect
            {
                Name = "FlashRect",
                Color = new Color(_flashColor, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };

            _overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);

            AddChild(_overlay);
        }

        #endregion
    }
}
