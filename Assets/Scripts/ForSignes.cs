using UnityEngine;

public class SmoothSign : MonoBehaviour
{
    private Rigidbody rb;
    private Collider col;
    private bool isBroken = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    void OnTriggerEnter(Collider other)
    {
        // Проверяем, что это машина
        if (!isBroken && (other.CompareTag("Car") || other.CompareTag("Police")))
        {
            isBroken = true;

            // 1. Делаем объект физическим
            rb.isKinematic = false;
            
            // 2. Возвращаем коллайдер в режим твердого тела, чтобы он не провалился сквозь пол
            col.isTrigger = false;

            // 3. Берем скорость машины и передаем её знаку
            // Если у машины есть Rigidbody, берем его скорость
            Rigidbody carRb = other.GetComponent<Rigidbody>();
            if (carRb != null)
            {
                rb.linearVelocity = carRb.linearVelocity * 1.2f; // Знак полетит чуть быстрее машины
            }

            Destroy(gameObject, 5f);
        }
    }
}