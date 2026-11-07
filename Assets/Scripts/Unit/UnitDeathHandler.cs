using System;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine;

[DisallowMultipleComponent]
public class UnitDeathHandler : MonoBehaviour<CombatManager> {

	[Header("Dependencies")]
	[SerializeField] private Unit m_unit;
	[SerializeField] private UnitHurtbox m_unitHurtbox;
	[SerializeField] private UnitDeathAnimator m_deathAnimator;

	[Header("Gameplay Components To Suspend")]
	[SerializeField] private List<Collider> m_gameplayColliders = new();
	[SerializeField] private List<Behaviour> m_gameplayBehaviours = new();

	private readonly Dictionary<Collider, bool> m_colliderStates = new();
	private readonly Dictionary<Behaviour, bool> m_behaviourStates = new();

	private CombatManager m_combatManager;
	private UnitHealth m_health;

	private bool m_hasStarted;
	private bool m_deathHandled;

	protected override void Init(CombatManager combatManager) {
		m_combatManager = combatManager;
	}

	private void OnEnable() {

		bool isUnitValid = (
			m_unit != null && 
			m_unit.UnitHealth != null
		);

		bool isServicesValid = ( m_combatManager != null );

		if (!isUnitValid || !isServicesValid) {
			Debug.LogError("UnitDeathHandler requires a Unit with assigned health and injected combat/selection services.", this);
			enabled = false;
			return;
		}

		m_health = m_unit.UnitHealth;
		m_health.OnDied += HandleDied;

		if (m_hasStarted && !m_health.IsAlive)
			HandleDied();

	}

	private void Start() {
		
		m_hasStarted = true;

		if (m_health != null && !m_health.IsAlive)
			HandleDied();
	
	}

	private void OnDisable() {
		
		if (!ReferenceEquals(m_health, null))
			m_health.OnDied -= HandleDied;

		m_health = null;

	}

	private void HandleDied() {
		
		if (m_deathHandled || m_unit == null)
			return;

		m_deathHandled = true;
		bool isPlayer = m_unit.UnitFaction == UnitFaction.Player;

		// TODO (Last Player): count living Players on this same active grid. When
		// none remain, convert knockdowns to dead and release their cells. Until
		// that feature is implemented, every Player at zero HP retains its cell.

		RunCleanup(() => m_unit.SetKnockedDown(isPlayer));
		RunCleanup(StopMotor);
		RunCleanup(() => m_unit.UnitAbilityAnimator?.CancelPrepare());
		RunCleanup(() => m_unit.UnitAbilityAnimator?.InterruptCast());
		RunCleanup(SuspendConfiguredComponents);
		RunCleanup(() => m_combatManager.UnregisterParticipant(m_unit));

		if (m_deathAnimator != null) {
			bool isKnockdown = isPlayer;
			m_deathAnimator.Play(isKnockdown);
		}

		if(m_unitHurtbox != null) {
			bool isDisableHurtbox = !isPlayer;
			m_unitHurtbox.SetEnabled(!isDisableHurtbox);
		}

		// Action cleanup and ticket release remain owned by the action/executor.
		// TODO (Recover from knnockdown): after safe placement and old-action cleanup, restore the
		// captured component flags, occupancy and encounter participation explicitly.
		// Recover from currently changes HP only; it does not clear gameplay suspension.

	}

	private void StopMotor() {
		
		UnitMotor motor = m_unit.UnitMotor;
		if (motor == null)
			return;

		motor.Stop();
		SuspendBehaviour(motor);

	}

	private void SuspendConfiguredComponents() {
		
		if (m_gameplayColliders != null) {
		
			foreach (Collider collider in m_gameplayColliders) {
			
				if (collider == null)
					continue;

				if (!m_colliderStates.ContainsKey(collider))
					m_colliderStates.Add(collider, collider.enabled);

				collider.enabled = false;

			}

		}

		if (m_gameplayBehaviours != null) {
		
			foreach (Behaviour behaviour in m_gameplayBehaviours)
				SuspendBehaviour(behaviour);
		
		}

	}

	private void SuspendBehaviour(Behaviour behaviour) {
		
		if (behaviour == null)
			return;

		if (behaviour is Unit || behaviour is UnitHealth ||
			behaviour is UnitDeathHandler || behaviour is Animator ||
			behaviour is ActionExecutor) {
			Debug.LogWarning("UnitDeathHandler cannot suspend a core unit component, visual Animator or shared ActionExecutor.", this);
			return;
		}

		if (!m_behaviourStates.ContainsKey(behaviour))
			m_behaviourStates.Add(behaviour, behaviour.enabled);

		behaviour.enabled = false;
	
	}

	private void RunCleanup(Action cleanup) {
		
		try {
			cleanup();

		} catch (Exception exception) {
			// A listener failure must not prevent the remaining death cleanup.
			Debug.LogException(exception, this);

		}

	}

}
