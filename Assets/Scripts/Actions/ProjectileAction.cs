using System.Collections;
using UnityEngine;

public class ProjectileAction : IUnitAction {
	
	private readonly Unit m_actor;
	private readonly int m_APCost;
	private readonly AbilityDefinition m_definition;
	private readonly AbilityTarget m_abilityTarget;
	private readonly Projectile m_projectilePrefab;
	private readonly ProjectileConfiguration m_projectileConfiguration;
	private readonly int m_baseDamage;

	public Unit Actor => m_actor;

	public int APCost => m_APCost;

	public ProjectileAction(
		Unit actor,
		int APCost, 
		AbilityDefinition definition,
		AbilityTarget abilityTarget, 
		Projectile projectilePrefab,
		ProjectileConfiguration projectileConfiguration,
		int baseDamage) {

		m_actor = actor;
		m_APCost = APCost;
		m_definition = definition;
		m_abilityTarget = abilityTarget;
		m_projectilePrefab = projectilePrefab;
		m_projectileConfiguration = projectileConfiguration;
		m_baseDamage = baseDamage;

	}

	public bool TryPrepare() {

		if (m_actor == null ||  !m_actor.isActiveAndEnabled)
			return false;

		if (!m_actor.IsAlive || m_actor.IsKnockdown)
			return false;

		if( m_actor.ProjectileOrigin == null || 
			!m_actor.ProjectileOrigin.gameObject.activeInHierarchy)
			return false;

		if (m_projectilePrefab == null)
			return false;

		if (!AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_abilityTarget))
			return false;

		WorldTarget target = m_abilityTarget.Targets[0];
		Collider collider = target.Collider;

		bool isColliderValid = (
			collider != null &&
			collider.enabled &&
			!collider.isTrigger &&
			!collider.transform.IsChildOf(m_actor.transform)
		);

		if (!target.HasHit || 
			!isColliderValid ||
			(m_projectileConfiguration.CollisionLayers.value & (1 << collider.gameObject.layer)) == 0)
			return false;

		Unit targetUnit = collider.GetComponentInParent<Unit>();
		if (targetUnit != null && 
			(!targetUnit.isActiveAndEnabled || !targetUnit.IsAlive || targetUnit.IsKnockdown))
			return false;

		float distanceSquared = (target.Position - m_actor.ProjectileOrigin.position).sqrMagnitude;
		return distanceSquared > Mathf.Epsilon && !float.IsInfinity(distanceSquared);

	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		WorldTarget target = m_abilityTarget.Targets[0];
		Vector3 targetPosition = target.Position;
		float extraTravelDistance = 0f;

		Unit targetUnit = target.Collider.GetComponentInParent<Unit>();
		if (targetUnit != null) {
			Bounds hurtboxBounds = target.Collider.bounds;
			targetPosition = hurtboxBounds.center;
			extraTravelDistance = hurtboxBounds.extents.magnitude;
		}

		Projectile projectile = Object.Instantiate(
			m_projectilePrefab,
			m_actor.ProjectileOrigin.position,
			Quaternion.identity
		);

		try {
		
			if (!projectile.Launch(
				m_actor, 
				targetPosition, 
				m_projectileConfiguration, 
				m_baseDamage,
				extraTravelDistance))
				yield break;

			while (projectile != null && !projectile.IsFinished) {
			
				if (m_actor == null || !m_actor.isActiveAndEnabled)
					yield break;

				if(!m_actor.IsAlive || m_actor.IsKnockdown)
					yield break;

				yield return null;

			}

		} finally {
			
			if (projectile != null)
				projectile.Cancel();

		}

	}

}
