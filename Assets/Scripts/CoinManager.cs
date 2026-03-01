using UnityEngine;

public class Coin : MonoBehaviour
{
    [Tooltip("Значение монеты, которое будет добавлено игроку при сборе.")]
    public int value = 1; // Сколько монет дает этот объект

    [Tooltip("Аудиоклип, который будет воспроизведен при сборе монеты (необязательно).")]
    public AudioClip collectSound; // Например, звук "ding"

    [SerializeField] AudioSource audioSource; // Компонент AudioSource для воспроизведения звука

    void Awake()
    {
        // Получаем или добавляем AudioSource, если есть звук для сбора
        if (collectSound != null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false; // Не играть звук при создании
            }
            audioSource.clip = collectSound;
        }
    }

    // Этот метод вызывается, когда другой коллайдер входит в триггер этого объекта
    void OnTriggerEnter(Collider other)
    {
        // Проверяем, что объект, вошедший в триггер, является игроком
        // Убедитесь, что ваш объект игрока имеет тег "Player"
        if (other.CompareTag("Car"))
        {
            // Увеличиваем счетчик монет через UIManager
            if (UIManager.Instance != null)
            {
                UIManager.Instance.AddCollectedCoin(1);
            }
            else
            {
                Debug.LogWarning("Coin: UIManager.Instance не найден! Монеты не будут добавлены.");
            }


            // Воспроизводим звук сбора, если он назначен
            if (audioSource != null && collectSound != null)
            {
                audioSource.PlayOneShot(collectSound); // PlayOneShot позволяет воспроизводить звук без остановки текущего
            }

            // Уничтожаем объект монеты после сбора
            // Если есть звук, можно уничтожить с задержкой, чтобы звук успел проиграться
            if (audioSource != null && collectSound != null)
            {
                // Отключаем рендерер и коллайдер, чтобы монета исчезла, но звук мог доиграть
                if (GetComponent<Renderer>() != null) GetComponent<Renderer>().enabled = false;
                if (GetComponent<Collider>() != null) GetComponent<Collider>().enabled = false;
                Destroy(gameObject, collectSound.length);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
