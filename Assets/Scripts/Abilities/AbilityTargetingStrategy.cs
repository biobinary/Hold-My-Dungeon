using UnityEngine;

public abstract class AbilityTargetingStrategy : ScriptableObject {

    public abstract IAbilityTargetingSession CreateSession(
        Unit caster,
        TargetingPreviewPresenter previewPresenter,
        AbilityDefinition abilityDefinition
    );

}
