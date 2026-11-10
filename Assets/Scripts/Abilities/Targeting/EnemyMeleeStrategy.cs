using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SingleMeleeStrategy", menuName = "Abilities/Targeting/Single Melee")]
public sealed class EnemyMeleeStrategy : AbilityTargetingStrategy {

	[SerializeField] private LayerMask m_obstacleLayers = ~0;

	public override IAbilityTargetingSession CreateSession(
		Unit caster, 
		ActionExecutor actionExecutor, 
		CombatManager combatManager,
		TargetingPreviewPresenter previewPresenter, 
		AbilityDefinition abilityDefinition) {
		
		return new Session(
			this,
			caster, 
			actionExecutor, 
			combatManager,
			m_obstacleLayers
		);
	
	}

	public bool IsValidTarget(Unit caster, WorldTarget target) {

		if (!IsUnitValid(caster) || caster.UnitFaction == UnitFaction.None)
			return false;

		Collider collider = target.Collider;
		if (!target.HasHit || collider == null || !collider.enabled ||
			!collider.gameObject.activeInHierarchy)
			return false;

		Unit targetUnit = collider.GetComponentInParent<Unit>();
		if (!IsUnitValid(targetUnit) || targetUnit == caster)
			return false;

		if (targetUnit.UnitFaction == UnitFaction.None || targetUnit.UnitFaction == caster.UnitFaction)
			return false;

		GridSystem grid = caster.GridSystem;
		if (grid == null || !ReferenceEquals(grid, targetUnit.GridSystem))
			return false;

		if (!grid.TryGetGridObject(caster.GridPosition, out GridObject casterCell) ||
			casterCell == null || !casterCell.ContainsUnit(caster))
			return false;

		if (!grid.TryGetGridObject(targetUnit.GridPosition, out GridObject targetCell) ||
			targetCell == null || !targetCell.ContainsUnit(targetUnit))
			return false;

		Vector2Int offset = targetUnit.GridPosition - caster.GridPosition;
		if (offset == Vector2Int.zero || Mathf.Abs(offset.x) > 1 || Mathf.Abs(offset.y) > 1)
			return false;

		Vector3 destination = collider.bounds.center;
		Vector3 origin = caster.transform.position;
		origin.y = destination.y;
		Vector3 direction = destination - origin;

		float distance = direction.magnitude;
		if (distance <= Mathf.Epsilon)
			return false;

		RaycastHit[] hits = Physics.RaycastAll(
			origin,
			direction / distance,
			distance,
			m_obstacleLayers,
			QueryTriggerInteraction.Ignore
		);

		foreach (RaycastHit hit in hits) {

			Collider obstruction = hit.collider;
			if (obstruction == null || obstruction.transform.IsChildOf(caster.transform))
				continue;

			if (obstruction.transform.IsChildOf(targetUnit.transform))
				continue;

			return false;

		}

		return true;

	}

	private bool IsUnitValid(Unit unit) {
		return unit != null && unit.isActiveAndEnabled && unit.IsAlive &&
			!unit.IsKnockdown && unit.IsOnGrid;
	}

	private sealed class Session : IAbilityTargetingSession {
		
		public event Action<AbilityTarget> OnComplete;
		public event Action OnCancel;

		private readonly Unit m_caster;
		private readonly ActionExecutor m_executor;
		private readonly CombatManager m_combatManager;
		private readonly EnemyMeleeStrategy m_enemyMeleeStrategy;
		
		private bool m_finished;

		public Session(
			EnemyMeleeStrategy enemyMeleeStrategy,
			Unit caster,
			ActionExecutor executor, 
			CombatManager combatManager,
			LayerMask obstacleLayers) {
			
			m_enemyMeleeStrategy = enemyMeleeStrategy;
			m_caster = caster;
			m_executor = executor;
			m_combatManager = combatManager;

		}

		public void OnEnter() {
			
			if (!IsCasterValid())
				Back();

		}

		public void Tick(WorldTarget target) {
			
			if (!m_finished && !IsCasterValid())
				Back();

			if(m_caster.UnitMotor != null)
				m_caster.UnitMotor?.FaceTowards(target.Position);

		}

		public void Next(WorldTarget target) {
			
			if (m_finished)
				return;
			
			if (!IsCasterValid()) {
				Back();
				return;
			}

			if (!m_enemyMeleeStrategy.IsValidTarget(m_caster, target))
				return;

			m_finished = true;
			
			OnComplete?.Invoke(
				new AbilityTarget { 
					Caster = m_caster, 
					Targets = new[] { target } 
				}
			);
		
		}

		public void Back() {
			
			if (m_finished)
				return;
			
			m_finished = true;
			OnCancel?.Invoke();

		}

		public void OnExit() {
			m_finished = true;
		}

		private bool IsCasterValid() {

			if(m_caster == null)
				return false;

			if(!m_caster.isActiveAndEnabled || !m_caster.IsAlive || m_caster.IsKnockdown)
				return false;

			if (!m_caster.IsOnGrid)
				return false;
			
			if (m_executor == null || !m_executor.isActiveAndEnabled)
				return false;
			
			if (m_executor.IsExecuting || m_combatManager == null)
				return false;
			
			return m_combatManager.CanAct(m_caster);

		}

	}

}
