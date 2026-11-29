using Sisus.Init;
using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UnitStatusEffects : MonoBehaviour<CombatManager> {

	public event Action<StatusEffectInstance> OnEffectAdded;
	public event Action<StatusEffectInstance> OnEffectRemoved;
	public event Action OnEffectsChanged;

	[Header("References")]
	[SerializeField] private Unit m_unit;

	private CombatManager m_combatManager;

	private readonly List<StatusEffectInstance> m_activeEffects = new();
	private readonly List<StatusEffectInstance> m_dueEffects = new();
	private readonly List<Unit> m_participants = new();

	public IReadOnlyList<StatusEffectInstance> ActiveEffects =>
		m_activeEffects;

	private int m_lastProcessedPhase;
	private bool m_isProcessingTicks;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	private void OnEnable() {

		if (m_combatManager != null)
			m_combatManager.CombatEnded += OnCombatEnded;

		if (m_unit != null)
			m_unit.OnLifeStateChanged += OnLifeStateChanged;
	
	}

	private void OnDisable() {

		if (m_combatManager != null)
			m_combatManager.CombatEnded -= OnCombatEnded;

		if (m_unit != null)
			m_unit.OnLifeStateChanged -= OnLifeStateChanged;

		Clear();

	}

	public bool TryApply(
		StatusEffectDefinition definition, Unit source = null) {

		if (definition == null || definition.DurationTurns <= 0)
			return false;

		if (GetEligibleHealth() == null)
			return false;

		if (m_combatManager.IsInCombat && !CombatHasUnit())
			return false;

		if(!CanApply(definition)) 
			return false;

		int phase = m_combatManager.Phase;
		int index = FindEffectIndex(definition);

		if (index >= 0) {

			if(definition.ReapplyMode == StatusEffectReapplyMode.Ignore)
				return true;

			StatusEffectInstance instance = m_activeEffects[index];
			instance.Reapply(phase, source);
			definition.OnReapplied(instance);

			OnEffectsChanged?.Invoke();

		} else {
			
			StatusEffectInstance instance = new StatusEffectInstance(
				definition,
				m_unit,
				phase,
				source
			);

			m_activeEffects.Add(instance);
			definition.OnApplied(instance);

			OnEffectAdded?.Invoke(instance);
			OnEffectsChanged?.Invoke();

		}
		
		return true;

	}

	public bool CanApply(StatusEffectDefinition incoming) {
	
		if (incoming == null)
			return false;

		if (incoming.IsCombatOnly && (m_combatManager == null || !m_combatManager.IsInCombat))
			return false;

		if (!incoming.CanApplyTo(m_unit))
			return false;

		foreach (StatusEffectInstance effect in m_activeEffects) {

			if (effect.Definition == null)
				continue;

			if (effect.Definition.BlocksApplication(
					effect,
					incoming)) {
				
				return false;
			
			}

		}

		return true;

	}

	internal bool HasEffect(StatusEffectDefinition definition) =>
		definition != null && FindEffectIndex(definition) >= 0;

	private void Update() {
		
		if (m_activeEffects.Count == 0)
			return;

		if (m_combatManager == null || m_combatManager.IsInCombat)
			return;

		if (GetEligibleHealth() == null) {
			Clear();
			return;
		}

		ProcessTicks();

	}

	public void ProcessTurnStart(int phase) {

		if (phase <= m_lastProcessedPhase || m_activeEffects.Count == 0 || m_isProcessingTicks)
			return;

		if (GetEligibleHealth() == null || !m_combatManager.IsInCombat)
			return;

		if (phase != m_combatManager.Phase || m_unit.UnitFaction != m_combatManager.ActiveFaction)
			return;

		m_lastProcessedPhase = phase;
		ProcessTicks();

	}

	private void ProcessTicks() {
		
		bool isInCombat = m_combatManager.IsInCombat;
		int phase = m_combatManager.Phase;
		double currentTime = Time.timeAsDouble;

		foreach (StatusEffectInstance effect in m_activeEffects) {
			if (effect.Definition == null || IsTickDue(effect, isInCombat, phase, currentTime))
				m_dueEffects.Add(effect);
		}

		if (m_dueEffects.Count == 0)
			return;

		bool effectsChanged = false;
		m_isProcessingTicks = true;

		try {
			
			foreach (StatusEffectInstance effect in m_dueEffects) {
			
				if (m_combatManager.IsInCombat != isInCombat || m_combatManager.Phase != phase)
					break;

				if (!m_activeEffects.Contains(effect))
					continue;

				if (effect.Definition == null) {
					m_activeEffects.Remove(effect);
					effectsChanged = true;
					continue;
				}

				if (!IsTickDue(effect, isInCombat, phase, currentTime))
					continue;

				if (!isInCombat)
					effect.ScheduleExplorationTick(currentTime);

				effect.Definition.OnTurnStart(effect);

				if (GetEligibleHealth() == null) {
					Clear();
					break;
				}

				if (!m_activeEffects.Contains(effect))
					continue;

				int previousRemainingTurns = effect.RemainingTurns;
				bool expired = isInCombat ? effect.AdvanceTurn(phase) : effect.AdvanceDuration();

				if (expired)
					Remove(effect, expired: true);

				if (effect.RemainingTurns != previousRemainingTurns)
					effectsChanged = true;
			
			}

		} finally {
			m_dueEffects.Clear();
			m_isProcessingTicks = false;
		
		}

		if (effectsChanged)
			OnEffectsChanged?.Invoke();

	}

	private static bool IsTickDue(
		StatusEffectInstance effect, bool isInCombat, int phase, double currentTime) {

		if (isInCombat)
			return effect.LastAppliedPhase < phase;

		return !effect.Definition.IsCombatOnly && effect.IsExplorationTickDue(currentTime);
	
	}

	public bool Remove(StatusEffectInstance effect) => Remove(effect, expired: false);

	private bool Remove(StatusEffectInstance effect, bool expired) {
	
		if (effect == null || !m_activeEffects.Remove(effect))
			return false;

		if (expired && effect.Definition != null) {
			try {
				effect.Definition.OnExpired(effect);
			} catch (Exception exception) {
				Debug.LogException(exception, this);
			}
		}

		OnEffectRemoved?.Invoke(effect);
		OnEffectsChanged?.Invoke();

		return true;
	
	}

	public bool Remove(StatusEffectDefinition definition) {
		
		int index = FindEffectIndex(definition);

		if (index < 0)
			return false;

		return Remove(m_activeEffects[index]);

	}


	public void Clear() {
		
		var snapshot = m_activeEffects.ToArray();

		m_activeEffects.Clear();
		m_lastProcessedPhase = 0;

		foreach (var effect in snapshot)
			OnEffectRemoved?.Invoke(effect);

		if (snapshot.Length > 0)
			OnEffectsChanged?.Invoke();
	
	}


	private UnitHealth GetEligibleHealth() {

		if(!isActiveAndEnabled)
			return null;

		if (m_unit == null || !m_unit.isActiveAndEnabled || !m_unit.IsAlive || m_unit.IsKnockdown)
			return null;

		if (m_combatManager == null)
			return null;

		UnitHealth health = m_unit.UnitHealth;
		return health != null && health.HasHealth ? health : null;

	}

	private bool CombatHasUnit() {
		
		m_combatManager.CopyParticipants(m_unit.UnitFaction, m_participants);
		bool isParticipant = m_participants.Contains(m_unit);
		m_participants.Clear();
		
		return isParticipant;

	}

	private int FindEffectIndex(StatusEffectDefinition definition) {
		
		for (int i = 0; i < m_activeEffects.Count; i++) {
		
			if (m_activeEffects[i].Definition == definition)
				return i;
		
		}

		return -1;

	}

	private void OnLifeStateChanged(UnitLifeState state) {
		
		if (state != UnitLifeState.Normal)
			Clear();

	}

	private void OnCombatEnded() {
		
		m_lastProcessedPhase = 0;

		double currentTime = Time.timeAsDouble;
		foreach (StatusEffectInstance effect in m_activeEffects.ToArray()) {
			StatusEffectDefinition definition = effect.Definition;
			if (definition == null || !m_activeEffects.Contains(effect))
				continue;

			if (definition.IsCombatOnly) {
				Remove(effect);
				continue;
			}

			effect.ResumeExploration(currentTime);
		}

	}

	public void ModifyOutgoingDamage(DamageContext context) {
	
		foreach (StatusEffectInstance effect in m_activeEffects.ToArray()) {
		
			if (!m_activeEffects.Contains(effect))
				continue;

			effect.Definition.ModifyOutgoingDamage(
				effect,
				context
			);

		}

	}

	public void ModifyIncomingDamage(DamageContext context) {

		foreach (StatusEffectInstance effect in m_activeEffects.ToArray()) {

			if (!m_activeEffects.Contains(effect))
				continue;

			effect.Definition.ModifyIncomingDamage(
				effect,
				context
			);

		}

	}


	public void RedirectIncomingDamage(DamageContext context) {

		foreach (var effect in m_activeEffects.ToArray()) {
		
			if (!m_activeEffects.Contains(effect))
				continue;

			effect.Definition.RedirectIncomingDamage(
				effect,
				context
			);
		
		}

	}


}
