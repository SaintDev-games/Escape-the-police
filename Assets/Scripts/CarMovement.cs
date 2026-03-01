using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarAI : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 12f;
    public float rotationSpeed = 8f;
    
    [Header("Current Target (Auto-filled)")]
    public WaypointNode currentTarget;
    
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        // Настройка физики, чтобы машина не тупила
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.None; // Для оптимизации WebGL
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

        // Если ты не назначил точку вручную, ищем ближайшую ОДИН раз при старте
        if (currentTarget == null)
        {
            FindClosestWaypoint();
        }
    }

    void FindClosestWaypoint()
    {
        WaypointNode[] allNodes = FindObjectsOfType<WaypointNode>();
        float minDistance = Mathf.Infinity;
        WaypointNode closest = null;

        foreach (WaypointNode node in allNodes)
        {
            float dist = Vector3.Distance(transform.position, node.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closest = node;
            }
        }
        currentTarget = closest;
    }

    void FixedUpdate()
    {
        if (currentTarget == null) return;

        // 1. Считаем направление
        Vector3 direction = currentTarget.transform.position - rb.position;
        direction.y = 0; // Чтобы машина не пыталась взлететь, если точка чуть выше

        // 2. Двигаем через MovePosition (это физически корректно)
        Vector3 moveStep = Vector3.MoveTowards(rb.position, currentTarget.transform.position, speed * Time.fixedDeltaTime);
        rb.MovePosition(moveStep);

        // 3. Плавный разворот
        if (direction.sqrMagnitude > 0.1f)
        {
            Quaternion lookRot = Quaternion.LookRotation(direction);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, lookRot, rotationSpeed * Time.fixedDeltaTime));
        }

        // 4. Проверка дистанции до точки (если доехали - берем следующую)
        if (direction.sqrMagnitude < 2.0f) 
        {
            currentTarget = currentTarget.GetNextWaypoint();
        }
    }
}