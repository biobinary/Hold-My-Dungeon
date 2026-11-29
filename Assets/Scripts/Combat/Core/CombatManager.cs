using Sisus.Init;
using System;
using System.Collections.Generic;
using System.Linq;

[Service]
public sealed class CombatManager {

	public event Action CombatStarted;
	public event Action CombatEnded;
	public event Action<int> RoundStarted;
	public event Action<int> PhaseStarted;
	internal event Action<UnitFaction> FactionTurnEnded;
	public event Action<long> EnvironmentTurnStarted;
	public event Action TurnChanged;
	public event Action<Unit> UnitTurnEnded;

	private readonly CombatTurnRegistry m_turnRegistry = new();
	private readonly List<EnvironmentActor> m_environmentActors = new();
	private HashSet<Unit> m_activeUnits = new();

	public GameplayMode Mode { get; private set; } = GameplayMode.Exploration;
	public int Round { get; private set; }
	public int Phase { get; private set; }
	public UnitFaction ActiveFaction { get; private set; } = UnitFaction.None;
	
	public bool IsInCombat => Mode == GameplayMode.Combat;
	public bool IsActionInProgress { get; private set; }
	public bool PlayerWonLastCombat { get; private set; }

	private long m_actionTicket;
	private long m_environmentTurnTicket;
	private bool m_environmentTurnCompleted;
	private bool m_isResolvingPassiveEffects;
	private bool m_combatContinuationPending;

	public void BeginCombat(IEnumerable<Unit> units, IEnumerable<EnvironmentActor> environmentActors = null) {
		
		if (units == null)
			return;

		List<Unit> participants = new(units);
		
		if (IsInCombat) {
		
			foreach (Unit unit in participants)
				RegisterParticipant(unit);

			RegisterEnvironmentActors(environmentActors);
			
			return;
		
		}

		m_turnRegistry.Clear();
		foreach (Unit unit in participants)
			m_turnRegistry.RegisterUnit(unit);

		if (!m_turnRegistry.HasOpposingFactions()) {
			m_turnRegistry.Clear();
			return;
		}

		m_environmentActors.Clear();
		RegisterEnvironmentActors(environmentActors);

		Mode = GameplayMode.Combat;
		Round = 0;
		Phase = 0;
		ActiveFaction = UnitFaction.None;
		m_activeUnits.Clear();
		m_environmentTurnCompleted = false;
		
		try {
			CombatStarted?.Invoke();
		
		} finally {
			AdvanceTurn();
		
		}

	}

	public void CopyActiveUnits(List<Unit> results) {
		
		if (results == null)
			return;

		results.Clear();
		results.AddRange(m_activeUnits);
	
	}

	public void CopyParticipants(UnitFaction faction, List<Unit> results) {
	
		if (results == null)
			return;

		results.Clear();
		results.AddRange(m_turnRegistry.GetUnits(faction));
	
	}

	public void CopyEnvironmentActors(List<EnvironmentActor> results) {

		if (results == null)
			return;

		m_environmentActors.RemoveAll(
			actor => actor == null
		);
		
		results.Clear();
		results.AddRange(
			m_environmentActors
		);

	}

	public bool RegisterEnvironmentActor(EnvironmentActor actor) {

		if (!IsInCombat || actor == null)
			return false;

		m_environmentActors.RemoveAll(
			registered => registered == null
		);

		if (m_environmentActors.Contains(actor))
			return false;

		m_environmentActors.Add(actor);
		return true;

	}

	private void RegisterEnvironmentActors(IEnumerable<EnvironmentActor> actors) {

		m_environmentActors.RemoveAll(
			actor => actor == null
		);

		if (actors == null)
			return;

		foreach (EnvironmentActor actor in actors) {
			
			if (actor != null && !m_environmentActors.Contains(actor))
				m_environmentActors.Add(actor);

		}

	}

