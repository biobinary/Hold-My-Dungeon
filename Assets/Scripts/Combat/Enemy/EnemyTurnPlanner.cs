using System.Collections.Generic;
using UnityEngine;

internal enum EnemyTurnDecisionKind {

	EndTurn,
	Cast,
	MoveThenCast,
	Move

}

internal readonly struct EnemyTurnDecision {

	internal MovementPlan Move { get; }
	internal EnemyCastCandidate Cast { get; }
	internal bool HasCast => Cast.Ability != null;
	internal int APCost => (Move?.APCost ?? 0) + (HasCast ? Cast.APCost : 0);

	internal EnemyTurnDecisionKind Kind {

		get {

			if (Move == null)
				return HasCast ? EnemyTurnDecisionKind.Cast : EnemyTurnDecisionKind.EndTurn;

			return HasCast ? EnemyTurnDecisionKind.MoveThenCast : EnemyTurnDecisionKind.Move;

		}
	}

	internal EnemyTurnDecision(MovementPlan move, EnemyCastCandidate cast = default) {

		Move = move;
		Cast = cast;

	}

}

internal sealed class EnemyTurnPlanner {

	private const int MaxMoveOrigins = 8;
	private const int MaxFollowUpStartsPerOrigin = 3;

	private readonly EnemyCandidateGenerator m_generator;
	private readonly MovementRangeQuery m_movementRange;
	private readonly Dictionary<Vector2Int, MovementPlan> m_reachable = new();
	private readonly List<MoveOption> m_moveOptions = new();
	private readonly List<EnemyCastCandidate> m_casts = new();
	private readonly List<ScoredDecision> m_followUpStarts = new();

	internal EnemyTurnPlanner(GridSystem grid, CombatManager combatManager) {
		m_generator = new EnemyCandidateGenerator(combatManager);
		m_movementRange = new MovementRangeQuery(grid);
	}

	internal EnemyTurnDecision Choose(
		Unit actor, 
		EnemyCombatPersonality personality, 
		ISet<Vector2Int> excludedDestinations = null) {

		if (personality == null || !m_generator.BeginDecision(actor))
			return default;

		int availableAP = actor.ActionPoints.Current;

		if (availableAP <= 0)
			return default;

		EnemyPositionAssessment positionAssesment = AssessPosition(
			actor, 
			actor.GridPosition
		);
		
		DecisionContext context = new(
			actor, 
			personality, 
			positionAssesment,
			availableAP, 
			actor.ActionPoints.Max, 
			excludedDestinations
		);

		ScoredDecision best = default;
		EvaluateCasts(
			context, 
			null, 
			positionAssesment, 
			ref best
		);
		
		CollectMoveOptions(context);

		int originCount = Mathf.Min(MaxMoveOrigins, m_moveOptions.Count);

		for (int sample = 0; sample < originCount; sample++) {

			MoveOption option = TakeMoveOption(context, sample % 4);
			float moveScore = ScorePosition(context, positionAssesment, option.Position, includeApproach: true) -
				APCostPenalty(context, option.Plan.APCost);
			Consider(new ScoredDecision(new EnemyTurnDecision(option.Plan), moveScore), ref best);
			EvaluateCasts(context, option.Plan, option.Position, ref best);

		}

		return best.Decision;

	}

	private void CollectMoveOptions(DecisionContext context) {

		m_moveOptions.Clear();
		Unit actor = context.Actor;
		UnitMotor motor = actor.UnitMotor;

		if (motor == null || !motor.isActiveAndEnabled || motor.Controller == null)
			return;

		m_movementRange.GetReachablePlans(
			actor, 
			motor.Controller, 
			context.AvailableAP, 
			m_reachable
		);

		foreach (MovementPlan plan in m_reachable.Values) {

			if (plan.APCost <= 0 || plan.APCost > context.AvailableAP || context.IsExcluded(plan.Destination))
				continue;

			m_moveOptions.Add(new MoveOption(plan, AssessPosition(actor, plan.Destination)));

		}
	}

	private MoveOption TakeMoveOption(DecisionContext context, int category) {

		int selectedIndex = 0;

		for (int i = 1; i < m_moveOptions.Count; i++) {

			if (PrefersMove(context, m_moveOptions[i], m_moveOptions[selectedIndex], category))
				selectedIndex = i;

		}

		MoveOption selected = m_moveOptions[selectedIndex];
		m_moveOptions.RemoveAt(selectedIndex);

		return selected;

	}

