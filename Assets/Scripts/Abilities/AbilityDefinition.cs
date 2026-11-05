using UnityEngine;

public abstract class AbilityDefinition : ScriptableObject {

    [SerializeField] private string m_abilityID;
    [SerializeField] private Sprite m_abilityIcon;
    [SerializeField] private AbilityTargetingStrategy m_abilityStrategy;

    [Header("Ability Configurations")]
    [SerializeField, Min(1)] private int m_APCost = 1;
    [SerializeField] private float m_range = 1.0f;

    public string AbilityID => m_abilityID;
    public Sprite Icon => m_abilityIcon;
    public AbilityTargetingStrategy TargetingStrategy => m_abilityStrategy;
    public int APCost => m_APCost;
    public float Range => m_range;

    public abstract IUnitAction CreateAction(
        Unit caster,
        AbilityTarget target
    );

}
