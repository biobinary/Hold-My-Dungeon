using UnityEngine;
using Sisus.Init;

[Service]
public sealed class AbilityVFXController {
	
	public VFXHandle PlayPrepare(AbilityVFXProfile profile, AbilityVFXContext context) {
		
		var handle = new VFXHandle();

		SpawnPhase(
			profile,
			AbilityVFXPhase.Prepare,
			context,
			handle
		);

		return handle;
	
	}
	
	public VFXHandle PlayCast(AbilityVFXProfile profile, AbilityVFXContext context) {

		var handle = new VFXHandle();

		SpawnPhase(
			profile,
			AbilityVFXPhase.Cast,
			context,
			handle
		);

		return handle;

	}

	public void PlayRelease(AbilityVFXProfile profile, AbilityVFXContext context) {
		
		SpawnPhase(
			profile,
			AbilityVFXPhase.Release,
			context
		);

	}

	public void PlayImpact(AbilityVFXProfile profile, AbilityVFXContext context) {
		
		SpawnPhase(
			profile,
			AbilityVFXPhase.Impact,
			context
		);

	}

	private void SpawnPhase(
		AbilityVFXProfile profile,
		AbilityVFXPhase phase,
		AbilityVFXContext context,
		VFXHandle handle = null) {
		
		if (profile == null)
			return;

		foreach (var entry in profile.Entries) {
		
			if (entry == null ||
				entry.Phase != phase ||
				entry.Prefab == null) {
				continue;
			}

			if (!TryResolveSpawn(
				entry.SpawnPoint,
				context,
				out Vector3 position,
				out Quaternion rotation,
				out Transform anchor)) {
				
				Debug.LogWarning(
					$"Cannot resolve VFX spawn point: " +
					$"{entry.SpawnPoint}"
				);

				continue;

			}

			Transform parent = entry.FollowAnchor
				? anchor
				: null;

			if (entry.SpawnPoint == AbilityVFXSpawnPoint.HitPoint &&
				entry.KeepPrefabRotation) {
				rotation = entry.Prefab.transform.rotation;
			}

			GameObject instance = Object.Instantiate(
				entry.Prefab,
				position,
				rotation,
				parent
			);

			if (entry.ScaleToAreaRadius)
				ApplyImpactScale(
					instance.transform, 
					context.RadiusWorld, 
					entry.ReferenceRadius
				);

			handle?.Add(instance);
		
		}

	}

	private static void ApplyImpactScale(Transform instance, float? radiusWorld, float referenceRadius) {

		if (!radiusWorld.HasValue)
			return;

		float impactRadius = radiusWorld.Value;
		if (!(impactRadius > 0f) || float.IsInfinity(impactRadius))
			return;

		if (!(referenceRadius > 0f) || float.IsInfinity(referenceRadius))
			return;

		float scaleFactor = impactRadius / referenceRadius;
		if (scaleFactor > 0f && !float.IsInfinity(scaleFactor))
			instance.localScale *= scaleFactor;

	}

	private bool TryResolveSpawn(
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

			_ => null

		};

		if (anchor == null)
			return false;

		position = anchor.position;
		rotation = anchor.rotation;

		return true;
	
	}

}