	private bool PrefersMove(
		DecisionContext context, 
		MoveOption candidate, 
		MoveOption current, 
		int category) {

		if (category != 2) {

			bool candidateLeavesCast = context.AvailableAP - candidate.Plan.APCost >= m_generator.MinimumCastCost;
			bool currentLeavesCast = context.AvailableAP - current.Plan.APCost >= m_generator.MinimumCastCost;

			if (candidateLeavesCast != currentLeavesCast)
				return candidateLeavesCast;

		}

		int priority = MovePriority(context, candidate, category).CompareTo(MovePriority(context, current, category));

		if (priority != 0)
			return priority > 0;

		int cost = candidate.Plan.APCost.CompareTo(current.Plan.APCost);

		if (cost != 0)
			return cost < 0;

		Vector2Int candidateCell = candidate.Plan.Destination;
		Vector2Int currentCell = current.Plan.Destination;

		return candidateCell.x != currentCell.x ? candidateCell.x < currentCell.x : candidateCell.y < currentCell.y;

	}

	private float MovePriority(DecisionContext context, MoveOption option, int category) {

		EnemyPositionAssessment current = context.CurrentPosition;
		EnemyPositionAssessment destination = option.Position;
		float cost = APCostPenalty(context, option.Plan.APCost);

		switch (category) {

			case 0:
				return EnemyUtility.GetApproach(
					current.DistanceToOpponent, 
					destination.DistanceToOpponent) - cost;
			
			case 1 
				when m_generator.HasReadyHealingAbility && 
					 !float.IsInfinity(current.DistanceToWoundedAlly):
					return EnemyUtility.GetApproach(
						current.DistanceToWoundedAlly, 
						destination.DistanceToWoundedAlly) - cost;
			
			case 2:
				return current.Exposure - destination.Exposure - cost * 0.25f;
			
			default:
				return ScorePosition(
					context, 
					current, 
					destination, 
					includeApproach: true) * 0.5f - cost;

		}
	}

	private void EvaluateCasts(
		DecisionContext context, 
		MovementPlan move, 
		EnemyPositionAssessment origin, 
		ref ScoredDecision best) {

		m_generator.Collect(move, m_casts);
		m_followUpStarts.Clear();
		
		float followUpWeight = context.Personality.FollowUpWeight;

		foreach (EnemyCastCandidate cast in m_casts) {

			GridObject relocation = cast.Estimate.MoveDestination;

			if (relocation != null && context.IsExcluded(relocation.gridPosition))
				continue;

			EnemyTurnDecision decision = new(move, cast);
			
			float score = (
				EnemyUtility.ScoreCast(context.Actor, cast, context.Personality) - 
				APCostPenalty(context, decision.APCost)
			);

			if (relocation != null) {
				
				EnemyPositionAssessment destination = AssessPosition(
					context.Actor, 
					relocation.gridPosition
				);

				score += ScorePosition(
					context, 
					context.CurrentPosition, 
					destination, 
					includeApproach: true
				);
			
			} else {
				
				score += ScorePosition(
					context, 
					context.CurrentPosition, 
					origin, 
					includeApproach: false
				);

			}

			if (float.IsNaN(score) || float.IsInfinity(score))
				continue;

			ScoredDecision scored = new(decision, score);
			Consider(scored, ref best);

			if (relocation != null || followUpWeight <= 0f || decision.APCost >= context.AvailableAP)
				continue;

			if (EnemyUtility.GetEstimatedHealth(context.Actor, cast.Estimate) > 0)
				RememberFollowUpStart(scored);

		}

		foreach (ScoredDecision first in m_followUpStarts) {

			float nextScore = BestFollowUp(context, first.Decision, origin);
			float bonus = Mathf.Clamp01(nextScore) * followUpWeight;
			
			Consider(
				new ScoredDecision(first.Decision, first.Score + bonus), 
				ref best
			);

		}
	}

	private void RememberFollowUpStart(ScoredDecision candidate) {

		int index = 0;

		while (index < m_followUpStarts.Count && !IsPreferred(candidate, m_followUpStarts[index]))
			index++;

		if (index >= MaxFollowUpStartsPerOrigin)
			return;

		m_followUpStarts.Insert(index, candidate);

		if (m_followUpStarts.Count > MaxFollowUpStartsPerOrigin)
			m_followUpStarts.RemoveAt(MaxFollowUpStartsPerOrigin);

	}