	private void AdvanceTurn() {

		if (!IsInCombat || IsActionInProgress)
			return;

		if (m_isResolvingPassiveEffects) {
			m_combatContinuationPending = true;
			return;
		}

		do {

			if (!m_turnRegistry.HasOpposingFactions()) {
				EndCombat();
				return;
			}

			if (m_activeUnits.Count == 0 &&
				(ActiveFaction is UnitFaction.Player or UnitFaction.Enemy) &&
				FactionTurnEnded != null) {

				m_isResolvingPassiveEffects = true;

				try {
					FactionTurnEnded.Invoke(ActiveFaction);

				} catch (Exception exception) {
					UnityEngine.Debug.LogException(exception);

				} finally {
					m_isResolvingPassiveEffects = false;
					m_combatContinuationPending = false;

				}

				if (!IsInCombat)
					return;

				if (!m_turnRegistry.HasOpposingFactions()) {
					EndCombat();
					return;
				}
			}

			if (ActiveFaction == UnitFaction.Enemy && m_activeUnits.Count == 0) {
				StartEnvironmentTurn();
				return;
			}

			if (ActiveFaction == UnitFaction.Environment && !m_environmentTurnCompleted)
				return;

			if (!m_turnRegistry.TryNext(out UnitFaction faction, out HashSet<Unit> units)) {
				EndCombat();
				return;
			}

			ActiveFaction = faction;
			m_activeUnits = units;
			Phase++;

			m_isResolvingPassiveEffects = true;

			try {

				if (faction == UnitFaction.Player) {
					Round++;
					RoundStarted?.Invoke(Round);
				}

				foreach (Unit unit in m_activeUnits.ToArray()) {

					if (!IsInCombat)
						break;

					if (!m_activeUnits.Contains(unit) || !m_turnRegistry.Contains(unit))
						continue;

					unit.BeginTurn();

					if (unit.UnitAbilitySet != null)
						unit.UnitAbilitySet.TickCooldowns();

					UnitStatusEffects statusEffects = unit.UnitStatusEffects;
					if (statusEffects != null)
						statusEffects.ProcessTurnStart(Phase);

				}

				if (IsInCombat && m_activeUnits.Count > 0 && m_turnRegistry.HasOpposingFactions())
					PhaseStarted?.Invoke(Phase);

			} finally {
				m_isResolvingPassiveEffects = false;
				m_combatContinuationPending = false;

			}

			if (!IsInCombat)
				return;

			if (!m_turnRegistry.HasOpposingFactions()) {
				EndCombat();
				return;
			}

		} while (m_activeUnits.Count == 0);

		TurnChanged?.Invoke();

	}

	private void StartEnvironmentTurn() {

		ActiveFaction = UnitFaction.Environment;
		m_activeUnits.Clear();
		m_environmentTurnCompleted = false;
		Phase++;
		
		long ticket = ++m_environmentTurnTicket;

		try {
		
			TurnChanged?.Invoke();

			if (!IsEnvironmentTurn(ticket))
				return;

			if (EnvironmentTurnStarted == null) {
				
				UnityEngine.Debug.LogError(
					"Environment turn coordinator is unavailable."
				);
				
				CompleteEnvironmentTurn(ticket);
				return;

			}

			EnvironmentTurnStarted.Invoke(ticket);

		} catch (Exception exception) {
			UnityEngine.Debug.LogException(exception);
			CompleteEnvironmentTurn(ticket);
		
		}

	}

	public bool IsEnvironmentTurn(long ticket) {
		return IsInCombat && ActiveFaction == UnitFaction.Environment &&
			!m_environmentTurnCompleted && ticket == m_environmentTurnTicket;
	}

	public void CompleteEnvironmentTurn(long ticket) {

		if (!IsEnvironmentTurn(ticket))
			return;

		m_environmentTurnCompleted = true;
		ContinueCombatIfNeeded();

	}

	public bool RegisterParticipant(Unit unit) {

		if (!IsInCombat || !m_turnRegistry.RegisterUnit(unit))
			return false;

		unit.ResetAP();
		return true;

	}

	public void UnregisterParticipant(Unit unit) {
		
		if (ReferenceEquals(unit, null) || !m_turnRegistry.UnregisterUnit(unit))
			return;

		m_activeUnits.Remove(unit);
		
		if (unit != null && unit.UnitAbilitySet != null)
			unit.UnitAbilitySet.ResetCooldowns();

		ContinueCombatIfNeeded();

	}

