using System;
using UnityEngine;

[DisallowMultipleComponent]
public class Projectile : MonoBehaviour {

	private const float EndpointTolerance = 0.01f;

	[Header("References")]
	[SerializeField] private ProjectileVisual m_projectileVisual;

	public ProjectileVisual ProjectileVisual => m_projectileVisual;

	private ProjectileConfiguration m_projectileConfiguration;
	private Unit m_owner;
	private Action<Unit, RaycastHit> m_onHit;
	private bool m_canBeReflected;
	private LayerMask m_collisionLayers;
	private Vector3 m_direction;
	private float m_remainingDistance;
	private float m_elapsedTime;

	private RaycastHit[] m_hits = new RaycastHit[16];

	private bool m_isLaunched;

	public bool IsFinished { get; private set; }

	public bool IsConfigurationValid(ProjectileConfiguration configuration) {
		return (
			configuration.Speed > 0f && !float.IsInfinity(configuration.Speed) &&
			configuration.MaxLifetime > 0f && !float.IsInfinity(configuration.MaxLifetime) &&
			configuration.BaseDamage > 0 && !float.IsInfinity(configuration.BaseDamage)
		);
	}

	public bool Launch(
		Unit owner, 
		Vector3 targetPosition, 
		ProjectileConfiguration configuration,
		LayerMask collisionLayers,
		float extraTravelDistance = 0f,
		Action<RaycastHit> onHit = null) {

		Action<Unit, RaycastHit> handleHit = onHit == null ? null : (_, hit) => onHit(hit);
		return Launch(
			owner,
			targetPosition,
			configuration,
			collisionLayers,
			extraTravelDistance,
			handleHit,
			canBeReflected: false
		);
	}

	internal bool Launch(
		Unit owner,
		Vector3 targetPosition,
		ProjectileConfiguration configuration,
		LayerMask collisionLayers,
		float extraTravelDistance,
		Action<Unit, RaycastHit> onHit,
		bool canBeReflected) {

		bool isProjectiveAvailable = (
			!m_isLaunched &&
			isActiveAndEnabled &&
			!IsFinished
		);

		bool isOwnerValid = (
			owner != null && 
			owner.isActiveAndEnabled &&
			owner.IsAlive &&
			!owner.IsKnockdown
		);

		bool isConfigurationValid = IsConfigurationValid(configuration);

		if (!isProjectiveAvailable || 
			!isOwnerValid || 
			!isConfigurationValid)
			return false;

		Vector3 offset = targetPosition - transform.position;
		float distance = offset.magnitude;
		if (!(distance > Mathf.Epsilon) || float.IsInfinity(distance))
			return false;

		m_projectileConfiguration = configuration;
		m_owner = owner;
		m_onHit = onHit;
		m_canBeReflected = canBeReflected;
		m_collisionLayers = collisionLayers;
		m_isLaunched = true;
		SetTrajectory(offset / distance, distance + Mathf.Max(0f, extraTravelDistance));
		
		return true;

	}

	private void Update() {

		if (!m_isLaunched || IsFinished)
			return;

		if (m_owner == null || !m_owner.isActiveAndEnabled ||
			!m_owner.IsAlive || m_owner.IsKnockdown) {
			Cancel();
			return;
		}

		float deltaTime = Mathf.Min(
			Time.deltaTime, 
			m_projectileConfiguration.MaxLifetime - m_elapsedTime
		);
		
		if (deltaTime <= 0f) {
		
			if (m_elapsedTime >= m_projectileConfiguration.MaxLifetime)
				Cancel();
			
			return;

		}

		float moveDistance = Mathf.Min(
			m_projectileConfiguration.Speed * deltaTime, 
			m_remainingDistance
		);
		
		float castDistance = moveDistance;
		
		if (moveDistance >= m_remainingDistance)
			castDistance += EndpointTolerance;

		if (TryFindHit(castDistance, out RaycastHit hit)) {
			transform.position += m_direction * hit.distance;
			ResolveHit(hit);
			return;
		}

		transform.position += m_direction * moveDistance;
		m_remainingDistance = Mathf.Max(0f, m_remainingDistance - moveDistance);
		m_elapsedTime += deltaTime;

		if (m_remainingDistance <= Mathf.Epsilon || 
			m_elapsedTime >= m_projectileConfiguration.MaxLifetime)
			Cancel();

	}

