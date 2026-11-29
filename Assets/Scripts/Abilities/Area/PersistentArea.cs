using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;
using Sisus.Init;
using DG.Tweening;

[Flags]
public enum PersistentAreaTrigger {
	None = 0,
	OnEnter = 1 << 0,
	OnExit = 1 << 1,
	OnTurnStart = 1 << 2,
	OnTurnEnd = 1 << 3,
	OnRoundStart = 1 << 4
}

public abstract class PersistentArea : MonoBehaviour<CombatManager, VFXRuntime> {

	[Header("Persistent Area Settings")]
	[FormerlySerializedAs("m_combatPhases")]
	[SerializeField, Min(1)] private int m_combatRounds = 2;
	[SerializeField, Min(0.01f)] private float m_explorationSeconds = 5f;
	[SerializeField, Min(0.01f)] private float m_explorationTickInterval = 1f;
	[SerializeField] private PersistentAreaTrigger m_triggers = PersistentAreaTrigger.OnRoundStart;

	[Header("Persistent Area Visual Settings")]
	[SerializeField, Min(0f)] private float m_referenceRadius = 1f;
	[SerializeField, Min(0f)] private float m_expireScaleDuration = 0.25f;

	protected Unit Caster { get; private set; }
	protected VFXRuntime VFXRuntime { get; private set; }

	protected virtual bool AffectsKnockedDownUnits => false;

	protected abstract void ApplyEffect(PersistentAreaTrigger trigger, IReadOnlyList<Unit> units);

	private const PersistentAreaTrigger MovementTriggers =
		PersistentAreaTrigger.OnEnter | PersistentAreaTrigger.OnExit;
	private const PersistentAreaTrigger ExplorationTickTriggers =
		PersistentAreaTrigger.OnTurnStart | PersistentAreaTrigger.OnTurnEnd;

	private readonly AreaUnitQuery m_query = new();
	private readonly Vector3[] m_centers = new Vector3[1];
	private HashSet<Unit> m_inside = new();
	private HashSet<Unit> m_seen = new();

	private bool TracksMovement => (m_triggers & MovementTriggers) != 0;

	private AbilityDefinition m_ability;
	private CombatManager m_combat;
	private GridSystem m_grid;
	private GridMap m_map;
	private UnitFaction m_casterFaction;
	private bool m_active;
	private bool m_expiring;
	private Tween m_expireTween;
	private bool m_spawnedInCombat;
	private int m_lastRound;
	private int m_roundsLeft;
	private double m_expiresAt;
	private double m_nextExplorationTickAt;

	protected override void Init(CombatManager combatManager, VFXRuntime VFXRuntime) {
		m_combat = combatManager;
		this.VFXRuntime = VFXRuntime;
	}

	public void Initialize(AbilityDefinition ability, Unit caster, float radiusWorld) {
		TryInitialize(ability, caster, radiusWorld);
	}

	protected bool TryInitialize(AbilityDefinition ability, Unit caster, float radiusWorld) {

		if (m_map != null || !isActiveAndEnabled)
			return false;

		if (m_combat == null || ability == null || caster == null)
			return false;

		GridSystem grid = caster.GridSystem;
		if (grid == null || !grid.HasActiveGrid)
			return false;

		float scaleFactor = AbilityVFXController.ResolveRadiusScale(
			radiusWorld, m_referenceRadius
		);

		ApplyScaleFactor(scaleFactor, radiusWorld);
		
		Caster = caster;
		
		m_ability = ability;
		m_grid = grid;
		m_map = grid.GridMap;
		m_casterFaction = caster.UnitFaction;
		m_centers[0] = transform.position;

		m_spawnedInCombat = m_combat.IsInCombat;
		m_lastRound = m_combat.Round;
		m_roundsLeft = m_combatRounds;
		double now = Time.timeAsDouble;
		m_expiresAt = now + m_explorationSeconds;
		m_nextExplorationTickAt = now + m_explorationTickInterval;

		m_active = true;
		m_combat.CombatStarted += Expire;
		m_combat.CombatEnded += Expire;
		m_combat.RoundStarted += HandleRoundStarted;
		m_combat.PhaseStarted += HandlePhaseStarted;
		m_combat.FactionTurnEnded += HandleFactionTurnEnded;

		try {
			if (TracksMovement) {
				using var pooledTargets = ListPool<Unit>.Get(out List<Unit> targets);
				CollectOccupants(targets);
				m_inside.UnionWith(targets);
			}
		
		} catch {
			Expire();
			throw;
		
		}

		return true;

	}

	protected virtual void ApplyScaleFactor(float scaleFactor, float radiusWorld) {
		transform.localScale *= scaleFactor;
	}

	private void LateUpdate() {

		if (!CheckMap())
			return;

		if (!m_spawnedInCombat) {
			double now = Time.timeAsDouble;
			if (now >= m_expiresAt) {
				Expire();
				return;
			}

			PersistentAreaTrigger tickTriggers = m_triggers & ExplorationTickTriggers;
			if (tickTriggers != PersistentAreaTrigger.None && now >= m_nextExplorationTickAt) {
				m_nextExplorationTickAt = now + m_explorationTickInterval;
				ApplyOccupantTrigger(tickTriggers);
				return;
			}
		}

		if (TracksMovement)
			m_combat.ResolvePassive(RefreshOccupants);

	}

