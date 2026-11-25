using System;
using System.Collections.Generic;
using UnityEngine;

internal readonly struct EnemyStatusEstimate {

	internal StatusEffectDefinition Definition { get; }
	internal int AddedTurns { get; }
	internal int AddedStacks { get; }

	internal EnemyStatusEstimate(StatusEffectDefinition definition, int addedTurns, int addedStacks) {
		Definition = definition;
		AddedTurns = addedTurns;
		AddedStacks = addedStacks;
	}

}

internal readonly struct EnemyUnitEffectEstimate {

	internal Unit Target { get; }
	internal int Damage { get; }
	internal int Healing { get; }
	internal int RemainingHealth { get; }
	internal IReadOnlyList<EnemyStatusEstimate> Statuses { get; }

	internal EnemyUnitEffectEstimate(
		Unit target,
		int damage,
		int healing,
		int remainingHealth,
		IReadOnlyList<EnemyStatusEstimate> statuses) {

		Target = target;
		Damage = damage;
		Healing = healing;
		RemainingHealth = remainingHealth;
		Statuses = statuses;
	}

}

internal readonly struct EnemyAbilityEstimate {

	internal IReadOnlyList<EnemyUnitEffectEstimate> UnitEffects { get; }
	internal DamageType DamageType { get; }
	internal GridObject MoveDestination { get; }

	internal EnemyAbilityEstimate(
		IReadOnlyList<EnemyUnitEffectEstimate> unitEffects,
		DamageType damageType,
		GridObject moveDestination = null) {

		UnitEffects = unitEffects;
		DamageType = damageType;
		MoveDestination = moveDestination;
	}

}

internal sealed class EnemyAbilityEffectEstimator {

	private readonly AreaUnitQuery m_areaQuery = new();
	private readonly List<Unit> m_areaHits = new();
	private readonly Dictionary<Unit, int> m_hitCounts = new();
	private readonly Dictionary<StatusEffectDefinition, int> m_statusCounts = new();

	internal static bool TryReadEffects(AbilityDefinition definition, out AbilityEffects effects) {
		
		effects = default;
		
		if (definition == null || definition.TargetRules == null)
			return false;

		return definition.TryGetEffect(out effects);

	}

	internal EnemyAbilityEstimate Estimate(
		AbilityDefinition definition, 
		AbilityTarget selection, 
		AbilityEffects effects, 
		List<Unit> participants,
		MovementPlan projectedMove) {

		if (effects.MovesCaster) {
			return new EnemyAbilityEstimate(
				Array.Empty<EnemyUnitEffectEstimate>(), 
				effects.DamageType, 
				selection.GridCell
			);
		}

		CollectHits(definition, selection, projectedMove);
		CountConfiguredStatuses(effects.StatusEffects);

		List<EnemyUnitEffectEstimate> estimates = new(m_hitCounts.Count);
		
		foreach (KeyValuePair<Unit, int> hit in m_hitCounts) {
		
			Unit target = hit.Key;
			EnemyUnitEffectEstimate estimate = EstimateUnit(
				target, 
				hit.Value, 
				effects, 
				participants.Contains(target)
			);
			
			if (estimate.Damage > 0 || estimate.Healing > 0 || estimate.Statuses.Count > 0)
				estimates.Add(estimate);

		}

		return new EnemyAbilityEstimate(
			estimates, 
			effects.DamageType
		);

	}

	private void CollectHits(
		AbilityDefinition definition, AbilityTarget selection, MovementPlan projectedMove) {
		
		m_hitCounts.Clear();

		if (definition.TargetRules.Selection == AbilityTargetSelection.SelfArea) {
			
			Unit caster = selection.Caster;
			Vector3 center = projectedMove != null ? 
				projectedMove.DestinationPosition : caster.transform.position;

			if (definition.TargetRules.RangeMode == AbilityTargetRangeMode.GridDistance) {
			
				Vector2Int cell = projectedMove != null ? 
					projectedMove.Destination : caster.GridPosition;
				
				if (!caster.GridSystem.TryGetWorldPosition(cell, out center))
					return;
			
			}

			Vector3[] centers = { 
				center 
			};
			
			if (projectedMove == null)
				m_areaQuery.CollectAffectedUnits(
					definition, 
					caster, 
					centers,
					m_areaHits
				);
			
			else
				m_areaQuery.CollectAffectedUnitsAfterMove(
					definition, 
					caster, 
					centers, 
					projectedMove, 
					m_areaHits
				);

			foreach (Unit target in m_areaHits)
				CountHit(target);

			return;
		
		}
		
		if (selection.TargetUnit != null) {
			CountHit(selection.TargetUnit);
			return;
		}

		if (selection.Targets != null) {
			
			foreach (WorldTarget target in selection.Targets) {
			
				if (target.Collider != null)
					CountHit(target.Collider.GetComponentInParent<Unit>());
			
			}
			
			return;

		}

		if (selection.GroundPoints != null) {
			
			if (projectedMove == null) {
				
				m_areaQuery.CollectAffectedUnits(
					definition, 
					selection.Caster, 
					selection.GroundPoints, 
					m_areaHits
				);
			
			} else {
				
				m_areaQuery.CollectAffectedUnitsAfterMove(
					definition, 
					selection.Caster, 
					selection.GroundPoints, 
					projectedMove,
					m_areaHits
				);
			
			}
			
			foreach (Unit target in m_areaHits)
				CountHit(target);
			
			return;

		}

		if (definition.TargetRules.Selection == AbilityTargetSelection.Self)
			CountHit(selection.Caster);

	}

