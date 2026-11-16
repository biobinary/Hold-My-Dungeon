using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

[Service]
public sealed class AbilityVFXController {

	private readonly VFXRuntime m_runtime;

	public AbilityVFXController(VFXRuntime runtime) {
		m_runtime = runtime;
	}

	public VFXHandle PlayPrepare(
		AbilityVFXProfile profile,
		AbilityVFXContext context) {

		return Play(
			profile,
			AbilityVFXPhase.Prepare,
			context
		);

	}

	public VFXHandle PlayCast(
		AbilityVFXProfile profile,
		AbilityVFXContext context) {

		return Play(
			profile,
			AbilityVFXPhase.Cast,
			context
		);

	}

	public VFXHandle PlayRelease(
		AbilityVFXProfile profile,
		AbilityVFXContext context) {

		return Play(
			profile,
			AbilityVFXPhase.Release,
			context
		);

	}

	public VFXHandle PlayImpact(
		AbilityVFXProfile profile,
		AbilityVFXContext context) {

		return Play(
			profile,
			AbilityVFXPhase.Impact,
			context
		);

	}

	public VFXHandle Play(
		AbilityVFXProfile profile,
		AbilityVFXPhase phase,
		AbilityVFXContext context) {

		List<VFXSpawnRequest> requests = new();

		if (profile == null)
			return m_runtime.PlayBatch(requests);

		foreach (AbilityVFXEntry entry in profile.Entries) {

			if (entry == null ||
				entry.Phase != phase ||
				entry.Prefab == null)
				continue;

			if (!TryResolveSpawn(
				entry.SpawnPoint,
				context,
				out Vector3 position,
				out Quaternion rotation,
				out Transform anchor)) {

				Debug.LogWarning(
					$"Cannot resolve VFX spawn point: " +
					$"{entry.SpawnPoint} in {profile.name}"
				);

				continue;

			}

			Transform parent = entry.FollowAnchor
				? anchor
				: null;

			if (entry.SpawnPoint ==
					AbilityVFXSpawnPoint.HitPoint &&
				entry.KeepPrefabRotation) {

				rotation = entry.Prefab.transform.rotation;

			}

			Vector3 scale = ResolveScale(entry, context);

			requests.Add(new VFXSpawnRequest(
				entry.Prefab,
				position,
				rotation,
				scale,
				parent
			));

		}

		return m_runtime.PlayBatch(requests);

	}

	private static Vector3 ResolveScale(
		AbilityVFXEntry entry,
		AbilityVFXContext context) {

		Vector3 scale = Vector3.one;

		if (!entry.ScaleToAreaRadius ||
			!context.RadiusWorld.HasValue)
			return scale;

		float scaleFactor = ResolveRadiusScale(
			context.RadiusWorld.Value,
			entry.ReferenceRadius
		);

		return scale * scaleFactor;

	}

	public static float ResolveRadiusScale(float radius, float referenceRadius) {

		if (!IsValidPositive(radius) || !IsValidPositive(referenceRadius))
			return 1f;

		float scaleFactor = radius / referenceRadius;

		return IsValidPositive(scaleFactor) ? scaleFactor : 1f;

	}

	private static bool IsValidPositive(float value) {

		return value > 0f &&
			!float.IsNaN(value) &&
			!float.IsInfinity(value);

	}

	private static bool TryResolveSpawn(
		AbilityVFXSpawnPoint point,
		AbilityVFXContext context,
		out Vector3 position,
		out Quaternion rotation,
		out Transform anchor) {

		position = Vector3.zero;
		rotation = Quaternion.identity;
		anchor = null;

		if (point == AbilityVFXSpawnPoint.HitPoint) {

			if (!context.HasHitPoint)
				return false;

			position = context.HitPoint;

			Vector3 normal = context.HitNormal;

			if (normal.sqrMagnitude > 0.0001f) {

				rotation = Quaternion.FromToRotation(
					Vector3.up,
					normal.normalized
				);

			}

			return true;

		}

		anchor = point switch {

			AbilityVFXSpawnPoint.Caster =>
				context.Caster,

			AbilityVFXSpawnPoint.RightHand =>
				context.RightHand,

			AbilityVFXSpawnPoint.LeftHand =>
				context.LeftHand,

			AbilityVFXSpawnPoint.Sword =>
				context.Sword,

			AbilityVFXSpawnPoint.CasterBody =>
				context.CasterBody,

			_ => null

		};

		if (anchor == null)
			return false;

		position = anchor.position;
		rotation = anchor.rotation;

		return true;

	}

}
