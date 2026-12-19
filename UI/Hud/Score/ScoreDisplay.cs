using Godot;
using Godot.Collections;

namespace NighthalkCoven.TouhouFuujinroku.UI.Hud.Score
{
    /// <summary>
    /// Renders the score with sprite frames 0 through 9. Child order runs from the units digit to the most significant digit.
    /// </summary>
    public partial class ScoreDisplay : Control
    {
        #region Fields

        /// <summary>
        /// Current score value.
        /// </summary>
        private long _score;

        /// <summary>
        /// Digit sprites indexed by decimal place: index 0 shows the units digit, index 1 the tens digit, and so on.
        /// Entries are null for container children that are not <see cref="Sprite2D"/>.
        /// </summary>
        private Sprite2D[] _digits;

        #endregion

        #region Godot

        public override void _Ready()
        {
            LoadDigits();
            UpdateDisplay();
        }

        #endregion

        #region Public Methods

        public void AddScore(long points)
        {
            _score += points;
            UpdateDisplay();
        }

        public void Reset()
        {
            _score = 0;
            UpdateDisplay();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Locates the <see cref="HBoxContainer"/> child and collects its <see cref="Sprite2D"/> children in child order.
        /// The array index equals the decimal place shown by that sprite, so the first child must be the units digit.
        /// Leaves the digits unset (and the display untouched) if no container is found.
        /// </summary>
        private void LoadDigits()
        {
            HBoxContainer container = null;

            foreach (Node child in GetChildren())
                if (child is HBoxContainer hbox)
                {
                    container = hbox;
                    break;
                }

            if (container == null) return;

            Array<Node> children = container.GetChildren();
            _digits = new Sprite2D[children.Count];

            for (int i = 0; i < children.Count; i++)
                if (children[i] is Sprite2D sprite)
                    _digits[i] = sprite;
        }

        /// <summary>
        /// Pads with leading zeros and retains the least significant digits if the score exceeds the display capacity.
        /// </summary>
        private void UpdateDisplay()
        {
            if (_digits == null) return;

            int count = _digits.Length;

            for (int i = 0; i < count; i++)
            {
                if (_digits[i] == null) continue;

                // Sprite i shows the digit at decimal place i: index 0 is the units digit.
                long divisor = (long)Mathf.Pow(10, i);
                int digit = (int)(_score / divisor % 10);

                _digits[i].Frame = digit;
                _digits[i].Visible = true;
            }
        }

        #endregion
    }
}
