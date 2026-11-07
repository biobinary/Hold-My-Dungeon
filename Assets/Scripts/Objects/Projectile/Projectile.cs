using System;
using UnityEngine;

[DisallowMultipleComponent]
public class Projectile : MonoBehaviour {

	private const float EndpointTolerance = 0.01f;

	private ProjectileConfiguration m_projectileConfiguration;
	private Unit m_owner;
	private Vector3 m_direction;
	private float m_remainingDistance;
	private float m_elapsedTime;
	private int m_damage;

	private RaycastHit[] m_hits = new RaycastHit[16];

	private bool m_isLaunched;

	public bool IsFinished { get; private set; }

	public bool IsConfigurationValid(ProjectileConfiguration configuration) {
		return (
			configuration.Speed > 0f && !float.IsInfinity(configuration.Speed) &&
			configuration.MaxLifetime > 0f && !float.IsInfinity(configuration.MaxLifetime)
		);
	}

	public bool Launch(
		Unit owner, 
		Vector3 targetPosition, 
		ProjectileConfiguration configuration,
		int damage,
		float extraTravelDistance = 0f) {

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

		bool isDamageValid = damage > 0.0f;

		bool isConfigurationValid = IsConfigurationValid(configuration);

		if (!isProjectiveAvailable || 
			!isOwnerValid || 
			!isConfigurationValid || 
			!isDamageValid)
			return false;

		Vector3 offset = targetPosition - transform.position;
		float distance = offset.magnitude;
		if (!(distance > Mathf.Epsilon) || float.IsInfinity(distance))
			return false;

		m_projectileConfiguration = configuration;
		m_owner = owner;
		m_direction = offset / distance;
		m_remainingDistance = distance + Mathf.Max(0f, extraTravelDistance);
		m_elapsedTime = 0f;
		m_damage = damage;
		m_isLaunched = true;
		transform.rotation = Quaternion.FromToRotation(Vector3.forward, m_direction);
		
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
				m_projectileConfiguration.CollisionLayers,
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

		Unit source = m_owner;
		IsFinished = true;
		m_owner = null;

		try {

			// TODO:
			// - Spawn Impact VFX Prefab

			//if (m_impactVFXPrefab != null) {
			//	Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, hit.normal);
			//	GameObject impact = Instantiate(m_impactVFXPrefab, hit.point, rotation);
			//	Destroy(impact, m_impactVFXLifetime);
			//}

			Unit targetUnit = hit.collider.GetComponentInParent<Unit>();
			
			if (targetUnit != null) {

				bool isSourceValid = (
					source != null &&
					source.isActiveAndEnabled &&
					source.IsAlive &&
					!source.IsKnockdown &&
					source.UnitFaction != UnitFaction.None
				);

				bool isTargetValid = (
					targetUnit.isActiveAndEnabled &
					targetUnit.IsAlive &&
					!targetUnit.IsKnockdown &&
					targetUnit != source &&
					targetUnit.UnitFaction != UnitFaction.None
				);

				bool canDamage = (
					isSourceValid &&
					isTargetValid
				);

				if (canDamage)
					targetUnit.UnitHealth.TakeDamage(m_damage);

			}
		
		} finally {
		
			if (this != null)
				Destroy(gameObject);
		
		}

	}

	public void Cancel() {
		IsFinished = true;
		m_owner = null;
		Destroy(gameObject);
	}

	private void OnDisable() {
		IsFinished = true;
		m_owner = null;
	}

}
