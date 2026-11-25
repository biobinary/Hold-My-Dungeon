using System.Collections.Generic;
using UnityEngine;

internal readonly struct EnemyPositionAssessment {

	internal float DistanceToOpponent { get; }
	internal float DistanceToWoundedAlly { get; }
	internal float Exposure { get; }

	internal EnemyPositionAssessment(float distanceToOpponent, float distanceToWoundedAlly, float exposure) {
		DistanceToOpponent = distanceToOpponent;
		DistanceToWoundedAlly = distanceToWoundedAlly;
		Exposure = exposure;
	}

}

internal static class EnemyUtility {

	private const float ApproachWeight = 0.35f;
	private const float ApproachScaleInCells = 4f;

	internal static EnemyPositionAssessment AssessPosition(
		Unit actor, Vector2Int cell, IReadOnlyList<Unit> participants) {

		float opponentDistance = float.PositiveInfinity;
		float woundedAllyDistance = float.PositiveInfinity;
		double exposure = 0d;
		
		foreach (Unit unit in participants) {
		
			if (unit == actor)
				continue;

			Vector2Int offset = unit.GridPosition - cell;
			float distance = offset.magnitude;
			
			if (unit.UnitFaction == actor.UnitFaction) {
			
				if (unit.UnitHealth.Current < unit.UnitHealth.Max)
					woundedAllyDistance = Mathf.Min(woundedAllyDistance, distance);
				
				continue;
			
			}

			opponentDistance = Mathf.Min(
				opponentDistance, 
				distance
			);
			
			exposure += 1d / (1d + offset.sqrMagnitude);
		
		}

		return new EnemyPositionAssessment(
			opponentDistance, 
			woundedAllyDistance, 
			(float)exposure
		);
	
	}

	internal static float ScorePosition(
		EnemyPositionAssessment current,
		EnemyPositionAssessment destination,
		EnemyCombatPersonality personality,
		bool includeApproach,
		bool canHeal) {

		float score = (current.Exposure - destination.Exposure) * personality.SafetyWeight;
		if (!includeApproach)
			return score;

		float attackProgress = GetApproach(
			current.DistanceToOpponent, 
			destination.DistanceToOpponent
		);
		
		float supportProgress = canHeal
			? GetApproach(current.DistanceToWoundedAlly, destination.DistanceToWoundedAlly)
			: 0f;
		
		float approachScore = Mathf.Max(
			attackProgress * personality.DamageWeight,
			supportProgress * personality.HealingWeight
		);

		return score + ApproachWeight * Mathf.Max(0f, approachScore);
	
	}

	internal static float GetApproach(float current, float destination) {
		
		if (float.IsInfinity(current) || float.IsInfinity(destination))
			return 0f;

		return Mathf.Clamp((current - destination) / ApproachScaleInCells, -1f, 1f);
	
	}

	internal static float APCostPenalty(int cost, int maximumAP, EnemyCombatPersonality personality) =>
		personality.APCostWeight * (cost / (float)Mathf.Max(1, maximumAP));

	internal static float ScoreCast(
		Unit actor,
		EnemyCastCandidate cast,
		EnemyCombatPersonality personality,
		EnemyAbilityEstimate? prior = null) {

		AbilityTargetRules rules = cast.Ability.Definition.TargetRules;
		
		bool appliesSupportStatus = (
			rules.Relation == AbilityTargetRelation.Ally ||
			rules.Selection == AbilityTargetSelection.Self
		);
		
		float score = 0f;
		
		foreach (EnemyUnitEffectEstimate effect in cast.Estimate.UnitEffects) {
			
			Unit target = effect.Target;
			if (target == null || target.UnitHealth == null)
				continue;

			EnemyUnitEffectEstimate? previous = prior.HasValue ? 
				FindEffect(prior.Value, target) : null;
			
			int damage = effect.Damage;
			int healing = effect.Healing;
			int remainingHealth = effect.RemainingHealth;
			int maximumHealth = target.UnitHealth.Max;

			if (previous.HasValue) {
				
				int healthBefore = previous.Value.RemainingHealth;
				if (healthBefore <= 0)
					continue;

				damage = Mathf.Min(damage, healthBefore);
				remainingHealth = healthBefore - damage;
				healing = remainingHealth > 0 ? 
					Mathf.Min(healing, Mathf.Max(0, maximumHealth - remainingHealth)) : 0;
				
				remainingHealth += healing;
			
			}

			float damageFraction = damage / (float)maximumHealth;
			float healingFraction = healing / (float)maximumHealth;
			bool finisher = damage > 0 && remainingHealth == 0;
			bool isAlly = target.UnitFaction == actor.UnitFaction;
			
			if (isAlly) {
				score += healingFraction * personality.HealingWeight;
				score -= (damageFraction + (finisher ? 1f : 0f)) * personality.FriendlyRiskWeight;
			
			} else {
				
				score += damageFraction * personality.DamageWeight;
				
				if (finisher)
					score += personality.FinisherWeight;
			
				score -= healingFraction * personality.FriendlyRiskWeight;
			
			}

			if (remainingHealth > 0) {
				float statusScore = ScoreStatuses(effect.Statuses, previous);
				score += isAlly == appliesSupportStatus
					? statusScore * personality.StatusWeight
					: -statusScore * personality.FriendlyRiskWeight;
			}
		
		}

		return score;

	}

	internal static int GetEstimatedHealth(Unit unit, EnemyAbilityEstimate estimate) =>
		FindEffect(estimate, unit)?.RemainingHealth ?? (unit.UnitHealth != null ? unit.UnitHealth.Current : 0);

	private static EnemyUnitEffectEstimate? FindEffect(EnemyAbilityEstimate estimate, Unit unit) {
		foreach (EnemyUnitEffectEstimate effect in estimate.UnitEffects) {
			if (effect.Target == unit)
				return effect;
		}

		return null;
	}

	private static float ScoreStatuses(
		IReadOnlyList<EnemyStatusEstimate> statuses, EnemyUnitEffectEstimate? prior) {

		float result = 0f;
		foreach (EnemyStatusEstimate status in statuses) {

			StatusEffectDefinition definition = status.Definition;
			if (definition == null)
				continue;

			if (prior.HasValue && IncludesStatus(prior.Value.Statuses, definition))
				continue;

			float turns = status.AddedTurns / (float)Mathf.Max(1, definition.DurationTurns);
			float stacks = status.AddedStacks / (float)definition.MaxStacks;
			result += (turns + stacks) * 0.5f;

		}

		return result;
	
	}

	private static bool IncludesStatus(
		IReadOnlyList<EnemyStatusEstimate> statuses, 
		StatusEffectDefinition definition) {
		
		foreach (EnemyStatusEstimate status in statuses) {
		
			if (status.Definition == definition)
				return true;
		
		}

		return false;

	}

}
