using Godot;

using NighthalkCoven.TouhouFuujinroku.Global.Controllers;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus.PauseMenu
{
    /// <summary>
    /// Keeps processing while the scene tree is paused so the same input action can resume gameplay.
    /// </summary>
    public partial class PauseMenu : MenuScreen
    {
        #region Fields

        /// <summary>
        /// Button that receives focus when the menu opens, so keyboard and gamepad navigation work immediately.
        /// </summary>
        [ExportGroup("Initial Focus")]
        [Export] private TextureButton _resumeButton;

        /// <summary>Whether the pause menu is currently open and the game is paused by it.</summary>
        public bool IsOpen => Visible;

        /// <summary>Name of the Input Map action that toggles the pause menu.</summary>
        private static readonly StringName PauseAction = "pause";

        #endregion

        #region Godot

        public override void _Ready()
        {
            base._Ready();

            // Keep receiving the pause action while the scene tree is paused.
            ProcessMode = ProcessModeEnum.Always;
            Visible = false;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!@event.IsActionPressed(PauseAction)) return;

            Toggle();

            GetViewport().SetInputAsHandled();
        }

        public override void _ExitTree()
        {
            base._ExitTree();

            // Restore the tree pause flag because it survives scene changes.
            if (IsOpen)
            {
                GetTree().Paused = false;
            }
        }

        #endregion

        #region Public Methods

        public void Open()
        {
            if (IsOpen) return;

            GetTree().Paused = true;
            Visible = true;
            _resumeButton?.GrabFocus();
        }

        public void Close()
        {
            if (!IsOpen) return;

            Visible = false;
            GetTree().Paused = false;
        }

        #endregion

        #region Private Methods

        private void OnResumePressed()
        {
            Close();
        }

        private void OnQuitPressed() => SceneController.Instance.TransitionTo(Scene.MainMenu);

        private void OnRetryPressed() => SceneController.Instance.RestartScene();

        private void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        #endregion
    }
}
