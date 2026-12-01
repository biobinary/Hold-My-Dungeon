using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SelfAreaAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly SelfAreaAbilityDefinition m_definition;
	private readonly AbilityTarget m_target;
	private readonly float m_impactDelay;
	private readonly int m_baseDamage;
	private readonly DamageType m_damageType;
	private readonly int m_healAmount;
	private readonly List<StatusEffectDefinition> m_statusEffects;
	private readonly AbilityVFXController m_abilityVFXController;
	private readonly AbilitySFXController m_abilitySFXController;
	private readonly PersistentArea m_persistentAreaPrefab;

	public Unit Actor => m_actor;
	public int APCost => m_definition != null ? m_definition.APCost : 0;

	public SelfAreaAction(
		Unit actor,
		SelfAreaAbilityDefinition definition,
		AbilityTarget target,
		float impactDelay,
		int baseDamage,
		DamageType damageType,
		int healAmount,
		List<StatusEffectDefinition> statusEffects,
		AbilityVFXController abilityVFXController,
		PersistentArea persistentAreaPrefab = null,
		AbilitySFXController abilitySFXController = null) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_impactDelay = impactDelay;
		m_baseDamage = baseDamage;
		m_damageType = damageType;
		m_healAmount = healAmount;
		m_statusEffects = statusEffects;
		m_abilityVFXController = abilityVFXController;
		m_abilitySFXController = abilitySFXController;
		m_persistentAreaPrefab = persistentAreaPrefab;

	}

	public bool TryPrepare() {
		
		if (m_definition == null || !m_definition.HasValidAreaSettings())
			return false;

		if (!AbilityTargetValidator.IsSelectionValid(m_definition, m_actor, m_target))
			return false;

		GridSystem grid = m_actor.GridSystem;
		if (!grid.TryGetGridObject(m_actor.GridPosition, out GridObject cell))
			return false;

		return cell != null && cell.ContainsUnit(m_actor);

	}

	public IEnumerator Execute() {
		
		if (!TryPrepare())
			yield break;

		GridSystem grid = m_actor.GridSystem;
		GridMap castMap = grid.GridMap;

		if (!TryGetArea(grid, out Vector3 center, out float radiusWorld))
			yield break;

		PlayReleaseVFX(center, radiusWorld);

		if (m_impactDelay > 0f)
			yield return new WaitForSeconds(m_impactDelay);

		ResolveDamageAndStatus(center);

		SpawnPersistentArea(center, castMap, radiusWorld);

	}

	private bool TryGetArea(GridSystem grid, out Vector3 center, out float radiusWorld) {

		center = m_actor.transform.position;
		radiusWorld = m_definition.ImpactRadius;

		if (m_definition.TargetRules.RangeMode != AbilityTargetRangeMode.GridDistance)
			return true;

		if (!grid.TryGetWorldPosition(m_actor.GridPosition, out center))
			return false;

		radiusWorld *= grid.GetCellSize();
		return true;

	}

	private void PlayReleaseVFX(Vector3 center, float radiusWorld) {

		if (m_abilityVFXController == null)
			return;

		UnitVFXAnchors anchors = m_actor.GetComponent<UnitVFXAnchors>();
		AbilityVFXContext context = anchors != null ? anchors.CreateContext() : default;

		m_abilityVFXController.PlayRelease(
			m_definition.VFXProfile,
			context.WithImpact(center, Vector3.up, radiusWorld)
		);

	}

	private void ResolveDamageAndStatus(Vector3 center) {

		List<Unit> affectedUnits = new();
		AreaUnitQuery query = new();
		query.CollectAffectedUnits(
			m_definition, 
			m_actor, 
			new[] { center }, 
			affectedUnits
		);

		foreach (Unit target in affectedUnits) {
			
			if (m_baseDamage > 0) {
				
				DamageContext context = new(
					m_actor, 
					target, 
					m_damageType, 
					m_baseDamage, 
					isProjectile: false
				);
				
				DamageResolver.Resolve(context);

			}

			if (target == null || !target.isActiveAndEnabled || !target.IsAlive)
				continue;

			if (m_healAmount > 0)
				target.UnitHealth.Heal(m_healAmount);

			if (!target.IsAlive || target.IsKnockdown)
				continue;

			if (m_statusEffects != null) {
			
				foreach (StatusEffectDefinition effect in m_statusEffects) {
				
					if (effect != null)
						target.UnitStatusEffects.TryApply(effect);
				
				}

			}

			PlayImpactVFX(target);
			PlayImpactSFX(target);

		}

	}

	private void PlayImpactVFX(Unit target) {

		if (m_abilityVFXController == null)
			return;

		UnitVFXAnchors anchors = target.GetComponent<UnitVFXAnchors>();
		
		if (anchors != null)
			m_abilityVFXController.PlayImpact(
				m_definition.VFXProfile, 
				anchors.CreateContext()
			);

	}

	private void PlayImpactSFX(Unit target) {

		if (m_abilitySFXController == null)
			return;

		UnitVFXAnchors anchors = target.GetComponent<UnitVFXAnchors>();
		Transform impactAnchor = anchors != null ? anchors.Caster : null;
		
		m_abilitySFXController?.PlayImpact(
			m_definition.SFXProfile, 
			impactAnchor.position, 
			impactAnchor
		);

	}

	private void SpawnPersistentArea(Vector3 center, GridMap castMap, float radiusWorld) {

		if (m_persistentAreaPrefab == null || !m_persistentAreaPrefab.enabled ||
			!m_persistentAreaPrefab.gameObject.activeSelf)
			return;

		if (!m_actor.IsAlive || m_actor.IsKnockdown || !m_actor.IsOnGrid)
			return;

		if (!ReferenceEquals(m_actor.GridSystem.GridMap, castMap))
			return;

		PersistentArea area = Object.Instantiate(
			m_persistentAreaPrefab, 
			center, 
			m_persistentAreaPrefab.transform.rotation
		);
		
		area.Initialize(m_definition, m_actor, radiusWorld);

	}

}
