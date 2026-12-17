using System.Collections.Generic;
using UnityEngine;

namespace Towerslop.Map
{
    /// <summary>Bidirectional link between two nodes on different levels (a ramp).</summary>
    public sealed class LevelLink
    {
        public readonly PathNode A;
        public readonly PathNode B;

        public LevelLink(PathNode a, PathNode b)
        {
            A = a;
            B = b;
        }
    }
}
