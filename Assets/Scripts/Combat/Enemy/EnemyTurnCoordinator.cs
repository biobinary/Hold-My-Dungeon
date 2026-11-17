using System.Collections;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

[Service(LoadScene = "PreloadScene")]
public sealed class EnemyTurnCoordinator : MonoBehaviour<
	GridSystem, CombatManager, ActionExecutor, CameraFocusController> {

	private GridSystem m_gridSystem;
	private CombatManager m_combatManager;
	private ActionExecutor m_actionExecutor;
	private CameraFocusController m_cameraFocusController;

	private Coroutine m_turnRoutine;

	private readonly List<Unit> m_activeUnits = new();
	private readonly Vector3[] m_temporaryRandPos = new Vector3[] {
		new Vector3(33.5f, 0.0f, 37.0f),
		new Vector3(20.0f, 0.0f, 37.0f),
		new Vector3(33.0f, 0.0f, 40.0f)
	};

	private List<Vector3> m_candidatePos = new();

	protected override void Init(
		GridSystem gridSystem,
		CombatManager combatManager, 
		ActionExecutor actionExecutor, 
		CameraFocusController cameraFocusController) {

		m_gridSystem = gridSystem;
		m_combatManager = combatManager;
		m_actionExecutor = actionExecutor;
		m_cameraFocusController = cameraFocusController;

	}

	private void OnEnable() {
		
		if(m_combatManager != null)
			m_combatManager.TurnChanged += OnTurnChanged;

	}

	private void OnDisable() {

		if (m_combatManager != null)
			m_combatManager.TurnChanged -= OnTurnChanged;

		if (m_turnRoutine != null) {
			StopCoroutine(m_turnRoutine);
			m_turnRoutine = null;
		}

		m_activeUnits.Clear();

	}

	private void OnTurnChanged() {

		if (m_turnRoutine != null)
			return;

		if (m_combatManager.ActiveFaction != UnitFaction.Enemy)
			return;

		m_turnRoutine = StartCoroutine(
			RunEnemyPhase(m_combatManager.Phase)
		);

	}

	private IEnumerator RunEnemyPhase(int phase) {

		yield return null;

		while (IsEnemyPhase(phase)) {

			if (!CanRunAI())
				break;

			yield return WaitForAction(phase);

			if (!IsEnemyPhase(phase))
				break;

			Unit unit = FindNextEnemy();

			if (unit == null)
				break;

			yield return RunUnitTurn(unit, phase);

		}

		m_turnRoutine = null;
	}

	private IEnumerator RunUnitTurn(Unit unit, int phase) {

		while (IsEnemyPhase(phase) && m_combatManager.CanAct(unit)) {

			if (!CanRunAI())
				yield break;

			// TODO
			// --------------------------------------------------------

			m_candidatePos.Clear();
			m_candidatePos.AddRange(m_temporaryRandPos);

			Vector3 currentPos = unit.transform.position;
			currentPos.y = 0f;

			Vector3 randPos = default;

			while (m_candidatePos.Count > 0) {
				
				int randIndex = Random.Range(0, m_candidatePos.Count);

				randPos = m_candidatePos[randIndex];
				randPos.y = 0f;

				if ((currentPos - randPos).sqrMagnitude > 0.1f) {
					break;
				}

				m_candidatePos.RemoveAt(randIndex);

			}

			IUnitAction action = new MoveAction(
				m_gridSystem,
				unit,
				randPos
			);

			// --------------------------------------------------------

			if (!IsValidAction(unit, action)) {
				EndUnitTurn(unit, phase);
				yield break;
			}

			if (!m_actionExecutor.TryExecute(action)) {
				EndUnitTurn(unit, phase);
				yield break;
			}

			m_cameraFocusController.SetFollowTarget(unit.transform);

			yield return null;
			yield return WaitForAction(phase);

		}

	}

	private IEnumerator WaitForAction(int phase) {

		while (IsEnemyPhase(phase) &&
			   m_actionExecutor != null &&
			   m_actionExecutor.IsExecuting) {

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

	private bool IsEnemyPhase(int phase) {

		if (!isActiveAndEnabled)
			return false;

		return m_combatManager != null &&
			   m_combatManager.IsInCombat &&
			   m_combatManager.ActiveFaction == UnitFaction.Enemy &&
			   m_combatManager.Phase == phase;

	}

	private bool IsValidAction(Unit unit, IUnitAction action) {

		if (action != null && action.Actor == unit)
			return true;

		Debug.LogWarning(
			$"Enemy AI returned an invalid action for {unit.name}.",
			unit
		);

		return false;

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

	private void EndUnitTurn(Unit unit, int phase) {

		if (!IsEnemyPhase(phase) || unit == null)
			return;

		if (m_combatManager.CanAct(unit))
			m_combatManager.EndTurnUnit(unit);
	
	}

}
