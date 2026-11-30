using System;
using UnityEngine;

public enum AbilityTargetSelection {
	Legacy,
	SingleUnit,
	Self,
	SingleWorldTarget,
	MultiWorldTarget,
	SingleGroundArea,
	MultiGroundArea,
	SingleGridCell,
	SelfArea
}

public enum AbilityTargetRelation {
	Enemy,
	Ally,
	Any
}

public enum AbilityTargetRangeMode {
	Adjacent,
	GridDistance,
	WorldDistance
}

[Serializable]
public sealed class AbilityTargetRules {

	[SerializeField] private AbilityTargetSelection m_selection = AbilityTargetSelection.Legacy;
	[SerializeField] private AbilityTargetRelation m_relation = AbilityTargetRelation.Enemy;
	[SerializeField] private bool m_requireKnockdown;
	[SerializeField] private AbilityTargetRangeMode m_rangeMode = AbilityTargetRangeMode.Adjacent;
	[SerializeField, Min(1)] private int m_targetCount = 1;
	[SerializeField] private bool m_requireLineOfSight = true;
	[SerializeField] private LayerMask m_obstacleLayers = ~0;
	[SerializeField] private LayerMask m_targetLayers = ~0;
	[SerializeField] private bool m_requireEmptyCell;
	[SerializeField] private bool m_requireWalkableCell;

	public bool IsConfigured => m_selection != AbilityTargetSelection.Legacy;
	public AbilityTargetSelection Selection => m_selection;
	public AbilityTargetRelation Relation => m_relation;
	public bool RequireKnockdown => m_requireKnockdown;
	public AbilityTargetRangeMode RangeMode => m_rangeMode;
	public int TargetCount => m_targetCount;
	public bool RequireLineOfSight => m_requireLineOfSight;
	public LayerMask ObstacleLayers => m_obstacleLayers;
	public LayerMask TargetLayers => m_targetLayers;
	public bool RequireEmptyCell => m_requireEmptyCell;
	public bool RequireWalkableCell => m_requireWalkableCell;

}
