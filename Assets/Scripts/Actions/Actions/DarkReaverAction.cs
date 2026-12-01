using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DarkReaverAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly DarkReaverAbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly Projectile m_projectilePrefab;
	private readonly ProjectileConfiguration m_projectileConfiguration;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public DarkReaverAction(
		Unit actor,
		DarkReaverAbilityDefinition definition,
		AbilityTarget target,
		Projectile projectilePrefab,
		ProjectileConfiguration projectileConfiguration,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_projectilePrefab = projectilePrefab;
		m_projectileConfiguration = projectileConfiguration;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;
	}

	public bool TryPrepare() {

		if (m_definition == null || !m_definition.HasValidConfiguration)
			return false;

		return AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target);
	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		UnitVFXAnchors anchors = m_actor.GetComponent<UnitVFXAnchors>();
		
		if (m_abilityVFXController != null && anchors != null)
			m_abilityVFXController.PlayRelease(
				m_definition.VFXProfile, 
				anchors.CreateContext()
			);

		Unit primaryTarget = m_target.TargetUnit;
		Vector3 primaryOrigin = primaryTarget.TargetPoint != null
			? primaryTarget.TargetPoint.position
			: primaryTarget.transform.position;

		PlayImpact(primaryTarget, primaryOrigin, Vector3.up);
		ResolveDamage(primaryTarget, isProjectile: false);

		if (m_definition.MaxJumps == 0)
			yield break;

		HashSet<Unit> hitUnits = new() { primaryTarget };
		Stack<Vector3> jumpOrigins = new();
		jumpOrigins.Push(primaryOrigin);
		AbilityTargetRules rules = m_definition.TargetRules;
		LayerMask collisionLayers = rules.ObstacleLayers | rules.TargetLayers;

		for (int jump = 0; jump < m_definition.MaxJumps; jump++) {

			if (!CanContinueChain())
				yield break;

			if (!TryFindNextJump(jumpOrigins, hitUnits, collisionLayers,
				out Vector3 origin, out Unit target, out Vector3 targetPosition))
				yield break;

			Projectile projectile = Object.Instantiate(m_projectilePrefab, origin, Quaternion.identity);
			bool hitTarget = false;
			Vector3 nextOrigin = default;

			try {

				if (!projectile.Launch(
					m_actor,
					targetPosition,
					m_projectileConfiguration,
					collisionLayers,
					extraTravelDistance: 0f,
					onHit: HandleHit,
					canBeReflected: false))
					yield break;

				while (projectile != null && !projectile.IsFinished) {
					
					if (!CanContinueChain())
						yield break;

					yield return null;

				}
			
			} finally {
			
				if (projectile != null && !projectile.IsFinished)
					projectile.Cancel();
			
			}

			if (!hitTarget)
				yield break;

			jumpOrigins.Push(nextOrigin);

			void HandleHit(Unit _, RaycastHit hit) {
				
				if (!CanContinueChain() || !IsValidEnemy(target))
					return;

				Collider collider = hit.collider;
				if (collider == null || collider.GetComponentInParent<Unit>() != target)
					return;

				if (Vector3.Distance(origin, hit.point) > m_definition.NearDistance)
					return;

				if (!hitUnits.Add(target))
					return;

				nextOrigin = collider.bounds.center;
				PlayImpact(target, hit.point, hit.normal);
				ResolveDamage(target, isProjectile: true);
				hitTarget = true;

			}

		}

	}

	private bool TryFindNextJump(
		Stack<Vector3> jumpOrigins,
		HashSet<Unit> hitUnits,
		LayerMask collisionLayers,
		out Vector3 origin,
		out Unit target,
		out Vector3 targetPosition) {

		while (jumpOrigins.Count > 0) {

			origin = jumpOrigins.Peek();
			if (TryFindNextTarget(origin, hitUnits, collisionLayers, out target, out targetPosition))
				return true;

			jumpOrigins.Pop();

		}

		origin = default;
		target = null;
		targetPosition = default;
		
		return false;

	}

	private bool TryFindNextTarget(
		Vector3 origin,
		HashSet<Unit> hitUnits,
		LayerMask collisionLayers,
		out Unit target,
		out Vector3 targetPosition) {

		target = null;
		targetPosition = default;
		float nearestDistance = float.PositiveInfinity;
		float radius = m_definition.NearDistance;
		Collider[] colliders = Physics.OverlapSphere(
			origin, radius, m_definition.TargetRules.TargetLayers, QueryTriggerInteraction.Ignore);

		foreach (Collider collider in colliders) {
			
			Unit candidate = collider.GetComponentInParent<Unit>();
			if (!IsValidEnemy(candidate) || hitUnits.Contains(candidate))
				continue;

			Bounds bounds = collider.bounds;
			Vector3 offset = bounds.center - origin;
			float distance = offset.magnitude;
			if (distance <= Mathf.Epsilon)
				continue;

			Vector3 direction = offset / distance;
			float travelDistance = Mathf.Min(radius, distance + bounds.extents.magnitude);
			if (!TryGetFirstHit(origin, direction, travelDistance, collisionLayers, out RaycastHit hit))
				continue;

			if (hit.distance >= nearestDistance || 
				hit.collider.GetComponentInParent<Unit>() != candidate)
				continue;

			nearestDistance = hit.distance;
			target = candidate;
			targetPosition = origin + direction * travelDistance;
		
		}

		return target != null;

	}

	private bool TryGetFirstHit(
		Vector3 origin,
		Vector3 direction,
		float distance,
		LayerMask collisionLayers,
		out RaycastHit nearestHit) {

		nearestHit = default;
		float nearestDistance = float.PositiveInfinity;
		RaycastHit[] hits = Physics.RaycastAll(
			origin, direction, distance, collisionLayers, QueryTriggerInteraction.Ignore);

		foreach (RaycastHit hit in hits) {
		
			Collider collider = hit.collider;
			if (collider == null || collider.transform.IsChildOf(m_actor.transform))
				continue;

			if (hit.distance >= nearestDistance)
				continue;

			nearestDistance = hit.distance;
			nearestHit = hit;
		
		}

		return nearestHit.collider != null;

	}

	private bool CanContinueChain() {

		if (m_actor == null || !m_actor.isActiveAndEnabled)
			return false;

		if (!m_actor.IsAlive || m_actor.IsKnockdown)
			return false;

		return m_actor.IsOnGrid && m_actor.UnitFaction != UnitFaction.None;

	}

	private bool IsValidEnemy(Unit target) {

		if (target == null || !target.isActiveAndEnabled)
			return false;

		if (!target.IsAlive || target.IsKnockdown)
			return false;

		if (!target.IsOnGrid || target.GridSystem != m_actor.GridSystem)
			return false;

		return AbilityTargetValidator.IsRelationValid(
			AbilityTargetRelation.Enemy, 
			m_actor, 
			target
		);

	}

	private void PlayImpact(Unit target, Vector3 hitPoint, Vector3 hitNormal) {

		Transform fallbackAnchor = target.TargetPoint != null ? target.TargetPoint : target.transform;
		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, hitPoint, fallbackAnchor);

		if (m_abilityVFXController == null)
			return;

		UnitVFXAnchors anchors = target.GetComponent<UnitVFXAnchors>();
		AbilityVFXContext context = anchors != null
			? anchors.CreateContext()
			: new AbilityVFXContext(fallbackAnchor, fallbackAnchor, fallbackAnchor, null, fallbackAnchor);

		m_abilityVFXController.PlayImpact(
			m_definition.VFXProfile,
			context.WithImpact(hitPoint, hitNormal)
		);

	}

	private void ResolveDamage(Unit target, bool isProjectile) {

		DamageContext context = new(
			m_actor, 
			target, 
			DamageType.None, 
			m_definition.BaseDamage, 
			isProjectile
		);
		
		DamageResolver.Resolve(context);

	}

}
