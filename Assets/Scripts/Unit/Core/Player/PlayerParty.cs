using Sisus.Init;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerParty : MonoBehaviour<UnitSelectionController, CombatManager> {

	[Header("Unit References")]
	[SerializeField] private List<Unit> m_playerUnits = new();

	public IReadOnlyList<Unit> Units => m_playerUnits;

	private UnitSelectionController m_selectionController;
	private CombatManager m_combatManager;

	protected override void Init(
		UnitSelectionController selectionController,
		CombatManager combatManager) {
		
		m_selectionController = selectionController;
		m_combatManager = combatManager;

	}

	private void OnEnable() {

		if (m_combatManager != null) {
			m_combatManager.UnitTurnEnded += OnUnitTurnEnd;
			m_combatManager.TurnChanged += OnTurnChanged;
		}
	
	}

	private void OnDisable() {

		if (m_combatManager != null) {
			m_combatManager.UnitTurnEnded -= OnUnitTurnEnd;
			m_combatManager.TurnChanged -= OnTurnChanged;
		}

	}

	private IEnumerator Start() {
		yield return null;
		SelectRandomPlayerUnit();
	}


	public void SelectRandomPlayerUnit() {

		List<Unit> candidates = new(m_playerUnits);

		while (candidates.Count > 0) {

			int randomIndex = Random.Range(0, candidates.Count);
			Unit unit = candidates[randomIndex];

			candidates.RemoveAt(randomIndex);

			if (unit == null || !unit.isActiveAndEnabled)
				continue;

			if (!unit.IsAlive || unit.IsKnockdown)
				continue;

			if (unit.UnitFaction != UnitFaction.Player)
				continue;

			m_selectionController.Select(unit);
			return;
		
		}

		m_selectionController.Select(null);

	}

	private void OnTurnChanged() {

		if (m_combatManager.ActiveFaction != UnitFaction.Player)
			return;

		Unit selectedUnit = m_selectionController.SelectedUnit;
		
		if (selectedUnit != null && m_combatManager.CanAct(selectedUnit)) {
			m_selectionController.RefocusSelectedUnit();
			return;
		}

		foreach (Unit playerUnit in m_playerUnits) {

			if (playerUnit == null || playerUnit.UnitFaction != UnitFaction.Player)
				continue;

			if (!m_combatManager.CanAct(playerUnit))
				continue;

			m_selectionController.Select(playerUnit);
			return;

		}

		m_selectionController.Select(null);

	}

	private void OnUnitTurnEnd(Unit endedUnit) {

		if (m_combatManager.ActiveFaction != UnitFaction.Player)
			return;

		if (endedUnit == null)
			return;

		if (endedUnit.UnitFaction != UnitFaction.Player)
			return;

		foreach (Unit playerUnit in m_playerUnits) {

			if (playerUnit == endedUnit)
				continue;

			if (playerUnit == null)
				continue;

			if (playerUnit.UnitFaction != UnitFaction.Player)
				continue;

			if (!m_combatManager.CanAct(playerUnit))
				continue;

			m_selectionController.Select(playerUnit);
			return;

		}

	}

}