	private bool TryFindHit(float distance, out RaycastHit nearestHit) {

		nearestHit = default;
		int hitCount;

		while (true) {

			hitCount = Physics.RaycastNonAlloc(
				transform.position,
				m_direction,
				m_hits,
				distance,
				m_collisionLayers,
				QueryTriggerInteraction.Ignore
			);

			if (hitCount < m_hits.Length)
				break;

			Array.Resize(ref m_hits, m_hits.Length * 2);

		}

		float nearestDistance = float.PositiveInfinity;
		
		for (int i = 0; i < hitCount; i++) {
			
			RaycastHit hit = m_hits[i];
			Collider collider = hit.collider;
			
			if (collider == null || !collider.enabled ||
				!collider.gameObject.activeInHierarchy ||
				collider.transform.IsChildOf(transform) ||
				collider.transform.IsChildOf(m_owner.transform) ||
				hit.distance >= nearestDistance)
				continue;

			nearestDistance = hit.distance;
			nearestHit = hit;

		}

		return nearestHit.collider != null;

	}

	private void ResolveHit(RaycastHit hit) {

		if (IsFinished)
			return;

		if (m_canBeReflected && TryReflect(hit))
			return;

		Unit owner = m_owner;
		Action<Unit, RaycastHit> onHit = m_onHit;
		IsFinished = true;
		m_owner = null;
		m_onHit = null;

		try {

			if(m_projectileVisual != null)
				m_projectileVisual.PlayImpactVFX(
					hit.point, 
					hit.normal
				);

			onHit?.Invoke(owner, hit);
		
		} finally {
		
			if (this != null)
				Destroy(gameObject);
		
		}

	}

	private bool TryReflect(RaycastHit hit) {
		
		Unit attacker = m_owner;
		Unit reflector = hit.collider.GetComponentInParent<Unit>();
		
		if (reflector == null || !reflector.isActiveAndEnabled)
			return false;
		
		if (!reflector.IsAlive || reflector.IsKnockdown)
			return false;
		
		if (reflector.UnitFaction == UnitFaction.None || attacker.UnitFaction == UnitFaction.None)
			return false;

		UnitStatusEffects statusEffects = reflector.UnitStatusEffects;
		StatusEffectInstance protection = SpellReversalStatusEffect.FindActive(statusEffects);
		
		if (protection == null)
			return false;
		
		if (!TryFindReturnTarget(attacker, out Bounds targetBounds))
			return false;

		Vector3 offset = targetBounds.center - transform.position;
		float distance = offset.magnitude;
		
		if (!(distance > Mathf.Epsilon) || float.IsInfinity(distance))
			return false;

		m_owner = reflector;
		SetTrajectory(offset / distance, distance + targetBounds.extents.magnitude);
		statusEffects.Remove(protection);
	
		return true;
	
	}

	private bool TryFindReturnTarget(Unit attacker, out Bounds targetBounds) {
		
		targetBounds = default;
		Transform targetPoint = attacker.TargetPoint;
		Vector3 aimPosition = targetPoint != null && targetPoint.gameObject.activeInHierarchy
			? targetPoint.position
			: attacker.transform.position;
		
		float nearestDistance = float.PositiveInfinity;

		foreach (Collider collider in attacker.GetComponentsInChildren<Collider>()) {
		
			if (!collider.enabled || collider.isTrigger)
				continue;
			
			if ((m_collisionLayers.value & (1 << collider.gameObject.layer)) == 0)
				continue;
			
			if (collider.GetComponentInParent<Unit>() != attacker)
				continue;

			Bounds bounds = collider.bounds;
			float distance = (bounds.center - aimPosition).sqrMagnitude;
			if (distance >= nearestDistance)
				continue;

			nearestDistance = distance;
			targetBounds = bounds;
		
		}

		return nearestDistance < float.PositiveInfinity;
	
	}

	private void SetTrajectory(Vector3 direction, float distance) {
		m_direction = direction;
		m_remainingDistance = distance;
		m_elapsedTime = 0f;
		transform.rotation = Quaternion.FromToRotation(Vector3.forward, direction);
	}

	public void Cancel() {
		IsFinished = true;
		m_owner = null;
		m_onHit = null;
		Destroy(gameObject);
	}

	private void OnDisable() {
		IsFinished = true;
		m_owner = null;
		m_onHit = null;
	}

}