	public bool CanAct(Unit unit) {

		bool isUnitValidAndActive = (
			unit != null &&
			unit.isActiveAndEnabled &&
			unit.IsAlive &&
			!unit.IsKnockdown
		);
		
		if (!isUnitValidAndActive || IsActionInProgress || m_isResolvingPassiveEffects)
			return false;

		bool isUnitValidInCombat = (
			unit.UnitFaction == ActiveFaction &&
			m_activeUnits.Contains(unit) &&
			m_turnRegistry.Contains(unit)
		);

		return !IsInCombat || isUnitValidInCombat;
	
	}

	public bool TryReserveAction(Unit unit, out long ticket, out bool usesAP) {

		usesAP = IsInCombat;
		ticket = 0;

		if (!CanAct(unit))
			return false;

		IsActionInProgress = true;
		ticket = ++m_actionTicket;
		return true;

	}

	public void ReleaseAction(long ticket) {

		if (!IsActionInProgress || ticket != m_actionTicket)
			return;

		IsActionInProgress = false;
		ContinueCombatIfNeeded();
	}

	internal void ResolvePassive(Action resolve) {

		if (!IsInCombat || IsActionInProgress || m_isResolvingPassiveEffects) {
			resolve();
			return;
		}

		m_isResolvingPassiveEffects = true;
		
		try {
			resolve();
		
		} finally {
		
			m_isResolvingPassiveEffects = false;
			
			if (m_combatContinuationPending) {
				m_combatContinuationPending = false;
				ContinueCombatIfNeeded();
			
			}

		}

	}

	private void ContinueCombatIfNeeded() {

		if (!IsInCombat || IsActionInProgress)
			return;

		if (m_isResolvingPassiveEffects) {
			m_combatContinuationPending = true;
			return;
		}

		if (!m_turnRegistry.HasOpposingFactions())
			EndCombat();
		
		else if (ActiveFaction == UnitFaction.Environment) {
			if (m_environmentTurnCompleted)
				AdvanceTurn();
		}

		else if (m_activeUnits.Count == 0)
			AdvanceTurn();

	}

	public void EndTurnUnit(Unit unit) {
		
		if (!IsInCombat || !CanAct(unit))
			return;

		if (!m_activeUnits.Remove(unit))
			return;

		try {
			
			UnitTurnEnded?.Invoke(unit);

		} finally {
			
			if (m_activeUnits.Count == 0)
				AdvanceTurn();

		}
	
	}

	public void EndCombat() {
		
		if (!IsInCombat)
			return;

		bool hasEligiblePlayer = m_turnRegistry.GetUnits(UnitFaction.Player)
			.Any(m_turnRegistry.Contains);
		
		bool hasEligibleEnemy = m_turnRegistry.GetUnits(UnitFaction.Enemy)
			.Any(m_turnRegistry.Contains);

		PlayerWonLastCombat = hasEligiblePlayer && !hasEligibleEnemy;

		Mode = GameplayMode.Exploration;
		ActiveFaction = UnitFaction.None;
		Round = 0;
		Phase = 0;
		m_environmentTurnTicket++;
		m_environmentTurnCompleted = false;
		
		foreach (Unit unit in m_turnRegistry.GetUnits(UnitFaction.Player)) {
			
			if (unit == null)
				continue;

			if (unit.UnitAbilitySet != null)
				unit.UnitAbilitySet.ResetCooldowns();
			
			if (unit.ActionPoints != null)
				unit.ActionPoints.Refill();
		
		}

		foreach (Unit unit in m_turnRegistry.GetUnits(UnitFaction.Enemy)) {

			if (unit == null)
				continue;

			if (unit != null && unit.UnitAbilitySet != null)
				unit.UnitAbilitySet.ResetCooldowns();

			if (unit.ActionPoints != null)
				unit.ActionPoints.Refill();

		}

		m_activeUnits.Clear();
		m_environmentActors.Clear();
		m_turnRegistry.Clear();
		CombatEnded?.Invoke();
	
	}

}
