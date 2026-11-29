using Sisus.Init;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using static UnityEngine.UI.CanvasScaler;

[DisallowMultipleComponent]
public sealed class MagicShiftStatusEffectProvider : MonoBehaviour<
	CombatManager, VFXRuntime> {

	[Header("Phase Shift")]
	[SerializeField] private PhaseShiftStatusEffect m_phaseShift;
	[SerializeField, Tooltip("Inclusive minimum (X) and maximum (Y) delay in rounds.")]
	private Vector2Int m_phaseShiftRoundInterval = new(1, 2);

	[Header("Spell Shift")]
	[SerializeField] private SpellShiftStatusEffect m_defaultSpellShift;
	[SerializeField] private Dictionary<string, SpellShiftStatusEffect> m_spellShiftByUnitTag = new();
	[SerializeField, Tooltip("Inclusive minimum (X) and maximum (Y) delay in rounds.")]
	private Vector2Int m_spellShiftRoundInterval = new(1, 2);

	[Header("VFX")]
	[SerializeField] private GameObject m_magicShiftImpact;

	private readonly System.Random m_random = new();
	private readonly List<Unit> m_candidates = new();
	private readonly List<Unit> m_enemies = new();

	private CombatManager m_combatManager;
	private VFXRuntime m_vfxRuntime;

	private long m_nextPhaseShiftRound;
	private long m_nextSpellShiftRound;

	protected override void Init(CombatManager combatManager, VFXRuntime VFXRuntime) {
		m_combatManager = combatManager;
		m_vfxRuntime = VFXRuntime;
	}

	private void OnEnable() {

		if (m_combatManager == null)
			return;

		m_combatManager.CombatStarted += ScheduleFirstGrants;
		m_combatManager.FactionTurnEnded += OnFactionTurnEnded;
		m_combatManager.CombatEnded += ResetSchedules;

		if (m_combatManager.IsInCombat)
			ScheduleFirstGrants();

	}

	private void OnDisable() {

		if (m_combatManager != null) {
			m_combatManager.CombatStarted -= ScheduleFirstGrants;
			m_combatManager.FactionTurnEnded -= OnFactionTurnEnded;
			m_combatManager.CombatEnded -= ResetSchedules;
		}

		ResetSchedules();

	}

	private void OnValidate() {
		
		ValidateSchedule(
			m_phaseShift, 
			m_phaseShiftRoundInterval, 
			"Phase Shift"
		);
		
		ValidateSchedule(
			m_defaultSpellShift, 
			m_spellShiftRoundInterval, 
			"Spell Shift"
		);
	
	}

	private void ScheduleFirstGrants() {
		
		m_nextPhaseShiftRound = RollNextRound(
			m_phaseShift, 
			m_phaseShiftRoundInterval
		);

		m_nextSpellShiftRound = RollNextRound(
			m_defaultSpellShift, 
			m_spellShiftRoundInterval
		);

	}

	private void ResetSchedules() {
		m_nextPhaseShiftRound = 0;
		m_nextSpellShiftRound = 0;
	}

	private void OnFactionTurnEnded(UnitFaction faction) {

		if (faction != UnitFaction.Enemy || !m_combatManager.IsInCombat)
			return;

		ProcessSchedule(
			m_phaseShift, 
			m_phaseShiftRoundInterval, 
			ref m_nextPhaseShiftRound, 
			includeEnemies: true
		);
		
		ProcessSchedule(
			m_defaultSpellShift, 
			m_spellShiftRoundInterval, 
			ref m_nextSpellShiftRound, 
			includeEnemies: false,
			effectByTag: m_spellShiftByUnitTag
		);

	}

	private void ProcessSchedule<T>(
		T definition,
		Vector2Int interval,
		ref long nextRound,
		bool includeEnemies,
		Dictionary<string, T> effectByTag = null)
		where T : StatusEffectDefinition {

		if (nextRound == 0 || m_combatManager.Round < nextRound)
			return;

		nextRound = RollNextRound(definition, interval);

		if (nextRound > 0)
			TryApplyToRandomParticipant(
				definition,
				includeEnemies,
				effectByTag
			);

	}

	private long RollNextRound(
		StatusEffectDefinition definition, Vector2Int interval) {

		if (definition == null || definition.DurationTurns < 1 || !IsIntervalValid(interval))
			return 0;

		int delay = m_random.Next(interval.x - 1, interval.y) + 1;
		return (long)m_combatManager.Round + delay;

	}

	private static bool IsIntervalValid(Vector2Int interval) => 
		interval.x >= 1 && interval.y >= interval.x;

	private void ValidateSchedule(
		StatusEffectDefinition definition, 
		Vector2Int interval, 
		string effectName) {

		if (definition == null || definition.DurationTurns < 1)
			Debug.LogWarning(
				$"Assign a {effectName} status with a positive duration.", 
				this
			);

		if (!IsIntervalValid(interval))
			Debug.LogWarning(
				$"{effectName} needs an inclusive round interval with 1 <= X <= Y.", 
				this
			);

	}

	private void TryApplyToRandomParticipant<T>(
		T definition,
		bool includeEnemies,
		Dictionary<string, T> effectByTag = null)
		where T : StatusEffectDefinition {

		m_combatManager.CopyParticipants(
			UnitFaction.Player,
			m_candidates
		);

		if (includeEnemies) {
			m_combatManager.CopyParticipants(UnitFaction.Enemy, m_enemies);
			m_candidates.AddRange(m_enemies);
			m_enemies.Clear();
		}

		try {

			for (int remaining = m_candidates.Count; remaining > 0; remaining--) {

				int index = m_random.Next(remaining);
				Unit candidate = m_candidates[index];
				m_candidates[index] = m_candidates[remaining - 1];

				if (candidate == null)
					continue;

				T selectedEffect = definition;

				if (effectByTag != null &&
					effectByTag.TryGetValue(candidate.tag, out T specificEffect) &&
					specificEffect != null) {

					selectedEffect = specificEffect;

				}

				UnitStatusEffects statuses = candidate.UnitStatusEffects;

				if (statuses == null ||
					statuses.HasEffect(selectedEffect))
					continue;

				if (statuses.TryApply(selectedEffect)) {
					PlayMagicImpactVFX(candidate);
					return;
				}

			}

		} finally {
			m_candidates.Clear();

		}

	}

	private void PlayMagicImpactVFX(Unit candidate) {
		
		if(m_magicShiftImpact == null || m_vfxRuntime == null) 
			return;

		Vector3 position = candidate.TryGetComponent(out UnitVFXAnchors anchors)
			? anchors.Caster.position
			: candidate.transform.position;

		m_vfxRuntime.Play(new VFXSpawnRequest(
			m_magicShiftImpact,
			position,
			Quaternion.identity,
			Vector3.one,
			(anchors == null ? null : anchors.Caster)
		));

	}

}
