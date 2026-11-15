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

	private readonly List<Unit> m_resolvedUnit = new();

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
		AbilityVFXController abilityVFXController) {

		m_actor = actor;
		m_definition = definition;
		m_target = target;
		m_impactDelay = impactDelay;
		m_baseDamage = baseDamage;
		m_damageType = damageType;
		m_healAmount = healAmount;
		m_statusEffects = statusEffects;
		m_abilityVFXController = abilityVFXController;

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
		PreviewImpactVFX();

	}

	private void ResolveDamageAndStatus() {

		m_resolvedUnit.Clear();

		List<Unit> affectedUnits = new List<Unit>();
		AreaUnitQuery query = new AreaUnitQuery();
		query.CollectAffectedUnits(m_definition, m_actor, m_target.GroundPoints, affectedUnits);

		foreach (Unit target in affectedUnits) {

			if(m_baseDamage > 0.0f) {

				DamageContext context = new(
					m_actor,
					target,
					m_damageType,
					m_baseDamage,
					isProjectile: false
				);

				DamageResolver.Resolve(context);

			}

			bool isTargetValid = (
				target.isActiveAndEnabled &
				target.IsAlive &&
				!target.IsKnockdown
			);

			if (isTargetValid) {

				if (m_healAmount > 0.0f) {

					UnitHealth unitHealth = target.UnitHealth;

					if (unitHealth != null)
						unitHealth.Heal(m_healAmount);

				}

				if (m_statusEffects != null) {
				
					foreach (StatusEffectDefinition effect in m_statusEffects) {

						if (effect == null)
							continue;

						target.UnitStatusEffects.TryApply(effect);

					}

				}

				m_resolvedUnit.Add(target);

			}

		}

	}

	private void PreviewImpactVFX() {

		if (m_abilityVFXController == null)
			return;

		foreach (Unit unit in m_resolvedUnit) {

			UnitVFXAnchors anchors = unit.GetComponent<UnitVFXAnchors>();

			if(anchors == null)
				continue;

			AbilityVFXContext resolvedUnitContext = anchors.CreateContext();

			m_abilityVFXController.PlayImpact(
				m_definition.VFXProfile,
				resolvedUnitContext
			);	

		}

	}

}
