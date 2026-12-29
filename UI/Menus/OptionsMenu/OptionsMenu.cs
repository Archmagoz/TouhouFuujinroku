using NighthalkCoven.TouhouFuujinroku.Global.Controllers;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus.OptionsMenu
{
    /// <summary>
    /// Hosts the per-channel volume controls and the return button.
    /// </summary>
    public partial class OptionsMenu : MenuScreen
    {
        private static void OnQuitPressed() => SceneController.Instance.TransitionTo(Scene.MainMenu);
    }
}
