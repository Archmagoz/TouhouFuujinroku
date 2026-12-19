using System.Collections.Generic;

using Godot;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus.OptionsMenu
{
    /// <summary>
    /// Uses child sprite order from units upward. Frames 0 through 9 contain the bright digits. Missing dim frames fall back to a tint.
    /// </summary>
    [GlobalClass]
    public partial class DigitDisplay : Node2D
    {
        #region Fields

        /// <summary>
        /// Number of digits, counted from the units, that are always visible. Digits beyond this count are hidden
        /// while they would be a leading zero. With 2, 5 is shown as "05", 50 as "50" and 100 as "100".
        /// </summary>
        [ExportGroup("Digit Layout")]
        [Export(PropertyHint.Range, "1,9,1")] private int _minimumVisibleDigits = 1;

        /// <summary>
        /// Frame offset from a bright digit to its dimmed counterpart. 10 when the dim row sits right below the
        /// bright row in a strip with Vframes = 2. 0 means the strip has no dim row, so the dimmed look is
        /// produced with <c>_dimTint</c>. A frame outside the strip is treated the same way.
        /// </summary>
        [ExportGroup("Unfocused Appearance")]
        [Export] private int _dimFrameOffset = 10;

        /// <summary>
        /// Multiplicative tint applied to the value digits so they match the darker look of the button.
        /// Each channel scales the texture color: 1 keeps it unchanged, 0 turns it fully black.
        /// </summary>
        [Export] private Color _dimTint = new(0.2f, 0.2f, 0.2f);

        /// <summary>
        /// Digit sprites indexed by decimal place: index 0 shows the units digit.
        /// </summary>
        private Sprite2D[] _digits = [];

        /// <summary>Value currently displayed.</summary>
        private int _value;

        /// <summary>True for the bright look, false for the dimmed one.</summary>
        private bool _highlighted;

        #endregion

        #region Godot

        public override void _Ready()
        {
            List<Sprite2D> digits = new List<Sprite2D>();

            foreach (Node child in GetChildren())
                if (child is Sprite2D sprite)
                    digits.Add(sprite);

            _digits = digits.ToArray();

            if (_digits.Length == 0)
                GD.PushWarning("DigitDisplay: no Sprite2D children found, nothing will be displayed.");

            Render();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Clamps the input to the range representable by the configured digit sprites.
        /// </summary>
        public void SetValue(int value)
        {
            _value = value;
            Render();
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlighted = highlighted;
            Render();
        }

        #endregion

        #region Private Methods

        private void Render()
        {
            int count = _digits.Length;
            if (count == 0) return;

            int value = Mathf.Clamp(_value, 0, Pow10(count) - 1);

            for (int place = 0; place < count; place++)
            {
                int digit = value / Pow10(place) % 10;

                bool isLeadingZero = place >= _minimumVisibleDigits && value < Pow10(place);

                _digits[place].Visible = !isLeadingZero;
                ApplyLook(_digits[place], digit);
            }
        }

        /// <summary>
        /// Shows a digit on a sprite in the current bright or dimmed look. The dimmed look prefers the dim frame
        /// of the strip and falls back to tinting the bright digit when the strip has none.
        /// </summary>
        /// <param name="sprite">Sprite that displays the digit.</param>
        /// <param name="digit">Digit to show, from 0 to 9.</param>
        private void ApplyLook(Sprite2D sprite, int digit)
        {
            int dimFrame = digit + _dimFrameOffset;
            bool hasDimFrame = _dimFrameOffset != 0 && dimFrame >= 0 && dimFrame < sprite.Hframes * sprite.Vframes;

            if (_highlighted)
            {
                sprite.Frame = digit;
                sprite.SelfModulate = Colors.White;
            }
            else if (hasDimFrame)
            {
                sprite.Frame = dimFrame;
                sprite.SelfModulate = Colors.White;
            }
            else
            {
                sprite.Frame = digit;
                sprite.SelfModulate = _dimTint;
            }
        }

        /// <summary>
        /// Computes an integer place value without converting from floating point.
        /// </summary>
        private static int Pow10(int exponent)
        {
            int result = 1;

            for (int i = 0; i < exponent; i++)
                result *= 10;

            return result;
        }

        #endregion
    }
}
