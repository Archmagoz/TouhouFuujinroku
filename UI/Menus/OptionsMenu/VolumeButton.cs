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

        private const double RepeatDelay = 0.3;
        private const double RepeatInterval = 0.065;
        private int _direction;
        private double _repeatRemaining;

        /// <summary>
        /// Digit display that shows the current volume. Usually a child of this button.
        /// </summary>
        [ExportGroup("Display")]
        [Export] private DigitDisplay _display;

        #endregion

        #region Godot

        public override void _Ready()
        {
            FocusExited += StopRepeat;
            Refresh();
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (!@event.IsAction("ui_left") && !@event.IsAction("ui_right"))
                return;

            // Consume keyboard echoes too, but use our own repeat timing for all devices.
            AcceptEvent();
            if (@event.IsEcho()) return;

            int direction = @event.IsActionPressed("ui_left") ? -1 :
                            @event.IsActionPressed("ui_right") ? 1 : 0;
            if (direction == 0)
            {
                if (@event.IsActionReleased(_direction < 0 ? "ui_left" : "ui_right"))
                    StopRepeat();
                return;
            }
            if (direction == _direction) return;

            _direction = direction;
            _repeatRemaining = RepeatDelay;
            AdjustVolume();
        }

        public override void _Process(double delta)
        {
            if (_direction == 0) return;
            if (!Input.IsActionPressed(_direction < 0 ? "ui_left" : "ui_right"))
            {
                StopRepeat();
                return;
            }

            _repeatRemaining -= delta;
            if (_repeatRemaining > 0) return;

            _repeatRemaining += RepeatInterval;
            AdjustVolume();
        }

        #endregion

        #region Private Methods

        private void StopRepeat() => _direction = 0;

        private void AdjustVolume()
        {
            int current = AudioSettings.GetVolume(_channel);
            int next = Mathf.Clamp(current + _direction * _step, 0, AudioSettings.MaxVolume);
            if (next != current) ChangeVolume(next);
        }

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
