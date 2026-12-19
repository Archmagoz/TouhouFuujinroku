using Godot;

namespace NighthalkCoven.TouhouFuujinroku.Entities.PlayableCharacters.Reimu
{
    /// <summary>
    /// The player's collision shape, able to draw itself. While focus mode is active the shape is drawn over
    /// the character, so the player can see exactly which area gets hit, as in the classic shoot 'em ups:
    /// a white dot with a bold red border. It fades in when focus starts and fades out when it ends.
    /// <para>
    /// The white core is the real collision shape, and the red border is drawn outside it, so the core
    /// is always what actually hurts. The styled look needs a <see cref="CircleShape2D"/>; any other shape
    /// falls back to a plain fill with the core color.
    /// </para>
    /// <para>
    /// It never reads input. <see cref="Reimu"/> owns the focus state and pushes it through
    /// <see cref="SetFocused"/>, which is safe to call every frame. Hiding the node only affects drawing:
    /// the collision shape itself is never disabled.
    /// </para>
    /// </summary>
    public partial class ReimuHitbox : CollisionShape2D
    {
        #region Fields

        /// <summary>Color of the core, which matches the real collision shape.</summary>
        [ExportGroup("Appearance")]
        [Export] public Color FillColor { get; private set; } = Colors.White;

        [Export] public Color BorderColor { get; private set; } = new(1f, 0.1f, 0.1f);

        /// <summary>Thickness of the border in pixels, measured outward from the collision shape's edge.</summary>
        [Export(PropertyHint.Range, "0,8,0.25")] public float BorderThickness { get; private set; } = 2f;

        /// <summary>Seconds to fade in and out when focus starts or ends.</summary>
        [ExportGroup("Animation")]
        [Export] public float FadeDuration { get; private set; } = 0.1f;

        /// <summary>Whether focus mode is active, meaning the shape is shown or fading in.</summary>
        private bool _focused;

        /// <summary>Current fade animation, retained so a new one can take over from the current opacity.</summary>
        private Tween _tween;

        #endregion

        #region Godot

        public override void _Ready() =>
            HideImmediately();

        /// <summary>
        /// Draws the indicator for the configured collision shape, if present.
        /// </summary>
        public override void _Draw()
        {
            // Always draws: visibility and opacity are controlled by the fade, not by the focus flag,
            // so the shape stays on screen while it fades out.
            if (Shape == null) return;

            if (Shape is CircleShape2D circle)
                DrawCircleHitbox(circle.Radius);
            else
                Shape.Draw(GetCanvasItem(), FillColor);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Fades the drawn shape in or out. Does nothing if the state is unchanged, so it can be called
        /// every frame. An interrupted fade continues from the current opacity instead of jumping.
        /// </summary>
        /// <param name="focused">True while focus mode is held.</param>
        public void SetFocused(bool focused)
        {
            if (focused == _focused) return;

            _focused = focused;
            _tween?.Kill();
            _tween = CreateTween();

            if (focused)
            {
                Visible = true;
                _tween.TweenProperty(this, "modulate:a", 1f, FadeDuration);
            }
            else
            {
                _tween.TweenProperty(this, "modulate:a", 0f, FadeDuration);
                _tween.TweenCallback(Callable.From(Conceal));
            }
        }

        /// <summary>
        /// Hides the shape instantly, without a fade, and clears the focus state.
        /// Used when the player dies, since the rest of the character disappears at once too.
        /// </summary>
        public void HideImmediately()
        {
            _tween?.Kill();
            _focused = false;
            Modulate = new Color(Modulate, 0f);
            Conceal();
        }

        #endregion

        #region Private Methods

        private void Conceal() =>
            Visible = false;

        /// <summary>
        /// Draws the dot: a larger border-colored disc first, then the core on top, so only a ring of
        /// <see cref="BorderThickness"/> pixels remains visible around the core.
        /// </summary>
        /// <param name="radius">Radius of the collision circle, which becomes the radius of the core.</param>
        private void DrawCircleHitbox(float radius)
        {
            DrawCircle(Vector2.Zero, radius + BorderThickness, BorderColor);
            DrawCircle(Vector2.Zero, radius, FillColor);
        }

        #endregion
    }
}
