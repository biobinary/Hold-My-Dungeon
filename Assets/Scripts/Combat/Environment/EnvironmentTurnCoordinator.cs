using Sisus.Init;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Service(LoadScene = "PreloadScene")]
public sealed class EnvironmentTurnCoordinator : MonoBehaviour<CombatManager> {

	[Header("References")]
	[SerializeField] private ArcaneWall m_arcaneWallPrefab;

	[Header("Arcane Wall Settings")]
	[SerializeField, Min(1)] private int m_maxArcaneWallActor = 5;
	[SerializeField, Range(0.0f, 1.0f)] private float m_arcaneWallSpawnProbability = 0.65f;

	private CombatManager m_combatManager;
	private readonly List<EnvironmentActor> m_actors = new();
	private readonly List<ArcaneWall> m_spawnedArcaneWalls = new();
	private Coroutine m_turnRoutine;
	private long m_turnTicket;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	private void OnEnable() {
		
		if (!isActiveAndEnabled || m_combatManager == null)
			return;

		m_combatManager.CombatStarted += OnCombatStarted;
		m_combatManager.EnvironmentTurnStarted += OnEnvironmentTurnStarted;
		m_combatManager.CombatEnded += OnCombatEnded;

	}

	private void OnDisable() {

		if (m_combatManager != null) {
			m_combatManager.CombatStarted -= OnCombatStarted;
			m_combatManager.EnvironmentTurnStarted -= OnEnvironmentTurnStarted;
			m_combatManager.CombatEnded -= OnCombatEnded;
		}

		long ticket = m_turnTicket;
		StopTurn();

		if (m_combatManager != null)
			m_combatManager.CompleteEnvironmentTurn(ticket);

	}

	private void OnCombatStarted() {

		m_spawnedArcaneWalls.RemoveAll(wall => wall == null);
		foreach (ArcaneWall wall in m_spawnedArcaneWalls) {
			if (!wall.isActiveAndEnabled)
				continue;

			m_combatManager.RegisterEnvironmentActor(wall);
		}

	}

	private void OnEnvironmentTurnStarted(long ticket) {

		if (m_turnRoutine != null) {
			
			Debug.LogError(
				"An environment turn is already running.", 
				this
			);
			
			m_combatManager.CompleteEnvironmentTurn(ticket);
			
			return;

		}

		m_turnTicket = ticket;
		m_combatManager.CopyEnvironmentActors(m_actors);
		m_turnRoutine = StartCoroutine(RunEnvironmentTurn(ticket));

	}

	private IEnumerator RunEnvironmentTurn(long ticket) {

		try {
			
			SummonArcaneWall(ticket);

			foreach (EnvironmentActor actor in m_actors) {

				if (!m_combatManager.IsEnvironmentTurn(ticket))
					break;

				if (actor == null || !actor.isActiveAndEnabled)
					continue;

				IEnumerator action;
			
				try {
					action = actor.ExecuteTurn();
				
				} catch (Exception exception) {
					
					Debug.LogException(
						exception, 
						actor
					);
					
					continue;
				
				}

				if (action != null)
					yield return RunActor(action, actor, ticket);

			}

		} finally {
			m_turnRoutine = null;
			m_turnTicket = 0;
			m_actors.Clear();
			m_combatManager.CompleteEnvironmentTurn(ticket);
		
		}

	}

	private IEnumerator RunActor(IEnumerator action, EnvironmentActor actor, long ticket) {

		Stack<IEnumerator> routines = new();
		routines.Push(action);

		try {
			
			while (routines.Count > 0) {

				if (!m_combatManager.IsEnvironmentTurn(ticket))
					break;

				if (actor == null || !actor.isActiveAndEnabled)
					break;

				IEnumerator current = routines.Peek();
				bool hasNext;
				object instruction = null;

				try {
				
					hasNext = current.MoveNext();
					if (hasNext)
						instruction = current.Current;
				
				} catch (Exception exception) {
					Debug.LogException(exception, actor);
					break;
				}

				if (!hasNext) {
					DisposeRoutine(routines.Pop());
					continue;
				}

				if (instruction is IEnumerator nested) {
					routines.Push(nested);
					continue;
				}

				yield return instruction;

			}

		} finally {
			while (routines.Count > 0)
				DisposeRoutine(routines.Pop());
		}

	}

	private void SummonArcaneWall(long ticket) {
		
		int arcaneWallCount = 0;

		foreach (EnvironmentActor actor in m_actors) {

			if (!m_combatManager.IsEnvironmentTurn(ticket))
				break;

			if (actor == null)
				continue;

			if (actor is ArcaneWall)
				arcaneWallCount++;

		}

		bool canCreateArcaneWall = (
			(arcaneWallCount < m_maxArcaneWallActor) &&
			UnityEngine.Random.value < m_arcaneWallSpawnProbability
		);

		while (canCreateArcaneWall) {

			if (m_arcaneWallPrefab == null)
				break;

			ArcaneWall arcaneWall = Instantiate(
				m_arcaneWallPrefab
			);

			if (m_combatManager.IsEnvironmentTurn(ticket) &&
				m_combatManager.RegisterEnvironmentActor(arcaneWall)) {
				m_actors.Add(arcaneWall);
				m_spawnedArcaneWalls.Add(arcaneWall);
			}

			arcaneWallCount++;

			canCreateArcaneWall = (
				(arcaneWallCount < m_maxArcaneWallActor) &&
				UnityEngine.Random.value < m_arcaneWallSpawnProbability
			);

		}

	}

	private void DisposeRoutine(IEnumerator routine) {

		if (routine is not IDisposable disposable)
			return;

		try {
			disposable.Dispose();
		} catch (Exception exception) {
			Debug.LogException(exception, this);
		}

	}

	private void OnCombatEnded() {
		StopTurn();
	}

	private void StopTurn() {

		if (m_turnRoutine != null)
			StopCoroutine(m_turnRoutine);

		m_turnRoutine = null;
		m_turnTicket = 0;
		m_actors.Clear();

	}

}
