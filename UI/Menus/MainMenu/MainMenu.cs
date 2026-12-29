using NighthalkCoven.TouhouFuujinroku.Global.Controllers;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus.MainMenu
{
    /// <summary>
    /// Starts the persistent menu music and accepts scene connections for the start, options and quit buttons.
    /// </summary>
    public partial class MainMenu : MenuScreen
    {
        #region Godot

        public override void _Ready()
        {
            // Call the base method first so the initial focus is set before the music starts.
            base._Ready();

            // Idempotent: does nothing if the music is already playing (first boot, or coming back
            // from the options menu), and restarts it after the gameplay level stopped it.
            MenuAudioController.Instance.PlayMusic();
        }

        #endregion

        #region Private Methods

        private static void OnGameStartPressed() => SceneController.Instance.TransitionTo(Scene.Level01);

        private static void OnOptionsPressed() => SceneController.Instance.TransitionTo(Scene.OptionsMenu);

        private static void OnQuitPressed() => SceneController.Instance.QuitGame();

        #endregion
    }
}
