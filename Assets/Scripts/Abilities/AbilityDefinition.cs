using UnityEngine;

public abstract class AbilityDefinition : ScriptableObject {

    [SerializeField] private string m_abilityID;
    [SerializeField] private Sprite m_abilityIcon;
    [SerializeField] private AbilityTargetingStrategy m_abilityStrategy;

    [Header("Action Point Costs")]
    [SerializeField, Min(1)] private int m_APCost = 1;

    public string AbilityID => m_abilityID;
    public Sprite Icon => m_abilityIcon;
    public AbilityTargetingStrategy TargetingStrategy => m_abilityStrategy;
    public int APCost => m_APCost;

    public abstract IUnitAction CreateAction(
        Unit caster,
        AbilityTarget target
    );

}
