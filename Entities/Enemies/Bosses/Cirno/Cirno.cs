using Godot;

using System;

using TouhouFuujinroku.Components;
using TouhouFuujinroku.Interfaces;

namespace TouhouFuujinroku.Entities.Enemies.Bosses.Cirno
{
	/// <summary>Cirno boss controller that alternates between her two spell patterns.</summary>
	[GlobalClass]
	public partial class Cirno : Area2D, IDamageable, IScoreable
	{
		[Export] private long _pointValue;

		[ExportGroup("Components")]
		[Export] private CirnoShotgun _shotgun;
		[Export] private CirnoRandomFlood _randomFlood;
		[Export] private HealthComponent _health;
		[Export] private DamageFlashComponent _damageFlash;

		[ExportGroup("Attack Cycle")]
		[Export] private float _shotgunDuration = 8f;
		[Export] private float _floodDuration = 4f;

		[ExportGroup("Movement")]
		[Export] private float _horizontalRange = 150f;
		[Export] private float _movementSpeed = 1.2f;

		public event Action<long> Died;

		public long PointValue => _pointValue;
		private float _attackTime;
		private float _movementTime;
		private Vector2 _startingPosition;
		private bool _flooding;

		public void SetProjectilePool(IProjectilePool projectilePool)
		{
			_shotgun.SetProjectilePool(projectilePool);
			_randomFlood.SetProjectilePool(projectilePool);
		}

		public override void _Ready()
		{
			_startingPosition = GlobalPosition;
		}

		public override void _PhysicsProcess(double delta)
		{
			float elapsed = (float)delta;
			_movementTime += elapsed * _movementSpeed;
			GlobalPosition = new Vector2(
				_startingPosition.X + Mathf.Sin(_movementTime) * _horizontalRange,
				_startingPosition.Y
			);

			_attackTime += elapsed;
			if (!_flooding && _attackTime >= _shotgunDuration)
			{
				_flooding = true;
				_attackTime = 0f;
			}
			else if (_flooding && _attackTime >= _floodDuration)
			{
				_flooding = false;
				_attackTime = 0f;
			}

			if (_flooding) _randomFlood.TryFire();
			else _shotgun.TryFire();
		}

		/// <summary>Reveals the boss and enables combat after the waves clear.</summary>
		public void StartEncounter()
		{
			ProcessMode = ProcessModeEnum.Inherit;
			Show();
		}

		public void ApplyDamage(int amount)
		{
			if (ProcessMode == ProcessModeEnum.Disabled || _health.IsDead) return;

			_health.ApplyDamage(amount);
			if (!_health.IsDead)
				_damageFlash.Flash();
		}

		private void OnDeath()
		{
			SetPhysicsProcess(false);
			QueueFree();
			Died?.Invoke(PointValue);
		}
	}
}
