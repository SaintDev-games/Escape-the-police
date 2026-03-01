using UnityEngine;

public class PlayerTransformFollower : MonoBehaviour
{
    public Transform playerCar;

    void Start()
    {
        // Set VSync count to 0 (Don't Sync) to disable vertical synchronization
        QualitySettings.vSyncCount = 0;

        // Set the target frame rate to a high number (e.g., 300 FPS)
        // Set to -1 to use the system's maximum refresh rate
        Application.targetFrameRate = -1;
    }

    void LateUpdate()
    {
        if (playerCar != null)
        {
            transform.position = playerCar.position;
            transform.rotation = playerCar.rotation;
        }
    }
}
