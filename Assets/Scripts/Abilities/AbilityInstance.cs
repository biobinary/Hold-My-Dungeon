using System;

public sealed class AbilityInstance {

    public event Action OnCooldownChanged;

    public readonly AbilityDefinition Definition;
    
    public int CooldownRemaining { get; private set; }
    public bool IsReady => CooldownRemaining <= 0;

    public AbilityInstance(AbilityDefinition definition) { 
        Definition = definition;
    }

    public void StartCooldown(int turns) {

        if (turns <= 0)
            return;

        if (CooldownRemaining == turns)
            return;

        CooldownRemaining = turns;
        OnCooldownChanged?.Invoke();
    
    }

    public void TickCooldown() {
        
        if (CooldownRemaining <= 0)
            return;

        CooldownRemaining--;
        OnCooldownChanged?.Invoke();
    
    }

}
