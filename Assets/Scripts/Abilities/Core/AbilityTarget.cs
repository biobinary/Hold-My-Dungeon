using System.Collections.Generic;
using UnityEngine;

public struct AbilityTarget {

    public Unit Caster;
    public Unit TargetUnit;
    public IReadOnlyList<WorldTarget> Targets;
    public IReadOnlyList<Vector3> GroundPoints;
    public GridObject GridCell;

}
