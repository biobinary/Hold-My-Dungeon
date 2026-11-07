using UnityEngine;
using Sisus.Init;

public class Unit : MonoBehaviour<GridSystem> {

	[Header("Dependencies")]
	[SerializeField] private UnitMotor m_unitMotor;
	[SerializeField] private UnitAbilitySet m_unitAbilitySet;
	[SerializeField] private ActionPoints m_actionPoints;
	[SerializeField] private UnitAbilityAnimator m_unitAbilityAnimator;
	[SerializeField] private UnitHealth m_unitHealth;
	[SerializeField] private UnitHurtbox m_unitHurtbox;

	[Header("Unit Settings")]
	[SerializeField] private UnitFaction m_unitFaction;
	[SerializeField] private Transform m_projectileOrigin;

	[Min(0.01f)][Tooltip("Grid distance covered by one AP. Each move rounds its total AP cost up.")]
	[SerializeField] private float m_movementDistancePerAP = 1.0f;

	public UnitMotor UnitMotor => m_unitMotor;
	public UnitAbilitySet UnitAbilitySet => m_unitAbilitySet;
	public ActionPoints ActionPoints => m_actionPoints;
	public UnitAbilityAnimator UnitAbilityAnimator => m_unitAbilityAnimator;
	public UnitHealth UnitHealth => m_unitHealth;

	public bool IsAlive => m_unitHealth != null && m_unitHealth.IsAlive;
	public bool IsKnockdown { get; private set; }
	public UnitFaction UnitFaction => m_unitFaction;
	public Transform ProjectileOrigin => m_projectileOrigin;
	public float MovementDistancePerAP => Mathf.Max(0.01f, m_movementDistancePerAP);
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

	private void Start() {
		TryRegisterGridPosition();
	}

	private void OnDisable() {
		ReleaseGridPosition();
	}

	private void Update() {

		if (!IsAlive || IsKnockdown)
			return;

		if (!IsOnGrid) {
			m_isRegistered = false;
			m_registeredGridMap = null;
			TryRegisterGridPosition();
			return;
		}

		if (!m_gridSystem.TryGetGridPosition(transform.position, out Vector2Int newGridPosition))
			return;
		
		if (newGridPosition != m_gridPosition &&
			m_gridSystem.TryUnitMovedGridPosition(this, m_gridPosition, newGridPosition)) {
			m_gridPosition = newGridPosition;
		}

	}

	private void TryRegisterGridPosition() {

		if (!IsAlive || IsKnockdown || m_isRegistered ||
			m_gridSystem == null || !m_gridSystem.HasActiveGrid)
			return;

		if (!m_gridSystem.TryGetGridPosition(transform.position, out Vector2Int position))
			return;

		if (m_gridSystem.TryAddUnitAtGridPosition(position, this)) {
			m_gridPosition = position;
			m_registeredGridMap = m_gridSystem.GridMap;
			m_isRegistered = true;
		}

	}

	public void BeginTurn() {
		
		if (!isActiveAndEnabled || !IsAlive || IsKnockdown)
			return;

		if (m_actionPoints != null)
			m_actionPoints.Refill();
	
	}

	public void SetSuspendGameplay() {

		if (UnitFaction != UnitFaction.Player) {
			ReleaseGridPosition();
			m_unitHurtbox.SetEnabled(false);
			return;
		}

		IsKnockdown = true;
	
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
