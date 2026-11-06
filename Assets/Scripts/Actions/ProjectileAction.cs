using System.Collections;
using UnityEngine;

public class ProjectileAction : IUnitAction {
	
	private readonly Unit m_actor;
	private readonly int m_APCost;
	private readonly AbilityTarget m_abilityTarget;
	private readonly Projectile m_projectilePrefab;
	private readonly ProjectileConfiguration m_projectileConfiguration;

	public Unit Actor => m_actor;

	public int APCost => m_APCost;

	public ProjectileAction(
		Unit actor,
		int APCost, 
		AbilityTarget abilityTarget, 
		Projectile projectilePrefab,
		ProjectileConfiguration projectileConfiguration) {

		m_actor = actor;
		m_APCost = APCost;
		m_abilityTarget = abilityTarget;
		m_projectilePrefab = projectilePrefab;
		m_projectileConfiguration = projectileConfiguration;

	}

	public bool TryPrepare() {

		if (m_actor == null || 
			!m_actor.isActiveAndEnabled ||
			m_actor.ProjectileOrigin == null ||
			!m_actor.ProjectileOrigin.gameObject.activeInHierarchy)
			return false;

		if (m_projectilePrefab == null)
			return false;

		if (m_abilityTarget.Targets == null || m_abilityTarget.Targets.Count != 1)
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

		float distanceSquared = (target.Position - m_actor.ProjectileOrigin.position).sqrMagnitude;
		return distanceSquared > Mathf.Epsilon && !float.IsInfinity(distanceSquared);

	}

	public IEnumerator Execute() {

		Vector3 targetPosition = m_abilityTarget.Targets[0].Position;
		Projectile projectile = Object.Instantiate(
			m_projectilePrefab,
			m_actor.ProjectileOrigin.position,
			Quaternion.identity
		);

		try {
		
			if (!projectile.Launch(m_actor, targetPosition, m_projectileConfiguration))
				yield break;

			while (projectile != null && !projectile.IsFinished) {
			
				if (m_actor == null || !m_actor.isActiveAndEnabled)
					yield break;

				yield return null;

			}

		} finally {
			
			if (projectile != null)
				projectile.Cancel();

		}

	}

}
