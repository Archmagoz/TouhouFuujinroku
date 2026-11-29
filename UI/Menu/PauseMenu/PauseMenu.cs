using Godot;

using TouhouFuujinroku.Global.Controllers;

namespace TouhouFuujinroku.UI.Menu.PauseMenu
{
    /// <summary>
    /// Pause screen shown on top of a level. Listens for the pause action, toggles the tree pause state and its
    /// own visibility, and resumes the game through either the same action or the resume button.
    /// <para>
    /// The menu is instantiated hidden together with the level. It runs with <see cref="Node.ProcessModeEnum.Always"/>
    /// so it keeps receiving input while the <see cref="SceneTree"/> is paused, which is required to unpause.
    /// </para>
    /// <para>
    /// The resume button's <c>Pressed</c> signal must be connected in the editor to <see cref="OnResumePressed"/>.
    /// </para>
    /// </summary>
    public partial class PauseMenu : MenuScreen
    {
        /// <summary>Name of the Input Map action that toggles the pause menu.</summary>
        private static readonly StringName PauseAction = "pause";

        /// <summary>
        /// Button that receives focus when the menu opens, so keyboard and gamepad navigation work immediately.
        /// </summary>
        [Export] private TextureButton _resumeButton;

        /// <summary>Whether the pause menu is currently open and the game is paused by it.</summary>
        public bool IsOpen => Visible;

        /// <summary>
        /// Starts with the menu hidden and enables processing while the scene tree is paused.
        /// </summary>
        public override void _Ready()
        {
            base._Ready();

            // Must keep processing while the tree is paused, otherwise it could never unpause the game.
            ProcessMode = ProcessModeEnum.Always;
            Visible = false;
        }

        /// <summary>
        /// Toggles the pause menu on the pause action and consumes the handled input.
        /// </summary>
        /// <param name="event">The input event left unhandled by earlier input callbacks.</param>
        public override void _UnhandledInput(InputEvent @event)
        {
            if (!@event.IsActionPressed(PauseAction)) return;

            Toggle();

            // Prevents other nodes from reacting to the same key press.
            GetViewport().SetInputAsHandled();
        }

        /// <summary>
        /// Unpauses the scene tree if the menu is still open when it exits.
        /// </summary>
        public override void _ExitTree()
        {
            // Safety net: leaving the level while paused (e.g. via a quit button) must not leave the next
            // scene frozen, since SceneTree.Paused survives scene changes.
            if (IsOpen)
            {
                GetTree().Paused = false;
            }
        }

        /// <summary>
        /// Opens the menu, pauses the game and focuses the resume button. Does nothing if it is already open.
        /// </summary>
        public void Open()
        {
            if (IsOpen) return;

            GetTree().Paused = true;
            Visible = true;
            _resumeButton?.GrabFocus();
        }

        /// <summary>
        /// Closes the menu and resumes the game. Does nothing if it is already closed.
        /// </summary>
        public void Close()
        {
            if (!IsOpen) return;

            Visible = false;
            GetTree().Paused = false;
        }

        /// <summary>
        /// Resumes the game. Connected in the editor to the resume button's <c>Pressed</c> signal.
        /// It is an instance method on purpose: editor-connected handlers must not be static.
        /// </summary>
        private void OnResumePressed()
        {
            Close();
        }

        /// <summary>
        /// Quits the level and returns to the main menu. Connected in the editor to the 
        /// quit button's <c>Pressed</c> signal. It is an instance method on purpose: 
        /// editor-connected handlers must not be static. 
        /// </summary>
        private void OnQuitPressed()
        {
            GetTree().Paused = false;
            SceneController.Instance.TransitionTo(Scene.MainMenu);
        }

        /// <summary>
        /// Restarts the current level. Connected in the editor to the retry button's <c>Pressed</c> signal.
        /// It is an instance method on purpose: editor-connected handlers must not be static.
        /// </summary>
        private void OnRetryPressed()
        {
            GetTree().Paused = false;
            GetTree().ReloadCurrentScene();
        }

        /// <summary>
        /// Opens the menu if it is closed, closes it otherwise.
        /// </summary>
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
    }
}