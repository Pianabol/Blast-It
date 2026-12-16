
using System.Collections.Generic;

public interface ISpecialItemBehavior
{
    void CollectTargets(
        Cell origin,
        HashSet<Cell> targets
    );
}
