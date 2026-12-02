using UnityEngine;

namespace PPGT.Syncing
{
	/// <summary>
	/// Normalizes incoming network physics targets before applying them to Box2D
	/// so resting contacts, joints, and ragdolls remain stable without explosive impulses.
	/// </summary>
	internal static class PhysicsNormalizer
	{
		private const float DeadbandPos = 0.015f;
		private const float DeadbandVel = 0.15f;
		private const float DeadbandRotDeg = 1.0f;
		private const float TeleportThreshold = 4.0f;
		private const float MaxCorrectionSpeed = 18.0f;
		private const float MaxJointCorrectionSpeed = 12.0f;
		private const float MaxLinearSpeed = 120.0f;
		private const float MaxAngularSpeed = 720.0f;

		internal static bool IsFinite(Vector2 v)
		{
			return !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y);
		}

		internal static bool IsFinite(float f)
		{
			return !float.IsNaN(f) && !float.IsInfinity(f);
		}

		internal static void ApplyRemoteCorrection(
			Rigidbody2D rb,
			Vector2 nextPos,
			Vector2 nextVel,
			float nextRot,
			float nextAngVel,
			bool hasJoints,
			bool isNearlyStationary)
		{
			if (!IsFinite(nextPos) || !IsFinite(nextVel) || !IsFinite(nextRot) || !IsFinite(nextAngVel))
			{
				return;
			}

			bool allowInterpolation = NetworkPhysicalObject.Count <= 250 || (!isNearlyStationary && nextVel.sqrMagnitude > 0.25f);
			RigidbodyInterpolation2D desiredInterp = allowInterpolation ? RigidbodyInterpolation2D.Interpolate : RigidbodyInterpolation2D.None;
			if (rb.interpolation != desiredInterp)
			{
				rb.interpolation = desiredInterp;
			}

			if (rb.bodyType == RigidbodyType2D.Dynamic)
			{
				if (!hasJoints)
				{
					float speedSq = Mathf.Max(rb.velocity.sqrMagnitude, nextVel.sqrMagnitude);
					if (speedSq > 100f && rb.collisionDetectionMode != CollisionDetectionMode2D.Continuous)
					{
						rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
					}
					else if (speedSq < 25f && rb.collisionDetectionMode == CollisionDetectionMode2D.Continuous)
					{
						rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
					}
				}
				else if (rb.collisionDetectionMode == CollisionDetectionMode2D.Continuous)
				{
					rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
				}
			}

			float posError = Vector2.Distance(rb.position, nextPos);
			float velError = Vector2.Distance(rb.velocity, nextVel);
			float rotError = Mathf.Abs(Mathf.DeltaAngle(rb.rotation, nextRot));

			float teleportThreshold = hasJoints ? 12.0f : TeleportThreshold;
			if (posError > teleportThreshold)
			{
				rb.position = nextPos;
				rb.rotation = nextRot;
				rb.velocity = Vector2.ClampMagnitude(nextVel, MaxLinearSpeed);
				rb.angularVelocity = Mathf.Clamp(nextAngVel, -MaxAngularSpeed, MaxAngularSpeed);
				return;
			}

			if (rb.bodyType == RigidbodyType2D.Kinematic)
			{
				rb.MovePosition(nextPos);
				rb.MoveRotation(nextRot);
				rb.velocity = Vector2.ClampMagnitude(nextVel, MaxLinearSpeed);
				rb.angularVelocity = Mathf.Clamp(nextAngVel, -MaxAngularSpeed, MaxAngularSpeed);
				return;
			}

			// Zone of peace: let Box2D handle resting contacts and joint constraints natively once aligned
			float effectivePosDeadband = isNearlyStationary ? 0.04f : DeadbandPos;
			float effectiveRotDeadband = isNearlyStationary ? 2.0f : DeadbandRotDeg;
			if (posError < effectivePosDeadband && velError < DeadbandVel && rotError < effectiveRotDeadband)
			{
				return;
			}

			float dt = Mathf.Max(Time.fixedDeltaTime, 0.001f);
			bool largeJointDrift = hasJoints && (posError > 0.35f || rotError > 12.0f);
			float gain = hasJoints
				? (largeJointDrift ? Mathf.Min(16f, 0.45f / dt) : Mathf.Min(10f, 0.30f / dt))
				: (!isNearlyStationary ? Mathf.Min(16f, 0.35f / dt) : Mathf.Min(25f, 0.60f / dt));
			float maxCorr = hasJoints && !largeJointDrift ? MaxJointCorrectionSpeed : MaxCorrectionSpeed;

			Vector2 posCorrectionVel = Vector2.ClampMagnitude((nextPos - rb.position) * gain, maxCorr);
			Vector2 gravityComp = isNearlyStationary ? -Physics2D.gravity * (rb.gravityScale * dt) : Vector2.zero;
			float rotDiff = Mathf.DeltaAngle(rb.rotation, nextRot);

			Vector2 targetVel = Vector2.ClampMagnitude(nextVel + posCorrectionVel + gravityComp, MaxLinearSpeed);
			float targetAngVel = Mathf.Clamp(nextAngVel + rotDiff * gain, -MaxAngularSpeed, MaxAngularSpeed);

			if (hasJoints && !isNearlyStationary)
			{
				float blend = largeJointDrift ? 0.65f : 0.35f;
				// Blend gently on jointed/ragdoll bodies so Box2D joint solver isn't overridden
				rb.velocity = Vector2.Lerp(rb.velocity, targetVel, blend);
				rb.angularVelocity = Mathf.Lerp(rb.angularVelocity, targetAngVel, blend);
			}
			else
			{
				rb.velocity = targetVel;
				rb.angularVelocity = targetAngVel;
			}
		}
	}
}
