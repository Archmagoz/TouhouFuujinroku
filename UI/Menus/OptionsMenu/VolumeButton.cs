using Godot;

using NighthalkCoven.TouhouFuujinroku.Global.Controllers;
using NighthalkCoven.TouhouFuujinroku.Global.Settings.Audio;

namespace NighthalkCoven.TouhouFuujinroku.UI.Menus.OptionsMenu
{
    /// <summary>
    /// Edits one <see cref="AudioSettings"/> channel. Left and right clamp at the limits. Activation wraps from the upper limit to zero.
    /// </summary>
    [GlobalClass]
    public partial class VolumeButton : TextureButton
    {
        #region Fields

        /// <summary>
        /// Audio channel whose volume this button edits.
        /// </summary>
        [ExportGroup("Volume Control")]
        [Export] private VolumeChannel _channel = VolumeChannel.Bgm;

        /// <summary>
        /// Percentage added or removed per step.
        /// </summary>
        [Export(PropertyHint.Range, "1,100,1")] private int _step = 5;

        /// <summary>
        /// Digit display that shows the current volume. Usually a child of this button.
        /// </summary>
        [ExportGroup("Display")]
        [Export] private DigitDisplay _display;

        #endregion

        #region Godot

        public override void _Ready() => Refresh();

        public override void _GuiInput(InputEvent @event)
        {
            if (@event.IsActionPressed("ui_left"))
                ChangeVolume(AudioSettings.GetVolume(_channel) - _step);
            else if (@event.IsActionPressed("ui_right"))
                ChangeVolume(AudioSettings.GetVolume(_channel) + _step);
            else
                return;

            // Consume horizontal input so volume adjustments do not also move focus.
            AcceptEvent();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Wraps to zero when the next step would exceed the maximum volume.
        /// </summary>
        private void OnPressed()
        {
            int next = AudioSettings.GetVolume(_channel) + _step;

            ChangeVolume(next > AudioSettings.MaxVolume ? 0 : next);
        }

        /// <summary>
        /// Applies the new level before playing the feedback sound so SFX changes preview the updated volume.
        /// </summary>
        private void ChangeVolume(int percent)
        {
            AudioSettings.SetVolume(_channel, percent);

            Refresh();
            MenuAudioController.Instance?.PlayMenuSelectSFX();
        }

        private void Refresh()
        {
            if (_display == null) return;

            _display.SetValue(AudioSettings.GetVolume(_channel));
            _display.SetHighlighted(HasFocus());
        }

        #endregion
    }
}
