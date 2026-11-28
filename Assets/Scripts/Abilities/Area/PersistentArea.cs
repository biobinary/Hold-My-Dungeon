using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using Sisus.Init;
using DG.Tweening;

public abstract class PersistentArea : MonoBehaviour<CombatManager, VFXRuntime> {

	[Header("Persistent Area Settings")]
	[FormerlySerializedAs("m_combatPhases")]
	[SerializeField, Min(1)] private int m_combatRounds = 2;
	[SerializeField, Min(0.01f)] private float m_explorationSeconds = 5f;
	[SerializeField, Min(0.01f)] private float m_stayInterval = 1f;

	[Header("Persistent Area Visual Settings")]
	[SerializeField, Min(0f)] private float m_referenceRadius = 1f;
	[SerializeField, Min(0f)] private float m_expireScaleDuration = 0.25f;

	protected Unit Caster { get; private set; }
	protected VFXRuntime VFXRuntime { get; private set; }

	protected virtual bool AffectsKnockedDownUnits => false;

	protected virtual void OnUnitEnter(Unit unit) { }
	protected virtual void OnUnitStay(Unit unit) { }
	protected virtual void OnUnitExit(Unit unit, bool areaEnded) { }
	protected virtual void OnUnitPhaseStart(Unit unit, int phase) { }

	private readonly AreaUnitQuery m_query = new();
	private readonly Vector3[] m_centers = new Vector3[1];
	private readonly HashSet<Unit> m_inside = new();
	private readonly HashSet<Unit> m_seen = new();
	private readonly List<Unit> m_hits = new();
	private readonly List<Unit> m_exits = new();

	private AbilityDefinition m_ability;
	private CombatManager m_combat;
	private GridSystem m_grid;
	private GridMap m_map;
	private UnitFaction m_casterFaction;
	private bool m_active;
	private bool m_expiring;
	private Tween m_expireTween;
	private bool m_spawnedInCombat;
	private int m_lastPhase;
	private int m_lastRound;
	private int m_roundsLeft;
	private double m_expiresAt;
	private double m_nextStayAt;

	protected override void Init(CombatManager combatManager, VFXRuntime VFXRuntime) {
		m_combat = combatManager;
		this.VFXRuntime = VFXRuntime;
	}

	public void Initialize(AbilityDefinition ability, Unit caster, float radiusWorld) {

		if (m_map != null || !isActiveAndEnabled)
			return;

		if (m_combat == null || ability == null || caster == null)
			return;

		GridSystem grid = caster.GridSystem;
		if (grid == null || !grid.HasActiveGrid)
			return;

		float scaleFactor = AbilityVFXController.ResolveRadiusScale(
			radiusWorld,
			m_referenceRadius
		);

		transform.localScale *= scaleFactor;
		
		Caster = caster;
		
		m_ability = ability;
		m_grid = grid;
		m_map = grid.GridMap;
		m_casterFaction = caster.UnitFaction;
		m_centers[0] = transform.position;

		m_spawnedInCombat = m_combat.IsInCombat;
		m_lastPhase = m_combat.Phase;
		m_lastRound = m_combat.Round;
		m_roundsLeft = m_combatRounds;
		m_expiresAt = Time.timeAsDouble + m_explorationSeconds;
		m_nextStayAt = Time.timeAsDouble + m_stayInterval;

		m_active = true;
		m_combat.CombatStarted += Expire;
		m_combat.CombatEnded += Expire;
		m_combat.RoundStarted += HandleRoundStarted;
		m_combat.PhaseStarted += HandlePhaseStarted;

		try {
			m_combat.ResolvePassive(RefreshOccupants);
		
		} catch {
			Expire();
			throw;
		
		}

	}

	private void LateUpdate() {
		
		if (!CheckMap()) return;

		double now = Time.timeAsDouble;
		if (!m_spawnedInCombat && now >= m_expiresAt) {
			Expire();
			return;
		}

		m_combat.ResolvePassive(RefreshOccupants);

		if (!m_active || m_spawnedInCombat || now < m_nextStayAt)
			return;

		m_nextStayAt = now + m_stayInterval;
		ForEachOccupant(OnUnitStay);

	}

	private void HandlePhaseStarted(int phase) {
		
		if (!m_spawnedInCombat || phase <= m_lastPhase || !CheckMap())
			return;

		m_lastPhase = phase;
		RefreshOccupants();
		ForEachOccupant(unit => OnUnitPhaseStart(unit, phase));

	}

	private void HandleRoundStarted(int round) {

		if (!m_spawnedInCombat || round <= m_lastRound || !CheckMap())
			return;

		m_lastRound = round;

		if (--m_roundsLeft <= 0)
			Expire();

	}

	private void RefreshOccupants() {
		
		m_query.CollectAffectedUnits(
			m_ability, 
			m_grid, 
			m_casterFaction, 
			m_centers, 
			m_hits
		);

		m_seen.Clear();
		m_seen.UnionWith(m_hits);

		m_exits.Clear();
		
		foreach (Unit unit in m_inside) {
			
			if (!m_seen.Contains(unit) || !CanAffect(unit))
				m_exits.Add(unit);
		
		}

		foreach (Unit unit in m_exits) {
			
			m_inside.Remove(unit);
			
			OnUnitExit(unit, areaEnded: false);
			
			if (!m_active) 
				return;

		}

		foreach (Unit unit in m_hits) {
			
			if (!CanAffect(unit) || !m_inside.Add(unit))
				continue;

			OnUnitEnter(unit);
			
			if (!m_active) 
				return;
		
		}

	}

	private void ForEachOccupant(Action<Unit> callback) {
		
		foreach (Unit unit in m_inside) {
			
			if (CanAffect(unit)) 
				callback(unit);

			if (!m_active) 
				break;

		}

	}

	private bool CanAffect(Unit unit) {
		
		if (unit == null || !unit.isActiveAndEnabled) 
			return false;
		
		if (!unit.IsAlive)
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

		foreach (Unit unit in m_inside) {
			
			try { 
			
				OnUnitExit(unit, areaEnded: true); 
			
			} catch (Exception error) { 
			
				Debug.LogException(error, this); 
			
			}

		}

		m_inside.Clear();
		m_expiring = true;

		if (isActiveAndEnabled && m_expireScaleDuration > 0f) {
			
			m_expireTween = transform
				.DOScale(Vector3.zero, m_expireScaleDuration)
				.SetEase(Ease.Linear)
				.OnComplete(() => Destroy(gameObject));
			
			return;

		}

		Destroy(gameObject);

	}

	private void OnDisable() {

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
