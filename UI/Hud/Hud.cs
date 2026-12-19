using Godot;

using NighthalkCoven.TouhouFuujinroku.UI.Hud.Lives;
using NighthalkCoven.TouhouFuujinroku.UI.Hud.Score;

namespace NighthalkCoven.TouhouFuujinroku.UI.Hud
{
    /// <summary>
    /// Receives score and lives from the level and updates the corresponding HUD widgets.
    /// </summary>
    public partial class Hud : Control
    {
        #region Fields

        /// <summary>
        /// Widget that displays and accumulates the player's score.
        /// </summary>
        [ExportGroup("Hud Widgets")]
        [Export] private ScoreDisplay _score;

        /// <summary>
        /// Widget that displays the player's remaining lives as stars.
        /// </summary>
        [Export] private LivesDisplay _lives;

        #endregion

        #region Public Methods

        public void ReportScore(long points) => _score.AddScore(points);

        public void ReportLives(int lives) => _lives.SetLives(lives);

        /// <summary>
        /// Resets the score. The level supplies the life count separately through <see cref="ReportLives"/>.
        /// </summary>
        public void Reset() => _score.Reset();

        #endregion
    }
}
