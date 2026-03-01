using UnityEngine;
using System.Collections.Generic;

public class WaypointNode : MonoBehaviour
{
    public List<WaypointNode> branches = new List<WaypointNode>(); 

    public WaypointNode GetNextWaypoint()
    {
        if (branches.Count == 0) return null;
        return branches[Random.Range(0, branches.Count)];
    }

    // Рисуем линии дорог в редакторе
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        foreach (var branch in branches)
        {
            if (branch != null) Gizmos.DrawLine(transform.position, branch.transform.position);
        }
    }
}