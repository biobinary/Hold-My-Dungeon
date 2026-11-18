using System.Collections.Generic;
using UnityEngine;
using Sisus.Init;

public class CombatEncounter : MonoBehaviour<CombatManager> {

	[Header("Participants")]
	[SerializeField] private List<Unit> m_playerParty;
	[SerializeField] private List<Unit> m_enemies;
	[SerializeField] private List<EnvironmentActor> m_environmentActors = new();

	private CombatManager m_combatManager;

	private bool activated;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	public void Activate(Unit triggeringUnit) {

		if (activated)
			return;

		if (triggeringUnit == null || 
			!triggeringUnit.isActiveAndEnabled ||
			!triggeringUnit.IsAlive || 
			triggeringUnit.IsKnockdown)
			return;

		var participants = new HashSet<Unit>();

		foreach (var player in m_playerParty) {

			bool isPlayerValid = (
				player != null && 
				player.isActiveAndEnabled && 
				player.IsAlive &&
				!player.IsKnockdown
			);

			if (isPlayerValid)
				participants.Add(player);

		}

		foreach (var enemy in m_enemies) {

			bool isEnemyValid = (
				enemy != null &&
				enemy.isActiveAndEnabled &&
				enemy.IsAlive &&
				!enemy.IsKnockdown
			);

			if (isEnemyValid)
				participants.Add(enemy);

		}

		participants.Add(triggeringUnit);

		if (participants.Count < 2)
			return;

		activated = true;
		m_combatManager.BeginCombat(participants, m_environmentActors);

	}

}
