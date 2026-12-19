using Godot;

using NighthalkCoven.TouhouFuujinroku.Interfaces;

namespace NighthalkCoven.TouhouFuujinroku.Entities.PlayableCharacters.Reimu
{
    /// <summary>
    /// Reimu Hakurei. Provides her own sprite, weapon, and hitbox and implements the presentation
    /// hooks of <see cref="PlayableCharacter"/> with them.
    /// </summary>
    public partial class Reimu : PlayableCharacter
    {
        #region Fields

        /// <summary>Sprite that reflects movement direction and plays the death animation.</summary>
        [ExportGroup("Character Nodes")]
        [Export] private ReimuAnimatedSprite _sprite;

        /// <summary>Weapon fired by the shoot input and switched between normal and focus modes.</summary>
        [Export] private ReimuWeapon _weapon;

        private ReimuHitbox _hitbox;

        #endregion

        #region Godot

        public override void _Ready()
        {
            base._Ready();
            _hitbox = GetNode<ReimuHitbox>("ReimuHitbox");
        }

        #endregion

        #region Public Methods

        /// <inheritdoc/>
        public override void SetProjectilePool(IProjectilePool projectilePool) =>
            _weapon.SetProjectilePool(projectilePool);

        #endregion

        #region Protected Methods

        /// <summary>
        /// Hides the sprite, weapon, and hitbox indicator immediately.
        /// </summary>
        protected override void OnDeathPresentation()
        {
            _sprite.SetVisible(false);
            _weapon.SetVisible(false);
            _hitbox.HideImmediately();
        }

        /// <summary>
        /// Shows the sprite and weapon, restores the neutral pose, and snaps the weapon into formation.
        /// </summary>
        protected override void OnRespawnPresentation()
        {
            _sprite.SetVisible(true);
            _weapon.SetVisible(true);
            // Clears the death pose now instead of waiting a frame for the input-driven update.
            _sprite.UpdateSprite(0f);
            _weapon.SnapFormation();
        }

        protected override void UpdatePresentation(float horizontalInput) =>
            _sprite.UpdateSprite(horizontalInput);

        protected override void ApplyFocus(bool focused, double delta)
        {
            _weapon.ToggleFocusMode(focused, delta);
            _hitbox.SetFocused(focused);
        }

        protected override void Fire() =>
            _weapon.TryFire();

        protected override void ApplyTint(Color tint)
        {
            _sprite.Modulate = tint;
            _weapon.Modulate = tint;
        }

        #endregion
    }
}
