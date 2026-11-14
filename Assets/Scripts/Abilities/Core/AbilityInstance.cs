using System;

public sealed class AbilityInstance {

    public event Action OnCooldownChanged;

    public readonly AbilityDefinition Definition;
    
    public int CooldownRemaining { get; private set; }
    public bool IsReady => CooldownRemaining <= 0;
    private bool m_startedThisTurn;

    public AbilityInstance(AbilityDefinition definition) { 
        Definition = definition;
    }

    public void StartCooldown(int turns) {

        if (turns <= 0)
            return;

        if (CooldownRemaining == turns)
            return;

        CooldownRemaining = turns;
        m_startedThisTurn = true;
        OnCooldownChanged?.Invoke();
    
    }

    public void TickCooldown() {
        
        if (CooldownRemaining <= 0)
            return;

        if (m_startedThisTurn) {
            m_startedThisTurn = false;
            return;
        }

        CooldownRemaining--;
        OnCooldownChanged?.Invoke();
    
    }

    public void ResetCooldown() {

        m_startedThisTurn = false;

        if (CooldownRemaining == 0)
            return;

        CooldownRemaining = 0;
        OnCooldownChanged?.Invoke();

    }

}
