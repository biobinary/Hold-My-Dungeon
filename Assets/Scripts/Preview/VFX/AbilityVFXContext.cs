
using UnityEngine;

public readonly struct AbilityVFXContext {
	
	public Transform Caster { get; }
	public Transform Hand { get; }

	public Vector3 HitPoint { get; }
	public Vector3 HitNormal { get; }
	public bool HasHitPoint { get; }

	public AbilityVFXContext(Transform caster, Transform hand) {
		
		Caster = caster;
		Hand = hand;

		HitPoint = Vector3.zero;
		HitNormal = Vector3.up;
		
		HasHitPoint = false;

	}

	private AbilityVFXContext(
		Transform caster, 
		Transform hand,
		Vector3 hitPoint, 
		Vector3 hitNormal) {
		
		Caster = caster;
		Hand = hand;
		
		HitPoint = hitPoint;
		HitNormal = hitNormal;
		
		HasHitPoint = true;

	}

	public AbilityVFXContext WithImpact(
		Vector3 hitPoint,
		Vector3 hitNormal) {
		
		return new AbilityVFXContext(
			Caster,
			Hand,
			hitPoint,
			hitNormal
		);

	}
}
