using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SelfAreaStrategy", menuName = "Abilities/Targeting/Self Area")]
public sealed class SelfAreaStrategy : AbilityTargetingStrategy {

	public override IAbilityTargetingSession CreateSession(
		Unit caster,
		ActionExecutor actionExecutor,
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter,
		AbilityDefinition abilityDefinition) {

		return new Session(
			caster, 
			actionExecutor, 
			combatManager, 
			previewPresenter, 
			abilityDefinition
		);

	}

	private sealed class Session : IAbilityTargetingSession {

		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly AbilityTarget m_target;
		private readonly ActionExecutor m_actionExecutor;
		private readonly CombatManager m_combatManager;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly AbilityDefinition m_abilityDefinition;
		private readonly AreaUnitPreview m_areaUnitPreview;
		private readonly Vector3[] m_impactCenters = new Vector3[1];

		private long m_ringId = -1;
		private bool m_isFinished;

		public Session(
			Unit caster,
			ActionExecutor actionExecutor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter,
			AbilityDefinition abilityDefinition) {

			m_target = new AbilityTarget {
				Caster = caster,
				Targets = Array.Empty<WorldTarget>()
			};
			m_actionExecutor = actionExecutor;
			m_combatManager = combatManager;
			m_previewPresenter = previewPresenter;
			m_abilityDefinition = abilityDefinition;
			m_areaUnitPreview = new AreaUnitPreview(previewPresenter);
		}

		public void OnEnter() {
			UpdatePreview();
		}

		public void Tick(WorldTarget target) {
			UpdatePreview();
		}

		public void Next(WorldTarget target) {
			
			if (!CanTarget()) {
				Back();
				return;
			}

			OnExit();
			OnComplete?.Invoke(m_target);

		}

		public void Back() {
			
			if (m_isFinished)
				return;

			OnExit();
			OnCancel?.Invoke();

		}

		public void OnExit() {
			
			if (m_isFinished)
				return;

			m_isFinished = true;
			
			if (m_ringId >= 0 && m_previewPresenter != null)
				m_previewPresenter.HideAreaRing(m_ringId);
			
			m_areaUnitPreview.Clear();

		}

		private bool CanTarget() {
			
			if (m_isFinished || m_abilityDefinition == null)
				return false;
			
			if (m_abilityDefinition.TargetRules?.Selection != AbilityTargetSelection.Self)
				return false;

			float radius = m_abilityDefinition.ImpactRadius;
			if (float.IsNaN(radius) || float.IsInfinity(radius))
				return false;
			
			if (radius <= 0f)
				return false;

			Unit caster = m_target.Caster;
			if (!AbilityTargetValidator.IsSelectionValid(m_abilityDefinition, caster, m_target))
				return false;
			
			if (!caster.GridSystem.TryGetGridObject(caster.GridPosition, out GridObject cell))
				return false;
			
			if (cell == null || !cell.ContainsUnit(caster))
				return false;
			
			if (m_actionExecutor == null || !m_actionExecutor.isActiveAndEnabled)
				return false;
			
			if (m_actionExecutor.IsExecuting)
				return false;

			return m_combatManager != null && m_combatManager.CanAct(caster);

		}

		private void UpdatePreview() {
			
			if (!CanTarget()) {
				Back();
				return;
			}
			
			if (m_previewPresenter == null)
				return;

			Unit caster = m_target.Caster;
			AbilityTargetRules rules = m_abilityDefinition.TargetRules;
			Vector3 center = caster.transform.position;
			float impactRadius = m_abilityDefinition.ImpactRadius;
			float ringRadius = impactRadius;

			if (rules.RangeMode == AbilityTargetRangeMode.GridDistance) {
				GridSystem grid = caster.GridSystem;
				if (!grid.TryGetWorldPosition(caster.GridPosition, out center)) {
					Back();
					return;
				}

				ringRadius *= grid.GetCellSize();
			}
			
			if (m_ringId < 0)
				m_previewPresenter.TryShowAreaRing(
					center, 
					ringRadius, 
					out m_ringId
				);
			else
				m_previewPresenter.ShowAreaRing(
					m_ringId, 
					center, 
					ringRadius
				);

			m_impactCenters[0] = center;
			m_areaUnitPreview.Update(
				caster, 
				rules.Relation, 
				rules.RangeMode,
				m_impactCenters, 
				impactRadius
			);
		
		}

	}
}