	private void HandlePhaseStarted(int phase) {
		ApplyOccupantTrigger(PersistentAreaTrigger.OnTurnStart, m_combat.ActiveFaction);
	}

	private void HandleFactionTurnEnded(UnitFaction faction) {
		ApplyOccupantTrigger(PersistentAreaTrigger.OnTurnEnd, faction);
	}

	private void HandleRoundStarted(int round) {

		if (!m_spawnedInCombat || round <= m_lastRound || !CheckMap())
			return;

		m_lastRound = round;
		m_roundsLeft--;

		try {
			ApplyOccupantTrigger(PersistentAreaTrigger.OnRoundStart);
		} finally {
			if (m_roundsLeft <= 0)
				Expire();
		}

	}

	private void ApplyOccupantTrigger(PersistentAreaTrigger trigger, UnitFaction? faction = null) {

		if (!HasTrigger(trigger) || !CheckMap())
			return;

		using var pooledTargets = ListPool<Unit>.Get(out List<Unit> targets);
		CollectOccupants(targets);

		if (TracksMovement)
			UpdateOccupants(targets);

		if (!m_active)
			return;

		targets.RemoveAll(unit => !CanAffectTarget(unit) ||
			(faction.HasValue && unit.UnitFaction != faction.Value));

		if (targets.Count > 0)
			ApplyEffect(trigger, targets);

	}

	private void RefreshOccupants() {

		using var pooledTargets = ListPool<Unit>.Get(out List<Unit> targets);
		CollectOccupants(targets);
		UpdateOccupants(targets);

	}

	private void CollectOccupants(List<Unit> targets) {
		m_query.CollectAffectedUnits(m_ability, m_grid, m_casterFaction, m_centers, targets);
	}

	private void UpdateOccupants(IReadOnlyList<Unit> occupants) {

		m_seen.Clear();
		m_seen.UnionWith(occupants);

		using var pooledExits = ListPool<Unit>.Get(out List<Unit> exitingUnits);
		using var pooledEntries = ListPool<Unit>.Get(out List<Unit> enteringUnits);

		if (HasTrigger(PersistentAreaTrigger.OnExit)) {
			foreach (Unit unit in m_inside) {
				if (!m_seen.Contains(unit) && CanAffectTarget(unit))
					exitingUnits.Add(unit);
			}
		}

		if (HasTrigger(PersistentAreaTrigger.OnEnter)) {
			foreach (Unit unit in occupants) {
				if (!m_inside.Contains(unit) && CanAffectTarget(unit))
					enteringUnits.Add(unit);
			}
		}

		(m_inside, m_seen) = (m_seen, m_inside);

		if (exitingUnits.Count > 0)
			ApplyEffect(PersistentAreaTrigger.OnExit, exitingUnits);

		if (m_active && enteringUnits.Count > 0)
			ApplyEffect(PersistentAreaTrigger.OnEnter, enteringUnits);

	}

	private bool HasTrigger(PersistentAreaTrigger trigger) {
		return (m_triggers & trigger) != 0;
	}

	protected bool CanAffectTarget(Unit unit) {

		if (!m_active || unit == null || !unit.isActiveAndEnabled)
			return false;

		if (!unit.IsAlive || !unit.IsOnGrid)
			return false;

		if (unit.IsKnockdown)
			return AffectsKnockedDownUnits;

		return unit.UnitHealth.HasHealth;

	}

	private bool CheckMap() {
		
		if (!m_active) return false;
		if (ReferenceEquals(m_grid.GridMap, m_map) && m_map.IsInitialized)
			return true;

		Expire();
		return false;

	}

	public void Expire() {
		
		if (!m_active) 
			return;
		
		m_active = false;

		m_combat.CombatStarted -= Expire;
		m_combat.CombatEnded -= Expire;
		m_combat.RoundStarted -= HandleRoundStarted;
		m_combat.PhaseStarted -= HandlePhaseStarted;
		m_combat.FactionTurnEnded -= HandleFactionTurnEnded;

		m_inside.Clear();
		m_seen.Clear();
		m_expiring = true;

		if (isActiveAndEnabled) {
			
			try {
				m_expireTween = CreateExpireTween(m_expireScaleDuration);
			
			} catch (Exception error) {
				Debug.LogException(error, this);
			
			}

		}

		if (m_expireTween.IsActive() && !m_expireTween.IsComplete()) {

			TweenCallback destroyArea = () => {
				Destroy(gameObject);
			};
			
			m_expireTween.onComplete = destroyArea + m_expireTween.onComplete;
			m_expireTween.Play();
			
			return;

		}

		Destroy(gameObject);

	}

	protected virtual Tween CreateExpireTween(float duration) {
		
		if (duration > 0f)
			return transform.DOScale(Vector3.zero, duration).SetEase(Ease.Linear);

		return null;

	}

	protected virtual void OnDisable() {

		m_expireTween?.Kill();
		m_expireTween = null;

		if (m_active)
			Expire();
		else if (m_expiring)
			Destroy(gameObject);

	}

	private void OnDestroy() {
		m_expireTween?.Kill();
		m_expireTween = null;
	}

}
