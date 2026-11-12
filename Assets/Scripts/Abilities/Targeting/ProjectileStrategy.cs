using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.UI.Image;

[CreateAssetMenu(fileName = "ProjectileStrategy", menuName = "Abilities/Targeting/Single Projectile")]
public sealed class ProjectileStrategy : AbilityTargetingStrategy {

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

		private const float EndpointTolerance = 0.01f;

		private readonly Unit m_caster;
		private readonly TargetingPreviewPresenter m_previewPresenter;
		private readonly ActionExecutor m_actionExecutor;
		private readonly CombatManager m_combatManager;

		private readonly AbilityDefinition m_abilityDefinition;
		private readonly int m_collisionLayers;

		private RaycastHit[] m_hits = new RaycastHit[16];
		private bool m_isFinished;

		private List<WorldTarget> m_targetCandidates = new();
		private List<long> m_targetCandidatePreviewIDs = new();
		private List<long> m_targetUnitPreviewIDs = new();
		
		private long m_currentCandidatePreviewID = -1;
		private long m_currentUnitPreviewID = -1;

		private long m_casterRangeId = -1;
		private readonly float m_rangeRadius;

		public Session(
			Unit caster,
			ActionExecutor actionExecutor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter,
			AbilityDefinition abilityDefinition) {
			
			m_caster = caster;
			m_previewPresenter = previewPresenter;
			m_actionExecutor = actionExecutor;
			m_combatManager = combatManager;
			m_abilityDefinition = abilityDefinition;
			m_collisionLayers = abilityDefinition.TargetRules != null
				? abilityDefinition.TargetRules.TargetLayers.value
				: 0;

			GridSystem grid = m_caster.GridSystem;

			if (grid == null || !grid.HasActiveGrid)
				return;

			bool isWorldDistance = (
				m_abilityDefinition.TargetRules.RangeMode == AbilityTargetRangeMode.WorldDistance
			);

			m_rangeRadius = isWorldDistance ? 
				m_abilityDefinition.Range : m_abilityDefinition.Range * grid.GetCellSize();

		}

		public void OnEnter() {
			m_previewPresenter?.ClearPreview();
		}

		public void Tick(WorldTarget target) {
			
			UpdateCasterRangePreview();
			
			if (!m_isFinished)
				TryUpdateTarget(target, out _);

		}

		public void Next(WorldTarget target) {

			if (m_isFinished || 
				!TryUpdateTarget(target, out WorldTarget resolvedTarget))
				return;

			m_targetCandidates.Add(resolvedTarget);
			m_targetCandidatePreviewIDs.Add(m_currentCandidatePreviewID);
			m_targetUnitPreviewIDs.Add(m_currentUnitPreviewID);
			
			m_currentCandidatePreviewID = -1;
			m_currentUnitPreviewID = -1;
			
			if (m_targetCandidates.Count != m_abilityDefinition.TargetRules.TargetCount) {
				return;

			}

			m_isFinished = true;
			m_previewPresenter?.ClearPreview();
			
			OnComplete?.Invoke(new AbilityTarget {
				Caster = m_caster,
				Targets = m_targetCandidates
			});

		}

		public void Back() {
			
			if(m_targetCandidates.Count != 0) {

				int lastIndex = m_targetCandidates.Count - 1;
				long targetPreviewId = m_targetCandidatePreviewIDs[lastIndex];
				long unitPreviewId = m_targetUnitPreviewIDs[lastIndex];

				if (targetPreviewId >= 0)
					m_previewPresenter?.HideLineTarget(targetPreviewId);
				
				if(unitPreviewId >= 0)
					m_previewPresenter?.HideUnitGridIndicator(unitPreviewId);

				m_targetCandidates.RemoveAt(lastIndex);
				m_targetCandidatePreviewIDs.RemoveAt(lastIndex);
				m_targetUnitPreviewIDs.RemoveAt(lastIndex);
				
				return;

			}
			
			Cancel();

		}

		public void OnExit() {
			m_isFinished = true;
			ClearCasterRangePreview();
			m_previewPresenter?.ClearPreview();
		}

		private bool TryUpdateTarget(WorldTarget mouseTarget, out WorldTarget resolvedTarget) {

			resolvedTarget = default;

			if (!IsCasterValid()) {
				Cancel();
				return false;
			}

			Vector3 origin = m_caster.ProjectileOrigin.position;

			if (!TryResolveTarget(mouseTarget, origin, out resolvedTarget)) {
				HideCurrentTargetLine();
				HideCurrentTargetUnit();
				return false;
			}

			if (m_caster.UnitMotor != null)
				m_caster.UnitMotor.FaceTowards(resolvedTarget.Position);

			bool isValid = AbilityTargetValidator.IsCandidateValid(
				m_abilityDefinition, 
				m_caster, 
				resolvedTarget
			);

			UpdateTargetLine(
				origin, 
				resolvedTarget.Position, 
				isValid
			);

			UpdateTargetUnit(resolvedTarget);

			return isValid;

		}

		private void UpdateCasterRangePreview() {

			if (m_previewPresenter == null)
				return;

			Vector3 center = m_caster.transform.position;

			if (m_casterRangeId < 0) {
				
				m_previewPresenter.TryShowAreaRing(
					center,
					m_rangeRadius,
					out m_casterRangeId
				);

				return;
			}

			m_previewPresenter.ShowAreaRing(
				m_casterRangeId,
				center,
				m_rangeRadius
			);

		}

