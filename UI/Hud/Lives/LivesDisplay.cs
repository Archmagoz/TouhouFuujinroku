using Godot;
using Godot.Collections;

namespace NighthalkCoven.TouhouFuujinroku.UI.Hud.Lives
{
    /// <summary>
    /// Renders stars from the container in child order. The rightmost configured star is hidden first as lives are lost.
    /// </summary>
    public partial class LivesDisplay : Control
    {
        #region Fields

        /// <summary>
        /// Star sprites in child order. Index 0 is the first star to appear and the last one to be hidden.
        /// Entries are null for container children that are not <see cref="Sprite2D"/>.
        /// </summary>
        private Sprite2D[] _stars;

        #endregion

        #region Godot

        public override void _Ready()
        {
            LoadStars();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Counts outside the sprite range display either all stars or none.
        /// </summary>
        public void SetLives(int lives)
        {
            if (_stars == null) return;

            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] == null) continue;

                _stars[i].Visible = i < lives;
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Locates the <see cref="HBoxContainer"/> child and collects its <see cref="Sprite2D"/> children in child order.
        /// Leaves the stars unset (and the display untouched) if no container is found.
        /// </summary>
        private void LoadStars()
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
            _stars = new Sprite2D[children.Count];

            for (int i = 0; i < children.Count; i++)
                if (children[i] is Sprite2D sprite)
                    _stars[i] = sprite;
        }

        #endregion
    }
}
