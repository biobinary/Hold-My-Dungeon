using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectileAction : IUnitAction {
	
	private readonly Unit m_actor;
	private readonly ProjectileAbilityDefinition m_definition;
	private readonly AbilityTarget m_abilityTarget;
	private readonly Projectile m_projectilePrefab;
	private readonly ProjectileConfiguration m_projectileConfiguration;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly UnitVFXAnchors m_unitVFXAnchors;

	public Unit Actor => m_actor;

	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public ProjectileAction(
		Unit actor,
		ProjectileAbilityDefinition definition,
		AbilityTarget abilityTarget, 
		Projectile projectilePrefab,
		ProjectileConfiguration projectileConfiguration,
		AbilityVFXController abilityVFXController,
		AbilitySFXController abilitySFXController = null) {

		m_actor = actor;
		m_definition = definition;
		m_abilityTarget = abilityTarget;
		m_projectilePrefab = projectilePrefab;
		m_projectileConfiguration = projectileConfiguration;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;

		m_unitVFXAnchors = 
			m_actor.GetComponent<UnitVFXAnchors>();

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

		return true;

	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		List<Projectile> projectiles = new List<Projectile>(
			m_abilityTarget.Targets.Count
		);

		try {
		
			foreach (WorldTarget target in m_abilityTarget.Targets) {
			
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

				projectiles.Add(projectile);

				if(projectile.ProjectileVisual != null) {

					projectile.ProjectileVisual.ConfigureImpactVFX(
						m_abilityVFXController,
						m_definition.VFXProfile,
						m_unitVFXAnchors != null ? m_unitVFXAnchors.CreateContext() : default
					);

				}

				LayerMask obstacles = m_definition.TargetRules.ObstacleLayers;
				LayerMask targets = m_definition.TargetRules.TargetLayers;
				LayerMask collisionLayers = obstacles | targets;

				if (m_definition.BaseDamage <= 0)
					yield break;

				if (!projectile.Launch(
					m_actor,
					targetPosition,
					m_projectileConfiguration,
					collisionLayers,
					extraTravelDistance,
					HandleHit,
					canBeReflected: true))
					yield break;

			}

			while (true) {
			
				if (m_actor == null || !m_actor.isActiveAndEnabled)
					yield break;

				if(!m_actor.IsAlive || m_actor.IsKnockdown)
					yield break;

				bool hasActiveProjectile = false;
				
				foreach (Projectile projectile in projectiles) {
				
					if (projectile != null && !projectile.IsFinished) {
						hasActiveProjectile = true;
						break;
					}

				}

				if (!hasActiveProjectile)
					yield break;

				yield return null;

			}

		} finally {
			
			foreach (Projectile projectile in projectiles) {
			
				if (projectile != null && !projectile.IsFinished)
					projectile.Cancel();
			
			}

		}

	}

	private void HandleHit(Unit source, RaycastHit hit) {

		Collider collider = hit.collider;
		Transform impactAnchor = collider != null ? collider.transform : null;
		m_abilitySFXController?.PlayImpact(m_definition.SFXProfile, hit.point, impactAnchor);

		if (collider == null)
			return;

		Unit target = collider.GetComponentInParent<Unit>();
		if (target == null)
			return;

		bool isSourceValid = (
			source != null &&
			source.isActiveAndEnabled &&
			source.IsAlive &&
			!source.IsKnockdown &&
			source.UnitFaction != UnitFaction.None
		);

		bool isTargetValid = (
			target.isActiveAndEnabled &&
			target.IsAlive &&
			!target.IsKnockdown &&
			target != source &&
			target.UnitFaction != UnitFaction.None
		);

		if (!isSourceValid || !isTargetValid)
			return;

		OnUnitHit(source, target);

	}

	protected virtual void OnUnitHit(Unit source, Unit target) {

		DamageContext context = new(
			source,
			target,
			m_definition.BaseDamageType,
			m_definition.BaseDamage,
			isProjectile: true
		);

		DamageResolver.Resolve(context);

		bool isTargetValid = (
			target != null &&
			target.isActiveAndEnabled &&
			target.IsAlive &&
			!target.IsKnockdown
		);

		if (isTargetValid) {

			foreach (StatusEffectDefinition effect in m_definition.StatusEffects) {

				if (effect == null)
					continue;

				target.UnitStatusEffects.TryApply(effect);

			}

		}

	}

}
