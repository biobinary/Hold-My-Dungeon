
using UnityEngine;

public readonly struct AbilityVFXContext {

	public Transform Caster { get; }
	public Transform RightHand { get; }
	public Transform LeftHand { get; }
	public Transform Sword { get; }
	public Transform CasterBody { get; }

	public Vector3 HitPoint { get; }
	public Vector3 HitNormal { get; }
	public bool HasHitPoint { get; }
	public float? RadiusWorld { get; }

	public AbilityVFXContext(
		Transform caster,
		Transform rightHand,
		Transform leftHand,
		Transform sword,
		Transform casterBody) {

		Caster = caster;
		RightHand = rightHand;
		LeftHand = leftHand;
		Sword = sword;
		CasterBody = casterBody;

		HitPoint = Vector3.zero;
		HitNormal = Vector3.up;
		HasHitPoint = false;
		RadiusWorld = null;

	}

	private AbilityVFXContext(
		AbilityVFXContext source,
		Vector3 hitPoint,
		Vector3 hitNormal,
		float? radiusWorld) {

		Caster = source.Caster;
		RightHand = source.RightHand;
		LeftHand = source.LeftHand;
		Sword = source.Sword;
		CasterBody = source.CasterBody;

		HitPoint = hitPoint;
		HitNormal = hitNormal;
		HasHitPoint = true;
		RadiusWorld = radiusWorld;

	}

	public AbilityVFXContext WithImpact(
		Vector3 hitPoint,
		Vector3 hitNormal) {

		return new AbilityVFXContext(
			this,
			hitPoint,
			hitNormal,
			null
		);

	}

	public AbilityVFXContext WithImpact(
		Vector3 hitPoint,
		Vector3 hitNormal,
		float radiusWorld) {

		return new AbilityVFXContext(
			this,
			hitPoint,
			hitNormal,
			radiusWorld
		);

	}

	public AbilityVFXContext WithImpact(RaycastHit hit) {

		return WithImpact(
			hit.point,
			hit.normal
		);

	}

	public AbilityVFXContext WithImpact(
		RaycastHit hit,
		float radiusWorld) {

		return WithImpact(
			hit.point,
			hit.normal,
			radiusWorld
		);

	}

}
