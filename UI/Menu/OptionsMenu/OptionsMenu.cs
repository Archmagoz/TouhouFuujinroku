using NighthalkCoven.TouhouFuujinroku.Global.Controllers;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menu.OptionsMenu
{
    /// <summary>
    /// Hosts the per-channel volume controls and the return button.
    /// </summary>
    public partial class OptionsMenu : MenuScreen
    {
        private void OnQuitPressed() => SceneController.Instance.TransitionTo(Scene.MainMenu);
    }
}