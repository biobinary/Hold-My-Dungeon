using System;
using UnityEngine;
using Sisus.Init;

public enum UnitLifeState {
	Normal,
	Knockdown,
	Dead
}

public class Unit : MonoBehaviour<GridSystem> {

	public event Action<UnitLifeState> OnLifeStateChanged;

	[Header("Dependencies")]
	[SerializeField] private UnitMotor m_unitMotor;
	[SerializeField] private UnitAbilitySet m_unitAbilitySet;
	[SerializeField] private ActionPoints m_actionPoints;
	[SerializeField] private UnitAbilityAnimator m_unitAbilityAnimator;
	[SerializeField] private UnitHealth m_unitHealth;
	[SerializeField] private UnitStatusEffects m_unitStatusEffects;

	[Header("Unit Settings")]
	[SerializeField] private UnitFaction m_unitFaction;
	[SerializeField] private Transform m_projectileOrigin;
	[SerializeField] private Transform m_targetPoint;

	[Min(0.01f)][Tooltip("Grid distance covered by one AP. Each move rounds its total AP cost up.")]
	[SerializeField] private float m_movementDistancePerAP = 1.0f;

	[Header("Enemy AI")]
	[SerializeField] private EnemyCombatPersonality m_enemyCombatPersonality;

	[Header("Player Stats")]
	[SerializeField] private PlayerStats m_playerStats;
	
	public UnitMotor UnitMotor => m_unitMotor;
	public UnitAbilitySet UnitAbilitySet => m_unitAbilitySet;
	public ActionPoints ActionPoints => m_actionPoints;
	public UnitAbilityAnimator UnitAbilityAnimator => m_unitAbilityAnimator;
	public UnitHealth UnitHealth => m_unitHealth;
	public PlayerStats PlayerStats => m_playerStats;
	public UnitStatusEffects UnitStatusEffects => m_unitStatusEffects;
	internal EnemyCombatPersonality EnemyPersonality => m_enemyCombatPersonality;

	public UnitLifeState LifeState { get; private set; } = UnitLifeState.Normal;
	public bool IsAlive => m_unitHealth != null && LifeState != UnitLifeState.Dead;
	public bool IsKnockdown => LifeState == UnitLifeState.Knockdown;
	
	public UnitFaction UnitFaction => m_unitFaction;
	public Transform ProjectileOrigin => m_projectileOrigin;
	public Transform TargetPoint => m_targetPoint;

	public float MovementDistancePerAP {
		
		get {

			float result = Mathf.Max(0.01f, m_movementDistancePerAP);
			if (PlayerStats != null && PlayerStats.MovementAPCostReductionPercent > 0)
				result = (float)(result * 100d / (100 - PlayerStats.MovementAPCostReductionPercent));

			if (m_unitStatusEffects == null)
				return result;

			foreach (StatusEffectInstance effect in m_unitStatusEffects.ActiveEffects) {

				result = effect.Definition.ModifyDistancePerAP(
					effect, result
				);

			}

			return Mathf.Max(0.01f, result);

		}

	}

	public GridSystem GridSystem => m_gridSystem;
	public Vector2Int GridPosition => m_gridPosition;
	public bool IsOnGrid => m_isRegistered && m_gridSystem != null &&
		m_gridSystem.HasActiveGrid && ReferenceEquals(m_registeredGridMap, m_gridSystem.GridMap);
	
	private GridSystem m_gridSystem;
	private GridMap m_registeredGridMap;

	private Vector2Int m_gridPosition;
	private bool m_isRegistered;

	protected override void Init(GridSystem gridSystem) {
		m_gridSystem = gridSystem;
	}

	protected override void OnAwake() {
		
		if (m_unitHealth == null)
			return;

		m_unitHealth.SetOwner(this);
		m_unitHealth.OnHealthDepleted += HandleHealthDepleted;
		m_unitHealth.OnHealthRestored += HandleHealthRestored;

	}

	private void Start() {
		
		if (m_unitHealth != null && !m_unitHealth.HasHealth)
			HandleHealthDepleted();

		TryRegisterGridPosition();

	}

	private void OnDisable() {
		ReleaseGridPosition();
	}

	private void OnDestroy() {
		
		if (ReferenceEquals(m_unitHealth, null))
			return;

		m_unitHealth.OnHealthDepleted -= HandleHealthDepleted;
		m_unitHealth.OnHealthRestored -= HandleHealthRestored;

	}

	private void Update() => SyncGridPosition();

	internal void SyncGridPosition() {

		if (!isActiveAndEnabled || !IsAlive || IsKnockdown)
			return;

		if (!IsOnGrid) {
			TryRegisterGridPosition();
			return;
		}

		if (!m_gridSystem.TryGetGridPosition(transform.position, out Vector2Int newGridPosition))
			return;
		
		if (newGridPosition != m_gridPosition)
			m_gridSystem.TryUnitMovedGridPosition(this, m_gridPosition, newGridPosition);

	}

	internal bool TryRegisterGridPosition() {

		if (!isActiveAndEnabled || !IsAlive || IsKnockdown)
			return false;

		if (IsOnGrid)
			return true;

		m_isRegistered = false;
		m_registeredGridMap = null;

		if (m_gridSystem == null ||
			!m_gridSystem.TryGetGridPosition(transform.position, out Vector2Int position))
			return false;

		GridMap map = m_gridSystem.GridMap;
		if (!m_gridSystem.TryAddUnitAtGridPosition(position, this))
			return false;

		m_gridPosition = position;
		m_registeredGridMap = map;
		m_isRegistered = true;
		return IsOnGrid;

	}

	internal void SetRegisteredGridPosition(Vector2Int position) {
		m_gridPosition = position;
	}

	public void BeginTurn() {
		
		if (!isActiveAndEnabled || !IsAlive || IsKnockdown)
			return;

		if (m_actionPoints != null)
			m_actionPoints.Refill();
	
	}

	private void HandleHealthDepleted() {
		
		if (m_unitHealth == null || m_unitHealth.HasHealth || LifeState == UnitLifeState.Dead)
			return;

		SetLifeState(m_unitFaction == UnitFaction.Player ? 
			UnitLifeState.Knockdown : UnitLifeState.Dead
		);
	
	}

	private void HandleHealthRestored() {
		
		if (IsKnockdown && m_unitHealth.HasHealth)
			SetLifeState(UnitLifeState.Normal);

	}

	public bool FinalizeDeath() {
		
		if (m_unitHealth == null || 
			m_unitHealth.HasHealth || 
			LifeState == UnitLifeState.Dead)
			return false;

		SetLifeState(UnitLifeState.Dead);
		return true;

	}

	private void SetLifeState(UnitLifeState state) {
		
		if (LifeState == state || LifeState == UnitLifeState.Dead)
			return;

		LifeState = state;

		try {
			if (state == UnitLifeState.Dead)
				ReleaseGridPosition();

		} finally {
			OnLifeStateChanged?.Invoke(state);
		
		}

	}

	private void ReleaseGridPosition() {
		
		try {
		
			if (IsOnGrid)
				m_gridSystem.TryRemoveUnitAtGridPosition(m_gridPosition, this);

		} finally {
			m_isRegistered = false;
			m_registeredGridMap = null;

		}

	}

	public void ResetAP() {
		
		if (m_actionPoints != null)
			m_actionPoints.TrySpend(m_actionPoints.Current);
	
	}

}
