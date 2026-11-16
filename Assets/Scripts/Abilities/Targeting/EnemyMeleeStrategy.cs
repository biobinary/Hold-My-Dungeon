
using System;
using UnityEngine;

[CreateAssetMenu(
	fileName = "SingleMeleeStrategy",
	menuName = "Abilities/Targeting/Single Melee"
)]
public sealed class EnemyMeleeStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter,
		AbilityDefinition abilityDefinition) {

		return new Session(
			abilityDefinition,
			caster,
			actionExecutor,
			combatManager,
			previewPresenter
		);
	}

	private sealed class Session : IAbilityTargetingSession {

		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly ActionExecutor m_executor;
		private readonly CombatManager m_combatManager;
		private readonly AbilityDefinition m_abilityDefinition;
		private readonly TargetingPreviewPresenter m_previewPresenter;

		private readonly float m_rangeRadius;

		private long m_areaRingId = -1;
		private long m_gridIndicatorId = -1;
		private bool m_finished;

		public Session(
			AbilityDefinition abilityDefinition,
			Unit caster,
			ActionExecutor executor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter) {

			m_abilityDefinition = abilityDefinition;
			m_caster = caster;
			m_executor = executor;
			m_combatManager = combatManager;
			m_previewPresenter = previewPresenter;

			if (m_caster == null)
				return;

			GridSystem grid = m_caster.GridSystem;

			if (grid == null || !grid.HasActiveGrid)
				return;

			bool isWorldDistance = (
				m_abilityDefinition.TargetRules.RangeMode == AbilityTargetRangeMode.WorldDistance
			);

			m_rangeRadius = isWorldDistance ? m_abilityDefinition.Range : grid.GetCellSize() * 1.5f;

		}

		public void OnEnter() {
			if (!IsCasterValid())
				Back();
		}

		public void Tick(WorldTarget target) {

			if (m_finished)
				return;

			if (!IsCasterValid()) {
				Back();
				return;
			}

			UpdateCasterFacing(target);
			UpdateAreaPreview();
			UpdateGridPreview(target);

		}

		public void Next(WorldTarget target) {

			if (m_finished)
				return;

			if (!IsCasterValid()) {
				Back();
				return;
			}

			if (!TryGetValidTargetUnit(target, out Unit targetUnit)) {
				ClearGridPreview();
				return;
			}

			m_finished = true;

			OnComplete?.Invoke(new AbilityTarget {
				Caster = m_caster,
				TargetUnit = targetUnit
			});

		}

		public void Back() {

			if (m_finished)
				return;

			m_finished = true;
			OnCancel?.Invoke();
		}

		public void OnExit() {
			m_finished = true;
			ClearPreview();
		}

		#region Validation

		private bool IsCasterValid() {

			if (m_caster == null || !m_caster.isActiveAndEnabled)
				return false;

			if (!m_caster.IsAlive || m_caster.IsKnockdown)
				return false;

			if (!m_caster.IsOnGrid)
				return false;

			if (m_caster.GridSystem == null ||
				!m_caster.GridSystem.HasActiveGrid)
				return false;

			if (m_executor == null || !m_executor.isActiveAndEnabled)
				return false;

			if (m_executor.IsExecuting || m_combatManager == null)
				return false;

			if (m_abilityDefinition == null || m_previewPresenter == null)
				return false;

			return m_combatManager.CanAct(m_caster);
		}

		private bool TryGetValidTargetUnit(WorldTarget target, out Unit targetUnit) {

			targetUnit = null;
			Collider collider = target.Collider;
			if (!target.HasHit || collider == null)
				return false;

			if (!collider.enabled || !collider.gameObject.activeInHierarchy)
				return false;

			Unit unit = collider.GetComponentInParent<Unit>();
			if (!AbilityTargetValidator.IsUnitTargetValid(m_abilityDefinition, m_caster, unit))
				return false;

			targetUnit = unit;
			return true;

		}

		#endregion

		#region Caster

		private void UpdateCasterFacing(WorldTarget target) {
			m_caster.UnitMotor?.FaceTowards(target.Position);
		}

		#endregion

		#region Preview

		private void UpdateAreaPreview() {

			Vector3 center = m_caster.transform.position;

			if (m_areaRingId < 0) {
				m_previewPresenter.TryShowAreaRing(
					center,
					m_rangeRadius,
					out m_areaRingId
				);

				return;
			}

			m_previewPresenter.ShowAreaRing(
				m_areaRingId,
				center,
				m_rangeRadius
			);
		}

		private void UpdateGridPreview(WorldTarget target) {

			if (!TryGetValidTargetUnit(target, out Unit targetUnit)) {
				ClearGridPreview();
				return;
			}

			Vector2Int gridPosition = targetUnit.GridPosition;
			UnitFaction faction = targetUnit.UnitFaction;

			if (m_gridIndicatorId < 0) {
				
				m_previewPresenter.TryShowUnitGridIndicator(
					gridPosition, 
					faction, 
					out m_gridIndicatorId
				);

				return;

			}

			if (!m_previewPresenter.UpdateUnitGridIndicator(m_gridIndicatorId, gridPosition, faction))
				m_gridIndicatorId = -1;

		}

		private void ClearAreaPreview() {

			if (m_areaRingId < 0)
				return;

			m_previewPresenter?.HideAreaRing(m_areaRingId);
			m_areaRingId = -1;

		}

		private void ClearGridPreview() {

			if (m_gridIndicatorId < 0)
				return;

			m_previewPresenter?.HideUnitGridIndicator(m_gridIndicatorId);
			m_gridIndicatorId = -1;

		}

		private void ClearPreview() {
			ClearAreaPreview();
			ClearGridPreview();
		}

		#endregion

	}

}
