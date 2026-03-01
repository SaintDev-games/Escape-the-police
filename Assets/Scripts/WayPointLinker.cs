using UnityEngine;

public class EditorLinker : MonoBehaviour
{
    public float connectDistance = 50f;

    [ContextMenu("Connect All Nodes")]
    public void ConnectNodes()
    {
        WaypointNode[] nodes = GetComponentsInChildren<WaypointNode>();
        foreach (var node in nodes)
        {
            node.branches.Clear();
            foreach (var other in nodes)
            {
                if (node == other) continue;
                float dist = Vector3.Distance(node.transform.position, other.transform.position);
                
                // Если точка в радиусе и между ними нет зданий (нужны коллайдеры на домах!)
                if (dist < connectDistance && !Physics.Linecast(node.transform.position + Vector3.up, other.transform.position + Vector3.up))
                {
                    node.branches.Add(other);
                }
            }
        }
    }
}