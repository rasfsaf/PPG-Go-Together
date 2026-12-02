using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PPGT.BepInEx
{
	internal sealed class PerformanceBooster : MonoBehaviour
	{
		private static ManualLogSource _logger;
		private static ConfigEntry<bool> _enabled;
		private static ConfigEntry<int> _maxDebris;
		private static ConfigEntry<bool> _adaptivePhysics;
		private static ConfigEntry<int> _minPhysicsIterations;
		private static ConfigEntry<int> _targetFps;
		private static ConfigEntry<bool> _sleepIdleBodies;

		private float _smoothedFps = 60f;
		private float _debrisTimer;
		private float _sleepTimer;
		private float _physicsTimer;
		private int _baseVelIter = 25;
		private int _basePosIter = 25;
		private bool _baselineCaptured;

		internal static void Initialize(ConfigFile config, ManualLogSource logger)
		{
			_logger = logger;
			_enabled = config.Bind("Performance", "Enabled", true, "Enable runtime single-thread performance optimizations.");
			_maxDebris = config.Bind("Performance", "MaxDebrisCount", 120, "Maximum local debris objects (shell casings, fragments) kept in scene. 0 = disable.");
			_adaptivePhysics = config.Bind("Performance", "AdaptivePhysicsIterations", false, "Temporarily lower Physics2D solver iterations when FPS drops below TargetFps (disabled by default to prevent large contraption joint collapse).");
			_minPhysicsIterations = config.Bind("Performance", "MinPhysicsIterations", 10, "Minimum Physics2D iterations during heavy load (clamped 4..25).");
			_targetFps = config.Bind("Performance", "TargetFps", 50, "FPS threshold below which adaptive physics kicks in.");
			_sleepIdleBodies = config.Bind("Performance", "SleepIdleBodies", true, "Put nearly-stationary Rigidbody2D objects to sleep to reduce Box2D solver load.");

			if (!_enabled.Value)
			{
				logger.LogInfo("[PerformanceBooster] Disabled via config.");
				return;
			}

			var host = new GameObject("PPGT_PerformanceBooster");
			DontDestroyOnLoad(host);
			host.AddComponent<PerformanceBooster>();
			logger.LogInfo($"[PerformanceBooster] Active (MaxDebris={_maxDebris.Value}, AdaptivePhysics={_adaptivePhysics.Value}, SleepIdle={_sleepIdleBodies.Value}).");
		}

		private void Update()
		{
			if (_enabled == null || !_enabled.Value) return;
			if (SceneManager.GetActiveScene().buildIndex != 1)
			{
				_baselineCaptured = false;
				return;
			}

			float dt = Time.unscaledDeltaTime;
			if (dt > 0.0001f && dt < 0.5f)
			{
				float instFps = 1f / dt;
				_smoothedFps = Mathf.Lerp(_smoothedFps, instFps, 0.08f);
			}

			_physicsTimer += dt;
			if (_adaptivePhysics.Value && _physicsTimer >= 0.5f)
			{
				_physicsTimer = 0f;
				UpdateAdaptivePhysics();
			}

			_debrisTimer += dt;
			if (_maxDebris.Value > 0 && _debrisTimer >= 2.0f)
			{
				_debrisTimer = 0f;
				TrimExcessDebris(_maxDebris.Value);
			}

			_sleepTimer += dt;
			if (_sleepIdleBodies.Value && _sleepTimer >= 2.5f)
			{
				_sleepTimer = 0f;
				SleepIdleRigidbodies();
			}
		}

		private void UpdateAdaptivePhysics()
		{
			if (!_baselineCaptured)
			{
				_baseVelIter = Mathf.Clamp(Physics2D.velocityIterations, 6, 64);
				_basePosIter = Mathf.Clamp(Physics2D.positionIterations, 6, 64);
				_baselineCaptured = true;
			}

			int minIter = Mathf.Clamp(_minPhysicsIterations.Value, 4, _baseVelIter);
			int target = Mathf.Max(20, _targetFps.Value);

			if (_smoothedFps < target)
			{
				if (Physics2D.velocityIterations > minIter)
				{
					Physics2D.velocityIterations = Mathf.Max(minIter, Physics2D.velocityIterations - 3);
					Physics2D.positionIterations = Mathf.Max(minIter, Physics2D.positionIterations - 3);
				}
			}
			else if (_smoothedFps > target + 10f)
			{
				if (Physics2D.velocityIterations < _baseVelIter)
				{
					Physics2D.velocityIterations = Mathf.Min(_baseVelIter, Physics2D.velocityIterations + 2);
					Physics2D.positionIterations = Mathf.Min(_basePosIter, Physics2D.positionIterations + 2);
				}
			}
		}

		private static void TrimExcessDebris(int maxCount)
		{
			DebrisComponent[] debris = FindObjectsOfType<DebrisComponent>();
			if (debris == null || debris.Length <= maxCount) return;

			int toRemove = debris.Length - maxCount;
			int removed = 0;
			// Destroy oldest entries first (end/start depends on Unity internal order; skip any networked object).
			for (int i = debris.Length - 1; i >= 0 && removed < toRemove; i--)
			{
				DebrisComponent d = debris[i];
				if (d == null) continue;
				GameObject go = d.gameObject;
				// Never destroy synced multiplayer objects.
				if (go.GetComponent("UniqueObject") != null) continue;
				Destroy(go);
				removed++;
			}
		}

		private static void SleepIdleRigidbodies()
		{
			Rigidbody2D[] bodies = FindObjectsOfType<Rigidbody2D>();
			if (bodies == null || bodies.Length == 0) return;

			for (int i = 0; i < bodies.Length; i++)
			{
				Rigidbody2D rb = bodies[i];
				if (rb == null || rb.isKinematic || !rb.IsAwake()) continue;
				if (rb.velocity.sqrMagnitude < 0.0004f && Mathf.Abs(rb.angularVelocity) < 0.4f)
				{
					rb.Sleep();
				}
			}
		}
	}
}