	private void CountHit(Unit unit) {
		
		if (unit == null || unit.UnitHealth == null || !unit.UnitHealth.HasHealth)
			return;

		m_hitCounts.TryGetValue(
			unit, 
			out int count
		);
		
		m_hitCounts[unit] = count + 1;

	}

	private void CountConfiguredStatuses(IReadOnlyList<StatusEffectDefinition> definitions) {
		
		m_statusCounts.Clear();
		
		if (definitions == null)
			return;

		foreach (StatusEffectDefinition definition in definitions) {
		
			if (definition == null || definition.DurationTurns <= 0)
				continue;

			m_statusCounts.TryGetValue(definition, out int count);
			m_statusCounts[definition] = count + 1;

		}

	}

	private EnemyUnitEffectEstimate EstimateUnit(
		Unit target, 
		int hits, 
		AbilityEffects effects, 
		bool isParticipant) {
		
		UnitHealth health = target.UnitHealth;
		int remainingHealth = health.Current;
		
		long damage = 0;
		long healing = 0;
		
		int statusApplications = 0;
		
		for (int hit = 0; hit < hits; hit++) {
		
			int damageThisHit = Mathf.Min(
				effects.BaseDamage, 
				remainingHealth
			);
			
			remainingHealth -= damageThisHit;
			damage += damageThisHit;

			if (remainingHealth <= 0)
				break;

			if (target.IsKnockdown)
				continue;

			int healThisHit = Mathf.Min(
				effects.HealAmount, 
				Mathf.Max(
					0, 
					health.Max - remainingHealth
				)
			);
		
			remainingHealth += healThisHit;
			healing += healThisHit;
			
			statusApplications++;
		
		}

		IReadOnlyList<EnemyStatusEstimate> statuses = Array.Empty<EnemyStatusEstimate>();
		
		if (remainingHealth > 0 && isParticipant)
			statuses = EstimateStatuses(
				target, 
				statusApplications
			);

		return new EnemyUnitEffectEstimate(
			target, 
			(int)Math.Min(damage, int.MaxValue), 
			(int)Math.Min(healing, int.MaxValue),
			remainingHealth, 
			statuses
		);

	}

	private IReadOnlyList<EnemyStatusEstimate> EstimateStatuses(Unit target, int applications) {
		
		if (applications == 0 || m_statusCounts.Count == 0)
			return Array.Empty<EnemyStatusEstimate>();

		UnitStatusEffects statuses = target.UnitStatusEffects;
		if (statuses == null || !statuses.isActiveAndEnabled)
			return Array.Empty<EnemyStatusEstimate>();

		List<EnemyStatusEstimate> estimates = new();

		foreach (KeyValuePair<StatusEffectDefinition, int> count in m_statusCounts) {
			
			StatusEffectDefinition definition = count.Key;
			if (!statuses.CanApply(definition))
				continue;

			StatusEffectInstance current = FindActiveStatus(
				statuses.ActiveEffects, 
				definition
			);
			
			if (current != null && definition.ReapplyMode == StatusEffectReapplyMode.Ignore)
				continue;

			int addedStacks = current == null ? 1 : 0;
			int addedTurns = Mathf.Max(
				0,  definition.DurationTurns - (current?.RemainingTurns ?? 0)
			);
		
			if (definition.ReapplyMode == StatusEffectReapplyMode.StackAndRefresh) {
				
				int availableStacks = Mathf.Max(
					0,  definition.MaxStacks - (current?.Stacks ?? 0)
				);
				
				addedStacks = (int)Math.Min(
					availableStacks, 
					(long)applications * count.Value
				);
			
			}

			if (addedTurns > 0 || addedStacks > 0)
				estimates.Add(
					new EnemyStatusEstimate(
						definition, 
						addedTurns, 
						addedStacks
					)
				);
		
		}

		return estimates;
	}

	private static StatusEffectInstance FindActiveStatus(
		IReadOnlyList<StatusEffectInstance> statuses, StatusEffectDefinition definition) {

		foreach (StatusEffectInstance status in statuses) {
			
			if (status.Definition == definition)
				return status;

		}

		return null;

	}

}
