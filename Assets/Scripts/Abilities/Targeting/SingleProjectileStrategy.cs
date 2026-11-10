using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SingleProjectileStrategy", menuName = "Abilities/Targeting/Single Projectile")]
public sealed class SingleProjectileStrategy : AbilityTargetingStrategy {

	[SerializeField] private LayerMask m_collisionLayers = ~0;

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
			Mathf.Max(0f, abilityDefinition.Range), 
			m_collisionLayers.value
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

		private readonly float m_maxRange;
		private readonly int m_collisionLayers;

		private RaycastHit[] m_hits = new RaycastHit[16];
		private bool m_isFinished;

		public Session(
			Unit caster,
			ActionExecutor actionExecutor,
			CombatManager combatManager,
			TargetingPreviewPresenter previewPresenter,
			float maxRange, 
			int collisionLayers) {
			
			m_caster = caster;
			m_previewPresenter = previewPresenter;
			m_actionExecutor = actionExecutor;
			m_combatManager = combatManager;
			m_maxRange = maxRange;
			m_collisionLayers = collisionLayers;

		}

		public void OnEnter() {
			m_previewPresenter?.ClearPreview();
		}

		public void Tick(WorldTarget target) {
			if (!m_isFinished)
				TryUpdateTarget(target, out _);
		}

		public void Next(WorldTarget target) {

			if (m_isFinished || 
				!TryUpdateTarget(target, out WorldTarget resolvedTarget))
				return;

			m_isFinished = true;
			m_previewPresenter?.ClearPreview();
			
			OnComplete?.Invoke(new AbilityTarget {
				Caster = m_caster,
				Targets = new[] { resolvedTarget }
			});

		}

		public void Back() {

			if (m_isFinished)
				return;

			m_isFinished = true;
			m_previewPresenter?.ClearPreview();
			OnCancel?.Invoke();

		}

		public void OnExit() {
			m_isFinished = true;
			m_previewPresenter?.ClearPreview();
		}

		private bool TryUpdateTarget(WorldTarget mouseTarget, out WorldTarget resolvedTarget) {

			resolvedTarget = default;

			if (!IsCasterValid()) {
				Back();
				return false;
			}

			Vector3 origin = m_caster.ProjectileOrigin.position;

			if (!TryResolveTarget(mouseTarget, origin, out resolvedTarget)) {
				m_previewPresenter?.ClearPreview();
				return false;
			}

			if (m_caster.UnitMotor != null)
				m_caster.UnitMotor.FaceTowards(resolvedTarget.Position);

			bool isValid = IsTargetValid(resolvedTarget);
			m_previewPresenter?.ShowTargetLine(origin, resolvedTarget.Position, isValid);
			return isValid;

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

		private bool IsTargetValid(WorldTarget target) {

			if (!CanHit(target.Collider) || 
				target.Object == null || 
				!target.Object.gameObject.activeInHierarchy)
				return false;

			GridSystem gridSystem = m_caster.GridSystem;
			Vector2Int targetPosition;

			Unit targetUnit = target.Object.GetComponentInParent<Unit>();
			if (targetUnit != null) {

				if (targetUnit == m_caster)
					return false;

				if (!targetUnit.isActiveAndEnabled)
					return false;

				if (!targetUnit.IsAlive || targetUnit.IsKnockdown)
					return false;

				if (!targetUnit.IsOnGrid)
					return false;

				if (!ReferenceEquals(targetUnit.GridSystem, gridSystem))
					return false;

				targetPosition = targetUnit.GridPosition;

			} else if (!gridSystem.TryGetGridPosition(target.Position, out targetPosition)) {
				return false;
			
			}

			return gridSystem.IsValidGridPosition(targetPosition) &&
				Vector2Int.Distance(m_caster.GridPosition, targetPosition) <= m_maxRange;
		
		}

	}

}
