
using UnityEngine;

public readonly struct AbilityVFXContext {
	
	public Transform Caster { get; }

	public Vector3 HitPoint { get; }
	public Vector3 HitNormal { get; }
	public bool HasHitPoint { get; }

	public AbilityVFXContext(Transform caster) {
		Caster = caster;
		HitPoint = Vector3.zero;
		HitNormal = Vector3.up;
		HasHitPoint = false;
	}

	private AbilityVFXContext(
		Transform caster, 
		Vector3 hitPoint, 
		Vector3 hitNormal) {
		
		Caster = caster;
		HitPoint = hitPoint;
		HitNormal = hitNormal;
		HasHitPoint = true;

	}

	public AbilityVFXContext WithImpact(
		Vector3 hitPoint,
		Vector3 hitNormal) {
		
		return new AbilityVFXContext(
			Caster,
			hitPoint,
			hitNormal
		);

	}
}
