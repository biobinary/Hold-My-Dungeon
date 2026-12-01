using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class GroundAreaAction : IUnitAction {

	private readonly Unit m_actor;
	private readonly AbilityDefinition m_definition;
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

	public GroundAreaAction(
		Unit actor, 
		AbilityDefinition definition, 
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

		if (!AbilityTargetValidator.TryGetGroundAreaTargetCount(
			m_definition, 
			out _))
			return false;

		return AbilityTargetValidator.IsSelectionValid(
			m_definition, 
			m_actor, 
			m_target
		);

	}

	public IEnumerator Execute() {

		if (!TryPrepare())
			yield break;

		GridSystem grid = m_actor.GridSystem;
		GridMap castMap = grid.GridMap;
		AbilitySFXProfile sfxProfile = m_definition.SFXProfile;
		bool hasImpactSFX = m_abilitySFXController != null &&
			sfxProfile != null &&
			sfxProfile.HasImpact;

		List<Vector3> areaCenters = null;
		
		if (m_persistentAreaPrefab != null || hasImpactSFX)
			areaCenters = new List<Vector3>(m_target.GroundPoints.Count);

		bool useGridDistance =
			m_definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance;

		float radiusWorld = m_definition.ImpactRadius;
		if (useGridDistance)
			radiusWorld *= grid.GetCellSize();

		UnitVFXAnchors anchors = m_actor.GetComponent<UnitVFXAnchors>();
		AbilityVFXContext casterContext = 
			anchors != null ? anchors.CreateContext() : default;

		foreach (Vector3 point in m_target.GroundPoints) {

			Vector3 center = point;
			
			if (useGridDistance &&
				grid.TryGetGridPosition(point, out Vector2Int cell) &&
				grid.TryGetWorldPosition(cell, out Vector3 cellCenter)) {
			
				center = cellCenter;
			
			}

			areaCenters?.Add(center);

			if (m_abilityVFXController != null) {

				AbilityVFXContext releaseConntext = casterContext.WithImpact(
					center, 
					Vector3.up, 
					radiusWorld
				);
				
				m_abilityVFXController.PlayRelease(
					m_definition.VFXProfile, 
					releaseConntext
				);

			}

		}

		if(m_impactDelay > 0.0f)
			yield return new WaitForSeconds(m_impactDelay);

		ResolveDamageAndStatus();

		if (hasImpactSFX) {
			foreach (Vector3 center in areaCenters)
				m_abilitySFXController.PlayImpact(sfxProfile, center);
		}

		if (areaCenters != null && m_persistentAreaPrefab != null)
			SpawnPersistentAreas(areaCenters, castMap, radiusWorld);
	
	}

	private void SpawnPersistentAreas(IReadOnlyList<Vector3> centers, GridMap castMap, float radiusWorld) {

		if (m_persistentAreaPrefab == null)
			return;

		if (!m_persistentAreaPrefab.enabled || !m_persistentAreaPrefab.gameObject.activeSelf)
			return;

		Quaternion rotation = m_persistentAreaPrefab.transform.rotation;
		
		foreach (Vector3 center in centers) {

			if (!m_actor.IsAlive || m_actor.IsKnockdown || !m_actor.IsOnGrid)
				return;

			if (!ReferenceEquals(m_actor.GridSystem.GridMap, castMap))
				return;

			PersistentArea area = Object.Instantiate(
				m_persistentAreaPrefab,
				center,
				rotation
			);

			area.Initialize(m_definition, m_actor, radiusWorld);
		
		}

	}

	private void ResolveDamageAndStatus() {

		List<Unit> affectedUnits = new List<Unit>();
		AreaUnitQuery query = new AreaUnitQuery();
		query.CollectAffectedUnits(m_definition, m_actor, m_target.GroundPoints, affectedUnits);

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

}
