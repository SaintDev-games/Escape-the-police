using UnityEngine;
using UnityEngine.EventSystems; // Необходимо для PointerEventData (хотя напрямую не используется в этих методах)

// Этот скрипт будет прикреплен к GameObject в сцене.
// Он служит мостом между EventTrigger на UI-кнопках и статическим MobileInput.
public class MobileInputManager : MonoBehaviour
{
    // Методы, которые будут вызываться EventTrigger'ами на UI-кнопках.
    // Они обновляют статические переменные в MobileInput.

    public void OnForwardButtonDown()
    {
        MobileInput.PressVertical(1f); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВПЕРЕД нажата."); // Раскомментируйте для отладки
    }

    public void OnForwardButtonUp()
    {
        MobileInput.ReleaseVertical(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВПЕРЕД отпущена."); // Раскомментируйте для отладки
    }

    public void OnBackButtonDown()
    {
        MobileInput.PressVertical(-1f); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка НАЗАД нажата."); // Раскомментируйте для отладки
    }

    public void OnBackButtonUp()
    {
        MobileInput.ReleaseVertical(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка НАЗАД отпущена."); // Раскомментируйте для отладки
    }

    public void OnLeftButtonDown()
    {
        MobileInput.PressHorizontal(-1f); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВЛЕВО нажата."); // Раскомментируйте для отладки
    }

    public void OnLeftButtonUp()
    {
        MobileInput.ReleaseHorizontal(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВЛЕВО отпущена."); // Раскомментируйте для отладки
    }

    public void OnRightButtonDown()
    {
        MobileInput.PressHorizontal(1f); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВПРАВО нажата."); // Раскомментируйте для отладки
    }

    public void OnRightButtonUp()
    {
        MobileInput.ReleaseHorizontal(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ВПРАВО отпущена."); // Раскомментируйте для отладки
    }

    public void OnBrakeButtonDown()
    {
        MobileInput.PressBrake(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ТОРМОЗ нажата."); // Раскомментируйте для отладки
    }

    public void OnBrakeButtonUp()
    {
        MobileInput.ReleaseBrake(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка ТОРМОЗ отпущена."); // Раскомментируйте для отладки
    }

    public void OnHandBrakeButtonDown()
    {
        MobileInput.PressHandBrake(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка РУЧНОЙ ТОРМОЗ нажата."); // Раскомментируйте для отладки
    }

    public void OnHandBrakeButtonUp()
    {
        MobileInput.ReleaseHandBrake(); // Используем MobileInput
        // Debug.Log("MobileInputManager: Кнопка РУЧНОЙ ТОРМОЗ отпущена."); // Раскомментируйте для отладки
    }
}
