
using UnityEngine;

public readonly struct AbilityVFXContext {
	
	public Transform Caster { get; }
	public Transform Body { get; }

	public Vector3 HitPoint { get; }
	public Vector3 HitNormal { get; }
	public bool HasHitPoint { get; }

	public AbilityVFXContext(Transform caster, Transform body) {
		
		Caster = caster;
		Body = body;

		HitPoint = Vector3.zero;
		HitNormal = Vector3.up;
		
		HasHitPoint = false;

	}

	private AbilityVFXContext(
		Transform caster, 
		Transform body,
		Vector3 hitPoint, 
		Vector3 hitNormal) {
		
		Caster = caster;
		Body = body;
		
		HitPoint = hitPoint;
		HitNormal = hitNormal;
		
		HasHitPoint = true;

	}

	public AbilityVFXContext WithImpact(
		Vector3 hitPoint,
		Vector3 hitNormal) {
		
		return new AbilityVFXContext(
			Caster,
			Body,
			hitPoint,
			hitNormal
		);

	}
}
