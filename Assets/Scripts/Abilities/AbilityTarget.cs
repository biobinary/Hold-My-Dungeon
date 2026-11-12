using System.Collections.Generic;

public struct AbilityTarget {

    public Unit Caster;
    public IReadOnlyList<WorldTarget> Targets;
    public GridObject GridCell;

}
