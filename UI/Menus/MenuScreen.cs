using System.Collections.Generic;

using Godot;

using NighthalkCoven.TouhouFuujinroku.Global.Controllers;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus
{
    /// <summary>
    /// Applies shared focus feedback and maps mouse hover to keyboard and gamepad focus. Scene textures represent the focused state and each button starts with the configured unfocused tint.
    /// </summary>
    public abstract partial class MenuScreen : Control
    {
        #region Fields

        /// Button that receives focus when the menu opens, so keyboard and gamepad navigation work immediately.
        [Export] private TextureButton _initialFocusedButton;

        /// <summary>Seconds to reach the stretch peak.</summary>
        private const float StretchDuration = 0.06f;

        /// <summary>Seconds to settle into the focused resting scale.</summary>
        private const float SettleDuration = 0.14f;

        /// <summary>Seconds to return to the default scale and tint.</summary>
        private const float UnfocusDuration = 0.1f;

        /// <summary>
        /// Metadata key used to store the running tween on each button. Storing it on the node
        /// avoids a separate dictionary and needs no cleanup when the button is freed.
        /// </summary>
        private const string TweenMetaKey = "focus_tween";

        // Focus animation tuning. The stretch phase exaggerates the horizontal axis while squashing
        // the vertical one (squash & stretch), then settles into a slightly enlarged resting scale.

        /// <summary>Scale at the peak of the stretch phase: wider and flatter than the resting scale.</summary>
        private static readonly Vector2 StretchPeakScale = new(1.18f, 0.9f);

        /// <summary>Slightly enlarged scale a focused button settles into.</summary>
        private static readonly Vector2 FocusedRestScale = new(1.06f, 1.06f);

        /// <summary>
        /// Multiplicative tint of an unfocused button, with each RGB channel set to 0.3. Each channel scales the texture color:
        /// 1 keeps it unchanged, 0 turns it fully black. Must match the value stored in the scenes.
        /// </summary>
        private static readonly Color UnfocusedTint = new(0.3f, 0.3f, 0.3f);

        /// <summary>Tint of a focused button: white leaves the texture colors unchanged.</summary>
        private static readonly Color FocusedTint = Colors.White;

        /// <summary>
        /// Button currently displaying the focused visual state. The signal handlers take no arguments,
        /// so this field is how they know which button to animate.
        /// </summary>
        private BaseButton _focusedButton;
        private bool _settingInitialFocus;

        /// <summary>
        /// Buttons currently linked to the focus behavior. Kept so they can be unlinked symmetrically
        /// on exit, without depending on a new tree search.
        /// </summary>
        private readonly List<TextureButton> _registeredButtons = [];

        #endregion

        #region Godot

        public override void _Ready()
        {
            FocusInitialButton();
        }

        /// <summary>
        /// Registers authored buttons before readiness so derived menus can implement <c>_Ready</c> independently.
        /// </summary>
        public override void _EnterTree()
        {
            VisibilityChanged += FocusInitialButton;

            // owned: false also finds buttons inside instanced sub-scenes, which are not owned by this scene.
            foreach (Node node in FindChildren("*", nameof(TextureButton), recursive: true, owned: false))
            {
                if (node is TextureButton button)
                    RegisterButton(button);
            }
        }

        public override void _ExitTree()
        {
            VisibilityChanged -= FocusInitialButton;

            // Iterates backwards because UnregisterButton removes entries from the list.
            for (int i = _registeredButtons.Count - 1; i >= 0; i--)
                UnregisterButton(_registeredButtons[i]);

            _focusedButton = null;
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Registers runtime buttons for focus feedback. Set their initial <c>SelfModulate</c> to the unfocused tint before calling this method.
        /// </summary>
        protected void RegisterButton(TextureButton button)
        {
            if (_registeredButtons.Contains(button))
                return;

            button.FocusEntered += OnButtonFocusEntered;
            button.FocusExited += OnButtonFocusExited;
            button.MouseEntered += OnButtonMouseEntered;

            _registeredButtons.Add(button);
        }

        /// <summary>
        /// Unlinks a button from the focus behavior and restores its default scale and unfocused tint.
        /// Tolerates the button having been freed in the meantime.
        /// </summary>
        /// <param name="button">Button to unlink.</param>
        protected void UnregisterButton(TextureButton button)
        {
            if (!_registeredButtons.Remove(button))
                return;

            if (!IsInstanceValid(button))
                return;

            button.FocusEntered -= OnButtonFocusEntered;
            button.FocusExited -= OnButtonFocusExited;
            button.MouseEntered -= OnButtonMouseEntered;

            // Stops any running tween so a button that outlives the screen is not left scaled or lit up.
            KillTween(button);
            button.Scale = Vector2.One;
            button.SelfModulate = UnfocusedTint;
        }

        #endregion

        #region Private Methods

        private void FocusInitialButton()
        {
            if (!IsVisibleInTree() || _initialFocusedButton == null) return;

            // GrabFocus emits FocusEntered synchronously, including on pause menu reopen.
            _settingInitialFocus = true;
            try
            {
                _initialFocusedButton.GrabFocus();
            }
            finally
            {
                _settingInitialFocus = false;
            }
        }

        private void OnButtonFocusEntered()
        {
            // At focus_entered time the viewport already reports the new focus owner.
            if (GetViewport().GuiGetFocusOwner() is not BaseButton button)
                return;

            // Focus moved directly from another button: reset the previous one right away,
            // so two buttons are never displayed as focused at the same time.
            if (_focusedButton != null && _focusedButton != button)
                AnimateFocus(_focusedButton, focused: false);

            _focusedButton = button;

            if (_settingInitialFocus)
            {
                KillTween(button);
                button.SelfModulate = FocusedTint;
                button.PivotOffset = button.Size / 2f;
                button.Scale = FocusedRestScale;
                return;
            }

            MenuAudioController.Instance.PlayMenuSelectSFX();
            AnimateFocus(button, focused: true);
        }

        private void OnButtonFocusExited()
        {
            // The focus owner is unreliable while focus_exited is being emitted (it may still be
            // the old control, the new one, or null). Deferring the check to the end of the frame
            // lets focus settle first.
            Callable.From(ClearFocusedButtonIfLostFocus).CallDeferred();
        }

        private void OnButtonMouseEntered()
        {
            // Promote hover to focus so mouse and keyboard input share the same selection.
            if (GetHoveredButton() is BaseButton button)
                button.GrabFocus();
        }

        private void ClearFocusedButtonIfLostFocus()
        {
            if (_focusedButton == null || !IsInstanceValid(_focusedButton) || _focusedButton.HasFocus())
                return;

            AnimateFocus(_focusedButton, focused: false);
            _focusedButton = null;
        }

        private BaseButton GetHoveredButton() => GetViewport().GuiGetHoveredControl() as BaseButton;

        /// <summary>
        /// Applies tint immediately and replaces the existing scale tween to avoid competing updates during rapid focus changes.
        /// </summary>
        private static void AnimateFocus(BaseButton button, bool focused)
        {
            KillTween(button);

            button.SelfModulate = focused ? FocusedTint : UnfocusedTint;

            // Scales from the button center instead of the top-left corner. Updated on every
            // animation because the button size may have changed since the last one.
            button.PivotOffset = button.Size / 2f;

            // Binds the tween to the button so it stops automatically if the button is freed.
            Tween tween = button.CreateTween();
            button.SetMeta(TweenMetaKey, tween);

            if (focused)
            {
                tween.TweenProperty(button, "scale", StretchPeakScale, StretchDuration)
                     .SetTrans(Tween.TransitionType.Quad)
                     .SetEase(Tween.EaseType.Out);

                tween.TweenProperty(button, "scale", FocusedRestScale, SettleDuration)
                     .SetTrans(Tween.TransitionType.Back)
                     .SetEase(Tween.EaseType.Out);
            }
            else
            {
                tween.TweenProperty(button, "scale", Vector2.One, UnfocusDuration)
                     .SetTrans(Tween.TransitionType.Quad)
                     .SetEase(Tween.EaseType.Out);
            }
        }

        /// <summary>
        /// Stops the tween stored on the button before its scale is changed or animated again.
        /// </summary>
        private static void KillTween(BaseButton button)
        {
            if (!button.HasMeta(TweenMetaKey))
                return;

            Tween tween = button.GetMeta(TweenMetaKey).As<Tween>();
            if (tween != null && tween.IsValid())
                tween.Kill();
        }

        #endregion
    }
}
