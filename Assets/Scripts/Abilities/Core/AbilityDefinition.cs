using NUnit.Framework;
using UnityEngine;

public abstract class AbilityDefinition : ScriptableObject {

    [Header("General")]
    [SerializeField] private string m_abilityID;
    [SerializeField] private Sprite m_abilityIcon;
    [SerializeField] private AbilityTargetingStrategy m_abilityStrategy;

    [Header("Rules")]
    [SerializeField] private AbilityTargetRules m_targetRules = new();

    [Header("Ability Configurations")]
    [SerializeField, Min(1)] private int m_APCost = 1;
    [SerializeField] private float m_range = 1.0f;
    [SerializeField, Min(0)] private float m_impactRadius = 0.0f;
    [SerializeField, Min(0)] private int m_cooldown = 0;
    [SerializeField] private AbilityAnimationData m_animationData;

	[Header("VFX Configuration")]
	[SerializeField] private AbilityVFXProfile m_vfxProfile;


	public string AbilityID => m_abilityID;
    public Sprite Icon => m_abilityIcon;
    public AbilityTargetingStrategy TargetingStrategy => m_abilityStrategy;
    public AbilityTargetRules TargetRules => m_targetRules;
    public int APCost => m_APCost;
    public float Range => m_range;
    public float ImpactRadius => m_impactRadius;
    public int Cooldown => Mathf.Max(0, m_cooldown);
    public AbilityAnimationData AnimationData => m_animationData;
	public AbilityVFXProfile VFXProfile => m_vfxProfile;

	public abstract IUnitAction CreateAction(
        Unit caster,
        AbilityTarget target,
		AbilityVFXController abilityVFXController = null
	);

}