	private float BestFollowUp(DecisionContext context, EnemyTurnDecision first, EnemyPositionAssessment origin) {

		int remainingAP = context.AvailableAP - first.APCost;
		EnemyCastCandidate firstCast = first.Cast;
		
		float best = 0f;

		foreach (EnemyCastCandidate next in m_casts) {

			if (next.APCost > remainingAP)
				continue;

			if (next.Ability == firstCast.Ability && firstCast.Ability.Definition.Cooldown > 0)
				continue;

			if (!StillHasTargets(next.Selection, firstCast.Estimate))
				continue;

			float score = 
				EnemyUtility.ScoreCast(
					context.Actor, 
					next, 
					context.Personality, firstCast.Estimate) - APCostPenalty(context, next.APCost);
			
			GridObject relocation = next.Estimate.MoveDestination;

			if (relocation != null) {

				if (context.IsExcluded(relocation.gridPosition))
					continue;

				EnemyPositionAssessment destination = AssessPosition(context.Actor, relocation.gridPosition);
				
				score += ScorePosition(
					context, 
					origin, 
					destination, 
					includeApproach: true
				);

			}

			if (score > best && !float.IsInfinity(score))
				best = score;

		}

		return best;

	}

	private static bool StillHasTargets(AbilityTarget selection, EnemyAbilityEstimate prior) {

		if (selection.TargetUnit != null && EnemyUtility.GetEstimatedHealth(selection.TargetUnit, prior) <= 0)
			return false;

		if (selection.Targets == null)
			return true;

		foreach (WorldTarget target in selection.Targets) {

			if (target.Collider == null)
				return false;

			Unit unit = target.Collider.GetComponentInParent<Unit>();

			if (unit != null && EnemyUtility.GetEstimatedHealth(unit, prior) <= 0)
				return false;

		}

		return true;

	}

	private EnemyPositionAssessment AssessPosition(Unit actor, Vector2Int cell) =>
		EnemyUtility.AssessPosition(actor, cell, m_generator.Participants);

	private float ScorePosition(
		DecisionContext context, 
		EnemyPositionAssessment from, 
		EnemyPositionAssessment to, 
		bool includeApproach) => EnemyUtility.ScorePosition(
			from, 
			to, 
			context.Personality, 
			includeApproach, 
			m_generator.HasReadyHealingAbility
		);

	private static float APCostPenalty(DecisionContext context, int cost) =>
		EnemyUtility.APCostPenalty(cost, context.MaximumAP, context.Personality);

	private static void Consider(
		ScoredDecision candidate, ref ScoredDecision best) {

		if (float.IsNaN(candidate.Score) || float.IsInfinity(candidate.Score))
			return;

		if (IsPreferred(candidate, best))
			best = candidate;

	}

	private static bool IsPreferred(ScoredDecision candidate, ScoredDecision current) {

		int score = candidate.Score.CompareTo(current.Score);

		if (score != 0)
			return score > 0;

		if (candidate.Decision.APCost != current.Decision.APCost)
			return candidate.Decision.APCost < current.Decision.APCost;

		return (int)candidate.Decision.Kind < (int)current.Decision.Kind;

	}

	private readonly struct DecisionContext {

		internal Unit Actor { get; }
		internal EnemyCombatPersonality Personality { get; }
		internal EnemyPositionAssessment CurrentPosition { get; }
		internal int AvailableAP { get; }
		internal int MaximumAP { get; }

		private readonly ISet<Vector2Int> m_excludedDestinations;

		internal DecisionContext(
			Unit actor, 
			EnemyCombatPersonality personality, 
			EnemyPositionAssessment currentPosition,
			int availableAP, 
			int maximumAP, 
			ISet<Vector2Int> excludedDestinations) {

			Actor = actor;
			Personality = personality;
			CurrentPosition = currentPosition;
			AvailableAP = availableAP;
			MaximumAP = maximumAP;
			m_excludedDestinations = excludedDestinations;

		}

		internal bool IsExcluded(Vector2Int destination) => m_excludedDestinations?.Contains(destination) == true;

	}

	private readonly struct MoveOption {

		internal MovementPlan Plan { get; }
		internal EnemyPositionAssessment Position { get; }

		internal MoveOption(MovementPlan plan, EnemyPositionAssessment position) {

			Plan = plan;
			Position = position;

		}

	}

	private readonly struct ScoredDecision {

		internal EnemyTurnDecision Decision { get; }
		internal float Score { get; }

		internal ScoredDecision(EnemyTurnDecision decision, float score) {

			Decision = decision;
			Score = score;

		}

	}

}
