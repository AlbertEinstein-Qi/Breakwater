using UnityEngine;
using Pathfinding;

public class LabGrid : MonoBehaviour
{
    void Start()
    {
        var astar = GetComponent<AstarPath>();
        var grid = astar.data.gridGraph ?? astar.data.AddGraph<GridGraph>();
        grid.center = Vector3.zero;
        grid.SetDimensions(64,64,.5f);
        grid.cutCorners = false;
        grid.collision.heightCheck = false;
        grid.collision.mask = SimpleFSM.Walls;
        grid.collision.diameter = 4;
        grid.collision.height = 1.5f;
        Physics.SyncTransforms();
        astar.Scan();
    }
}

