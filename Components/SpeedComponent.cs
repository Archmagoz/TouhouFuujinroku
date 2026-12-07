using Godot;

namespace TouhouFuujinroku.Components
{
	/// <summary>
	/// Manages an entity's base speed and exposes the effective speed used for movement.
	/// </summary>
	/// <remarks>
	/// The effective speed is the base speed multiplied by <see cref="SpeedMultiplier"/>
	/// and clamped to the inclusive range from zero to <see cref="MaxSpeed"/>.
	/// </remarks>
	[GlobalClass]
	public partial class SpeedComponent : Component
	{
		/// <summary>
		/// Defines the handler for changes to the effective speed.
		/// </summary>
		/// <remarks>
		/// The signal is emitted after <see cref="CurrentSpeed"/> is updated when the new
		/// value differs from the previous value beyond Godot's approximate equality tolerance.
		/// Read <see cref="CurrentSpeed"/> after <see cref="_Ready"/> for the initial value.
		/// </remarks>
		/// <param name="current">The new effective speed after clamping.</param>
		[Signal] public delegate void SpeedChangedEventHandler(float current);

		/// <summary>
		/// Gets the editor-configured base speed used during initialization and by <see cref="Reset"/>.
		/// </summary>
		/// <remarks>
		/// <see cref="_Ready"/> clamps this value to the inclusive range from zero to <see cref="MaxSpeed"/>.
		/// </remarks>
		[Export] public float DefaultSpeed { get; private set; } = 10f;

		/// <summary>
		/// Gets the editor-configured inclusive upper bound for both base and effective speed.
		/// </summary>
		/// <remarks>
		/// <see cref="_Ready"/> normalizes negative values to zero.
		/// </remarks>
		[Export] public float MaxSpeed { get; private set; } = 100f;

		/// <summary>
		/// Gets the effective speed after applying <see cref="SpeedMultiplier"/> and clamping
		/// the result to the inclusive range from zero to <see cref="MaxSpeed"/>.
		/// </summary>
		public float CurrentSpeed { get; private set; }

		/// <summary>
		/// Gets the non-negative factor applied to the base speed before the effective speed is clamped.
		/// </summary>
		/// <value>The active multiplier. The initial value is 1.</value>
		public float SpeedMultiplier { get; private set; } = 1f;

		/// <summary>
		/// Stores the speed before the multiplier is applied.
		/// </summary>
		private float _baseSpeed;

		/// <summary>
		/// Normalizes the exported speed settings and initializes the base and effective speeds
		/// to <see cref="DefaultSpeed"/> without emitting the speed change signal.
		/// </summary>
		public override void _Ready()
		{
			MaxSpeed = Mathf.Max(0f, MaxSpeed);
			DefaultSpeed = Mathf.Clamp(DefaultSpeed, 0f, MaxSpeed);

			_baseSpeed = DefaultSpeed;
			CurrentSpeed = _baseSpeed;
		}

		/// <summary>
		/// Restores the base speed to <see cref="DefaultSpeed"/> and the multiplier to 1.
		/// </summary>
		public void Reset()
		{
			_baseSpeed = DefaultSpeed;
			SetMultiplier(1f);
		}

		/// <summary>
		/// Replaces the active multiplier and recalculates the effective speed using the existing base speed.
		/// </summary>
		/// <param name="multiplier">The new factor. Negative values are treated as zero.</param>
		public void SetMultiplier(float multiplier)
		{
			SpeedMultiplier = Mathf.Max(0f, multiplier);
			UpdateSpeed(_baseSpeed * SpeedMultiplier);
		}

		/// <summary>
		/// Sets the base speed and recalculates the effective speed using the active multiplier.
		/// </summary>
		/// <param name="value">
		/// The requested base speed, clamped to the inclusive range from zero to <see cref="MaxSpeed"/>.
		/// </param>
		public void SetSpeed(float value)
		{
			_baseSpeed = Mathf.Clamp(value, 0f, MaxSpeed);
			UpdateSpeed(_baseSpeed * SpeedMultiplier);
		}

		/// <summary>
		/// Increases the base speed and recalculates the effective speed.
		/// </summary>
		/// <param name="amount">The amount to add to the base speed. Negative values are treated as zero.</param>
		public void AddSpeed(float amount) =>
			SetSpeed(_baseSpeed + Mathf.Max(0f, amount));

		/// <summary>
		/// Decreases the base speed and recalculates the effective speed.
		/// </summary>
		/// <param name="amount">The amount to subtract from the base speed. Negative values are treated as zero.</param>
		public void ReduceSpeed(float amount) =>
			SetSpeed(_baseSpeed - Mathf.Max(0f, amount));

		/// <summary>
		/// Stores the clamped effective speed and emits the speed change signal when the previous
		/// and new values differ beyond Godot's approximate equality tolerance.
		/// </summary>
		/// <param name="value">The requested effective speed before clamping.</param>
		private void UpdateSpeed(float value)
		{
			var oldSpeed = CurrentSpeed;

			CurrentSpeed = Mathf.Clamp(value, 0f, MaxSpeed);

			if (!Mathf.IsEqualApprox(CurrentSpeed, oldSpeed))
				EmitSignal(SignalName.SpeedChanged, CurrentSpeed);
		}
	}
}
