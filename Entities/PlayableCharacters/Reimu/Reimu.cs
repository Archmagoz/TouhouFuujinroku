using Godot;

using TouhouFuujinroku.Interfaces;

namespace TouhouFuujinroku.Entities.PlayableCharacters.Reimu
{
	/// <summary>
	/// Reimu Hakurei. Provides her own sprite, weapon, and hitbox and implements the presentation
	/// hooks of <see cref="PlayableCharacter"/> with them.
	/// </summary>
	public partial class Reimu : PlayableCharacter
	{

		/// <summary>
		/// Passes the projectile pool to Reimu's weapon.
		/// </summary>
		/// <param name="projectilePool">The pool from which the weapon rents projectiles.</param>
		public void SetProjectilePool(IProjectilePool projectilePool) => _weapon.SetProjectilePool(projectilePool);
		/// <summary>Sprite that reflects movement direction and plays the death animation.</summary>
		[ExportGroup("Reimu")]
		[Export] private ReimuAnimatedSprite _sprite;

		/// <summary>Weapon fired by the shoot input and switched between normal and focus modes.</summary>
		[Export] private ReimuWeapon _weapon;

		/// <summary>Collision shape of the player, drawn only while focus is held so the hit area is visible.</summary>
		[Export] private ReimuHitbox _hitbox;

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

		/// <summary>
		/// Updates the sprite animation from horizontal movement input.
		/// </summary>
		/// <param name="horizontalInput">The signed horizontal movement input.</param>
		protected override void UpdatePresentation(float horizontalInput) =>
			_sprite.UpdateSprite(horizontalInput);

		/// <summary>
		/// Updates the weapon formation and hitbox indicator for the current focus state.
		/// </summary>
		/// <param name="focused">Whether focus mode is active.</param>
		/// <param name="delta">The elapsed physics time in seconds, used by the weapon formation update.</param>
		protected override void ApplyFocus(bool focused, double delta)
		{
			_weapon.ToggleFocusMode(focused, delta);
			_hitbox.SetFocused(focused);
		}

		/// <summary>
		/// Requests a shot from the weapon, which enforces its own cooldown.
		/// </summary>
		protected override void Fire() =>
			_weapon.TryFire();

		/// <summary>
		/// Applies the same modulation color to the sprite and weapon.
		/// </summary>
		/// <param name="tint">The color used to modulate both visuals.</param>
		protected override void ApplyTint(Color tint)
		{
			_sprite.Modulate = tint;
			_weapon.Modulate = tint;
		}
	}
}
