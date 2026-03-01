using UnityEngine;

public class CameraFollow : MonoBehaviour
{
	[Header("Цель и Смещение")]
	[Tooltip("Целевой Transform (родительский объект выбранной машины)")]
	public Transform target;
    [Tooltip("Плавность следования. 0.15f - 0.2f для аркады.")]
    public float smoothSpeed = 0.15f; 
    [Tooltip("Положение камеры относительно центра машины (Y - вверх, Z - назад).")]
    public Vector3 locationOffset = new Vector3(0, 3.5f, -8f);
    [Tooltip("Базовый угол наклона камеры (X - наклон вниз).")]
    public Vector3 rotationOffset = new Vector3(18f, 0, 0); 

    [Header("Наклон в поворотах")]
    [Tooltip("Сила наклона камеры в сторону поворота (эффект 'Roll').")]
    [Range(0f, 10f)]
    public float tiltIntensity = 3f;
    [Tooltip("Скорость, с которой камера реагирует на поворот.")]
    public float tiltSmoothness = 5f;

    private Camera cam;
    private float currentTilt = 0f;

    private void Start()
    {
        // Инициализация компонента на этом же объекте.
        cam = GetComponent<Camera>(); 
    } 

    void FixedUpdate()
    {
        if (target == null) return;

        // --- 1. ПОЛОЖЕНИЕ (ИСПРАВЛЕНИЕ АНТИ-ПАДЕНИЕ) ---
        
        // Получаем только горизонтальное вращение машины (по оси Y)
        Quaternion horizontalRotation = Quaternion.Euler(0, target.rotation.eulerAngles.y, 0); 
        
        // Используем ТОЛЬКО горизонтальное вращение для расчета желаемой позиции.
        // Это гарантирует, что смещение (locationOffset) всегда будет направлено
        // НАЗАД и ВВЕРХ, игнорируя крен и тангаж (переворот) машины.
        Vector3 desiredPosition = target.position + horizontalRotation * locationOffset;
        
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
        transform.position = smoothedPosition;
        
        // --- 2. ВРАЩЕНИЕ (АНТИ-КУВЫРОК + Аркадный наклон) ---
        
        // АНТИ-КУВЫРОК: Для вращения мы также используем только горизонтальный поворот машины
        Quaternion carRotationY = horizontalRotation; // Используем уже вычисленный Quaternion
        
        // АРКАДНЫЙ НАКЛОН (Roll)
        float targetTilt = Input.GetAxis("Horizontal") * -tiltIntensity; 
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Time.deltaTime * tiltSmoothness);
        
        // Применяем горизонтальное вращение, базовое смещение и динамический наклон
        Quaternion desiredrotation = carRotationY * Quaternion.Euler(rotationOffset.x, rotationOffset.y, rotationOffset.z + currentTilt); 

        Quaternion smoothedrotation = Quaternion.Lerp(transform.rotation, desiredrotation, smoothSpeed);
        transform.rotation = smoothedrotation;
    }
}