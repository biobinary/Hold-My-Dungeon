using UnityEngine;
using Sisus.Init;

public abstract class AbilityTargetingStrategy : ScriptableObject {

    public abstract IAbilityTargetingSession CreateSession(
        Unit caster,
        ActionExecutor actionExecutor,
        CombatManager combatManager,
        TargetingPreviewPresenter previewPresenter,
        AbilityDefinition abilityDefinition
    );

}
