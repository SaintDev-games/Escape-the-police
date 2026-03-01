using UnityEngine;

public class CoinManager : MonoBehaviour
{
    public float rotationSpeed = 100f;
    private Transform[] coinTransforms;

    void Start()
    {
        // Находим все объекты с тегом "Coin" на сцене
        GameObject[] coins = GameObject.FindGameObjectsWithTag("Coin");
        coinTransforms = new Transform[coins.Length];

        for (int i = 0; i < coins.Length; i++)
        {
            coinTransforms[i] = coins[i].transform;
        }
    }

    void Update()
    {
        // Рассчитываем поворот один раз за кадр
        float rotationAmount = rotationSpeed * Time.deltaTime;
        Quaternion rotation = Quaternion.Euler(0, rotationAmount, 0);

        // Поворачиваем все монеты за один цикл
        for (int i = 0; i < coinTransforms.Length; i++)
        {
            if (coinTransforms[i] != null && coinTransforms[i].gameObject.activeSelf)
            {
                coinTransforms[i].rotation *= rotation;
            }
        }
    }
}