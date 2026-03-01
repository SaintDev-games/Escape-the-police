using UnityEngine;
using System.Collections;

public class PoliceSpawner : MonoBehaviour
{
    [Header("Префабы")]
    public GameObject[] carPrefabs;
    public GameObject[] truckPrefabs;

    [Header("Ссылки")]
    public Transform playerTransform;

    [Header("Настройки спавна")]
    public float spawnRadius = 35f;
    public float minSpawnRadius = 15f; // Чтобы не спавнить прямо перед носом
    public float spawnInterval = 7f;
    
    [Header("Оптимизация")]
    [Tooltip("Слой зданий. Создай слой 'Buildings' и назначь его домам!")]
    public LayerMask obstacleMask; 

    private bool isCarTurn = true;

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Car");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (playerTransform != null)
            StartCoroutine(SpawnRoutine());
    }

    IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnNextUnit();
        }
    }

    void SpawnNextUnit()
    {
        GameObject[] prefabsToUse = isCarTurn ? carPrefabs : truckPrefabs;
        isCarTurn = !isCarTurn;

        if (prefabsToUse == null || prefabsToUse.Length == 0) return;

        GameObject prefab = prefabsToUse[Random.Range(0, prefabsToUse.Length)];
        
        Vector3 spawnPosition;
        if (TryGetValidSpawnPoint(out spawnPosition))
        {
            GameObject unit = Instantiate(prefab, spawnPosition, Quaternion.identity);
            
            // Передаем игрока в ИИ полиции
            PoliceCarAI ai = unit.GetComponent<PoliceCarAI>();
            if (ai != null) ai.player = playerTransform;
        }
    }

    bool TryGetValidSpawnPoint(out Vector3 result)
    {
        result = Vector3.zero;

        // Делаем 10 попыток найти пустое место
        for (int i = 0; i < 10; i++)
        {
            // Берем рандомную точку в кольце вокруг игрока
            Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minSpawnRadius, spawnRadius);
            Vector3 randomPos = new Vector3(randomCircle.x, 0, randomCircle.y) + playerTransform.position;

            // 1. Находим точную высоту Plane (земли)
            RaycastHit hit;
            if (Physics.Raycast(randomPos + Vector3.up * 50f, Vector3.down, out hit, 100f))
            {
                Vector3 checkPos = hit.point + Vector3.up * 1.5f; // Точка проверки чуть выше земли

                // 2. ПРОВЕРКА: Нет ли тут здания?
                // Используем OverlapBox, имитирующий размер машины (примерно 2x2x4 метра)
                // obstacleMask заставит игнорировать Plane и видеть только здания
                Collider[] obstacles = Physics.OverlapBox(checkPos, new Vector3(2f, 1f, 3f), Quaternion.identity, obstacleMask);

                if (obstacles.Length == 0)
                {
                    result = hit.point + Vector3.up * 0.2f;
                    return true;
                }
            }
        }
        return false; // Не нашли места за 10 попыток
    }
}