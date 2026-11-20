
using UnityEngine;

public readonly struct AbilityVFXContext {

	public Transform Actor { get; }
	public Transform RightHand { get; }
	public Transform LeftHand { get; }
	public Transform Sword { get; }
	public Transform Body { get; }

	public Vector3 HitPoint { get; }
	public Vector3 HitNormal { get; }
	public bool HasHitPoint { get; }
	public float? RadiusWorld { get; }

	public AbilityVFXContext(
		Transform actor,
		Transform rightHand,
		Transform leftHand,
		Transform sword,
		Transform body) {

		Actor = actor;
		RightHand = rightHand;
		LeftHand = leftHand;
		Sword = sword;
		Body = body;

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

		Actor = source.Actor;
		RightHand = source.RightHand;
		LeftHand = source.LeftHand;
		Sword = source.Sword;
		Body = source.Body;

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