		private void ClearCasterRangePreview() {

			if (m_casterRangeId < 0 || m_previewPresenter == null)
				return;

			m_previewPresenter?.HideAreaRing(m_casterRangeId);
			m_casterRangeId = -1;

		}

		private bool TryResolveTarget(WorldTarget mouseTarget, Vector3 origin, out WorldTarget resolvedTarget) {

			resolvedTarget = default;
			if (!mouseTarget.HasHit || 
				mouseTarget.Collider == null || 
				!mouseTarget.Collider.enabled ||
				!mouseTarget.Collider.gameObject.activeInHierarchy)
				return false;

			Vector3 direction = mouseTarget.Position - origin;
			float distance = direction.magnitude;
			Collider hitCollider = null;
			Vector3 hitPosition = default;

			if (distance > Mathf.Epsilon) {

				direction /= distance;
				int hitCount;
				
				while (true) {
				
					hitCount = Physics.RaycastNonAlloc(
						origin, 
						direction, 
						m_hits,
						distance + EndpointTolerance, 
						m_collisionLayers, 
						QueryTriggerInteraction.Ignore
					);
					
					if (hitCount < m_hits.Length)
						break;

					Array.Resize(ref m_hits, m_hits.Length * 2);
				
				}

				float nearestDistance = float.PositiveInfinity;
				
				for (int i = 0; i < hitCount; i++) {
				
					RaycastHit hit = m_hits[i];
					
					if (!CanHit(hit.collider) || hit.distance >= nearestDistance)
						continue;

					nearestDistance = hit.distance;
					hitCollider = hit.collider;
					hitPosition = hit.point;
				
				}

			}

			if (hitCollider == null) {
				
				if (!CanHit(mouseTarget.Collider))
					return false;

				hitCollider = mouseTarget.Collider;
				hitPosition = mouseTarget.Position;

			}

			Unit targetUnit = hitCollider.GetComponentInParent<Unit>();
			Transform targetObject = targetUnit != null ? 
				targetUnit.transform : hitCollider.transform;

			resolvedTarget = new WorldTarget(
				hitCollider, 
				hitPosition, 
				targetObject
			);
			
			return true;

		}

		private bool CanHit(Collider collider) {
			return (
				collider != null && 
				collider.enabled && 
				!collider.isTrigger &&
				collider.gameObject.activeInHierarchy &&
				(m_collisionLayers & (1 << collider.gameObject.layer)) != 0 &&
				!collider.transform.IsChildOf(m_caster.transform)
			);
		}

		private bool IsCasterValid() {
			
			if (m_caster == null || !m_caster.isActiveAndEnabled)
				return false;

			if (!m_caster.IsAlive || m_caster.IsKnockdown)
				return false;

			Transform origin = m_caster.ProjectileOrigin;
			if (origin == null || !origin.gameObject.activeInHierarchy)
				return false;

			GridSystem gridSystem = m_caster.GridSystem;

			if (gridSystem == null || !m_caster.IsOnGrid)
				return false;

			if (!gridSystem.TryGetGridObject(m_caster.GridPosition, out GridObject cell))
				return false;

			if (cell == null || !cell.ContainsUnit(m_caster))
				return false;

			if (m_actionExecutor == null ||
				!m_actionExecutor.isActiveAndEnabled ||
				m_actionExecutor.IsExecuting)
				return false;

			if (m_combatManager == null || !m_combatManager.CanAct(m_caster))
				return false;

			return true;

		}

		private void UpdateTargetLine(Vector3 origin, Vector3 targetPos, bool isValid) {

			if (m_currentCandidatePreviewID < 0) {

				if (m_previewPresenter != null) {

					m_previewPresenter.TryShowLineTarget(
						origin,
						targetPos,
						isValid,
						out m_currentCandidatePreviewID
					);

				}


			} else {

				if (m_previewPresenter != null) {

					m_previewPresenter.ShowLineTarget(
						m_currentCandidatePreviewID,
						origin,
						targetPos,
						isValid
					);

				}

			}

		}

		private void HideCurrentTargetLine() {

			if (m_currentCandidatePreviewID >= 0) {

				m_previewPresenter?.HideLineTarget(
					m_currentCandidatePreviewID
				);

				m_currentCandidatePreviewID = -1;

			}

		}

		private void UpdateTargetUnit(WorldTarget resolvedTarget) {

			Unit targetUnit = resolvedTarget.Collider.GetComponentInParent<Unit>();
			if (targetUnit == null) {
				HideCurrentTargetUnit();
				return;
			}

			Vector2Int gridPosition = targetUnit.GridPosition;
			UnitFaction faction = targetUnit.UnitFaction;

			if(m_currentUnitPreviewID < 0) {

				m_previewPresenter?.TryShowUnitGridIndicator(
					gridPosition,
					faction,
					out m_currentUnitPreviewID
				);

				return;

			}

			if (!m_previewPresenter.UpdateUnitGridIndicator(
				m_currentUnitPreviewID,
				gridPosition,
				faction)) {
				m_currentUnitPreviewID = -1;
			}

		}

		private void HideCurrentTargetUnit() {
			
			if (m_currentUnitPreviewID >= 0) {

				m_previewPresenter?.HideUnitGridIndicator(
					m_currentUnitPreviewID
				);

				m_currentUnitPreviewID = -1;

			}

		}

		private void Cancel() {
			
			if (m_isFinished)
				return;

			m_isFinished = true;
			m_previewPresenter?.ClearPreview();
			OnCancel?.Invoke();

		}

	}

}
