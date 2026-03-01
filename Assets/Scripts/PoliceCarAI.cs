using UnityEngine;

public class PoliceCarAI : MonoBehaviour
{
    public bool isActive = true; 
    
    [Header("Настройки игрока")]
    public Transform player; 
    public Vector3 centerOfMass; 

    [Header("Настройки дистанции")]
    public float chaseDistance = 25f; 
    public float stopDistance = 3f;   
    public float separationDistance = 4f; // Дистанция между копами (метр + запас на кузов)
    public float separationForce = 15f;    // Насколько резко они отскакивают

    [Header("Настройки скорости")]
    public float baseSpeed = 15f;     
    public float maxSpeed = 50f;      
    public float turnSpeed = 12f;     
    public float smoothTime = 0.3f;   

    [Header("Настройки бездействия и Game Over")]
    public float idleTimeToGameOver = 3f; 

    private float currentSpeed; 
    private float idleTime;     
    private Rigidbody rb; 
    private Vector3 velocitySmooth = Vector3.zero; 
    private static int policeLayer = -1; // Для оптимизации поиска слоя

    // Сброс состояния ИИ при ревайве
    public void ResetAI()
    {
        idleTime = 0f;
        currentSpeed = baseSpeed;
        // Сброс линейной скорости чтобы копы не толкнули игрока при спавне
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void Start()
    {
        currentSpeed = baseSpeed; 
        rb = GetComponent<Rigidbody>(); 
        
        if (rb == null)
        {
            enabled = false;
            return;
        }

        rb.centerOfMass = centerOfMass; 
        // Запрещаем наклон машины по X и Z, чтобы они не взлетали друг на друга
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        
        if (policeLayer == -1) policeLayer = LayerMask.NameToLayer("Police");
    }

    void FixedUpdate()
    {
        // Оптимизация: Прямая проверка синглтона
        if (UIManager.Instance != null && UIManager.Instance.IsGameOver)
        {
            rb.linearVelocity = Vector3.SmoothDamp(rb.linearVelocity, Vector3.zero, ref velocitySmooth, smoothTime);
            return; 
        }

        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        float targetSpeed; 

        // 1. ЛОГИКА РАССТОЯНИЯ МЕЖДУ МАШИНАМИ (Separation)
        ApplySeparation();

        if (distanceToPlayer <= stopDistance)
        {
            targetSpeed = 0f;
            idleTime += Time.fixedDeltaTime; 

            if (currentSpeed <= 0.1f && idleTime >= idleTimeToGameOver)
            {
                UIManager.Instance?.ShowLoseScreen();
            }
            rb.linearVelocity = Vector3.SmoothDamp(rb.linearVelocity, Vector3.zero, ref velocitySmooth, smoothTime);
        }
        else 
        {
            idleTime = 0f;    
            Vector3 desiredDirection = (player.position - transform.position).normalized;
            targetSpeed = baseSpeed; 

            if (desiredDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection); 
                rb.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));
            }

            Vector3 desiredVelocity = transform.forward * currentSpeed; 
            rb.linearVelocity = Vector3.SmoothDamp(rb.linearVelocity, desiredVelocity, ref velocitySmooth, smoothTime);
        }

        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.fixedDeltaTime * 2f); 
    }

    private void ApplySeparation()
    {
        // Оптимизированный поиск копов вокруг через OverlapSphere
        // 1 << policeLayer - это битовая маска для скорости
        Collider[] nearbyPolice = Physics.OverlapSphere(transform.position, separationDistance, 1 << policeLayer);

        foreach (var other in nearbyPolice)
        {
            if (other.gameObject != gameObject)
            {
                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0; // Работаем только в горизонтальной плоскости
                
                // Расталкиваем машины в разные стороны
                float magnitude = diff.magnitude;
                if (magnitude < 0.1f) continue; // Защита от деления на ноль

                // Прикладываем силу отталкивания
                rb.AddForce(diff.normalized * (separationForce / magnitude), ForceMode.Acceleration);
            }
        }
    }
}