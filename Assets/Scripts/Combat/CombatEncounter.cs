using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

public class CombatEncounter : MonoBehaviour<CombatManager> {

	[Header("Participants")]
	[SerializeField] private List<Unit> m_playerParty;
	[SerializeField] private List<Unit> m_enemies;

	private CombatManager m_combatManager;

	private bool activated;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	public void Activate(Unit triggeringUnit) {

		if (activated)
			return;

		if (triggeringUnit == null)
			return;

		var participants = new HashSet<Unit>();

		foreach (var player in m_playerParty) {
			if (player != null)
				participants.Add(player);
		}

		foreach (var enemy in m_enemies) {
			if (enemy != null)
				participants.Add(enemy);
		}

		participants.Add(triggeringUnit);

		if (participants.Count < 2)
			return;

		activated = true;
		m_combatManager.BeginCombat(participants);

	}

}