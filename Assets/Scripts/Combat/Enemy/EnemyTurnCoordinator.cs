using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

[Service(LoadScene = "PreloadScene")]
public sealed class EnemyTurnCoordinator : MonoBehaviour<
	GridSystem, CombatManager, ActionExecutor, CameraFocusController> {

	private const int MaxRejectedActionsPerUnitTurn = 2;
	private const int MaxConsecutiveActionsWithoutAPSpend = 2;

	[SerializeField] private EnemyCombatPersonality m_defaultEnemyCombatPersonality;

	private GridSystem m_gridSystem;
	private CombatManager m_combatManager;
	private ActionExecutor m_actionExecutor;
	private CameraFocusController m_cameraFocusController;

	private EnemyTurnPlanner m_turnPlanner;
	private Coroutine m_turnRoutine;
	private long m_phaseVersion;

	private readonly List<Unit> m_activeUnits = new();

	protected override void Init(
		GridSystem gridSystem,
		CombatManager combatManager, 
		ActionExecutor actionExecutor, 
		CameraFocusController cameraFocusController) {

		UnsubscribeCombatEvents();
		m_phaseVersion++;

		m_gridSystem = gridSystem;
		m_combatManager = combatManager;
		m_actionExecutor = actionExecutor;
		m_cameraFocusController = cameraFocusController;
		
		m_turnPlanner = new EnemyTurnPlanner(gridSystem, combatManager);
		
		SubscribeCombatEvents();

	}

	private void OnEnable() => SubscribeCombatEvents();

	private void OnDisable() {
		UnsubscribeCombatEvents();
		m_phaseVersion++;

		if (m_turnRoutine != null)
			StopCoroutine(m_turnRoutine);

		m_turnRoutine = null;
		m_activeUnits.Clear();
	}

	private void SubscribeCombatEvents() {
		
		if (!isActiveAndEnabled || m_combatManager == null)
			return;

		UnsubscribeCombatEvents();
		
		m_combatManager.TurnChanged += OnTurnChanged;
		m_combatManager.CombatEnded += OnCombatEnded;
	
		TryStartEnemyPhase();
	
	}

	private void UnsubscribeCombatEvents() {
		
		if (m_combatManager == null)
			return;

		m_combatManager.TurnChanged -= OnTurnChanged;
		m_combatManager.CombatEnded -= OnCombatEnded;
	
	}

	private void OnTurnChanged() {
		m_phaseVersion++;
		TryStartEnemyPhase();
	}

	private void OnCombatEnded() {
		m_phaseVersion++;
	}

	private void TryStartEnemyPhase() {
		
		if (m_turnRoutine != null || !IsEnemyPhase())
			return;

		m_turnRoutine = StartCoroutine(RunEnemyPhase());

	}

	private IEnumerator RunEnemyPhase() {
		
		try {
		
			yield return null;

			while (IsEnemyPhase() && CanRunAI()) {
			
				long phaseVersion = m_phaseVersion;
				
				yield return WaitForAction(phaseVersion);
				
				if (!IsEnemyPhase(phaseVersion))
					continue;

				if (!CanRunAI())
					break;

				Unit unit = FindNextEnemy();
				if (unit == null)
					break;

				EnemyCombatPersonality personality = unit.EnemyPersonality;
				if (personality == null)
					personality = m_defaultEnemyCombatPersonality;

				if (personality == null) {
					EndUnitTurn(unit, phaseVersion);
					continue;
				}

				yield return RunPlannedUnitTurn(unit, personality, phaseVersion);
			
			}

		} finally {
			m_turnRoutine = null;
		
		}

	}

	private IEnumerator RunPlannedUnitTurn(Unit unit, EnemyCombatPersonality personality, long phaseVersion) {
		
		HashSet<Vector2Int> excludedDestinations = new();
		GridMap gridMap = m_gridSystem.GridMap;
		
		int rejectedActions = 0;
		int actionsWithoutAPSpend = 0;

		while (IsEnemyPhase(phaseVersion) && m_combatManager.CanAct(unit)) {
		
			if (!CanRunAI())
				yield break;

			if (!ReferenceEquals(gridMap, m_gridSystem.GridMap)) {
				gridMap = m_gridSystem.GridMap;
				excludedDestinations.Clear();
			}

			Vector2Int origin = unit.GridPosition;
			int previousAP = unit.ActionPoints.Current;
			Vector2Int? destination;
			bool accepted;
			
			try {
			
				EnemyTurnDecision decision = m_turnPlanner.Choose(
					unit, 
					personality, 
					excludedDestinations
				);
				
				if (decision.Kind == EnemyTurnDecisionKind.EndTurn)
					break;

				if (!IsEnemyPhase(phaseVersion) || !m_combatManager.CanAct(unit))
					break;

				destination = decision.Move?.Destination ?? decision.Cast.Estimate.MoveDestination?.gridPosition;
				accepted = TryExecuteDecision(unit, decision);
			
			} catch (System.Exception exception) {
				Debug.LogException(exception, unit);
				break;
			
			}

			if (!accepted) {
				
				if (destination.HasValue)
					excludedDestinations.Add(destination.Value);

				rejectedActions++;
				if (rejectedActions >= MaxRejectedActionsPerUnitTurn)
					break;

				yield return null;
				continue;

			}

			if (!IsEnemyPhase(phaseVersion))
				yield break;

			if (unit != null && m_cameraFocusController != null)
				m_cameraFocusController.SetFollowTarget(unit.transform);

			yield return WaitForAction(phaseVersion);
			yield return null;

			if (!IsEnemyPhase(phaseVersion) || !m_combatManager.CanAct(unit))
				yield break;

			if (destination.HasValue) {
				
				if (unit.GridPosition != origin)
					excludedDestinations.Add(origin);
				
				if (unit.GridPosition != destination.Value)
					excludedDestinations.Add(destination.Value);

			} else {
				excludedDestinations.Clear();

			}

			if (unit.ActionPoints.Current < previousAP) {
				actionsWithoutAPSpend = 0;
				continue;
			}

			actionsWithoutAPSpend++;
			if (actionsWithoutAPSpend >= MaxConsecutiveActionsWithoutAPSpend)
				break;

		}

		EndUnitTurn(unit, phaseVersion);
	
	}

	private bool TryExecuteDecision(Unit unit, EnemyTurnDecision decision) {
		
		if (decision.Move != null) {
			
			MoveAction action = new(
				m_gridSystem, 
				unit, 
				decision.Move.DestinationPosition
			);

			return m_actionExecutor.TryExecute(action);

		}

		return m_actionExecutor.TryExecuteAbility(
			unit, 
			decision.Cast.Ability, 
			decision.Cast.Selection
		);

	}

	private IEnumerator WaitForAction(long phaseVersion) {
		
		while (IsEnemyPhase(phaseVersion) && m_actionExecutor != null) {
		
			if (!m_actionExecutor.IsExecuting && 
				!m_combatManager.IsActionInProgress)
				yield break;

			yield return null;

		}

	}

	private bool CanRunAI() {

		if (m_actionExecutor == null)
			return false;

		if (!m_actionExecutor.isActiveAndEnabled)
			return false;

		return true;

	}

	private bool IsEnemyPhase(long phaseVersion) =>
		phaseVersion == m_phaseVersion && IsEnemyPhase();

	private bool IsEnemyPhase() {
		
		if (!isActiveAndEnabled || m_combatManager == null)
			return false;

		return (
			m_combatManager.IsInCombat && 
			m_combatManager.ActiveFaction == UnitFaction.Enemy
		);
	
	}

	private Unit FindNextEnemy() {

		m_activeUnits.Clear();
		m_combatManager.CopyActiveUnits(m_activeUnits);

		foreach (Unit unit in m_activeUnits) {

			if (unit == null ||
				unit.UnitFaction != UnitFaction.Enemy)
				continue;

			if (m_combatManager.CanAct(unit))
				return unit;
		}

		return null;

	}

	private void EndUnitTurn(Unit unit, long phaseVersion) {

		if (!IsEnemyPhase(phaseVersion) || unit == null)
			return;

		if (m_combatManager.CanAct(unit))
			m_combatManager.EndTurnUnit(unit);
	
	}

}
