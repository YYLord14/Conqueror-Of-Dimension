using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    [Header("Kamera Ayarları")]
    [Tooltip("Tıklandığında aktif olacak kamerayı buraya sürükleyin.")]
    public GameObject targetCamera;

    [Tooltip("Eğer aktif olan diğer kameraların kapanmasını istiyorsanız true yapın.")]
    public bool disableOtherCameras = false;

    private void OnMouseDown()
    {
        if (targetCamera == null)
        {
            Debug.LogWarning("Hedef kamera Inspector üzerinden atanmadı!", this);
            return;
        }

        if (disableOtherCameras)
        {
            Camera[] allCameras = Camera.allCameras;
            foreach (Camera cam in allCameras)
            {
                cam.gameObject.SetActive(false);
            }
        }

        targetCamera.SetActive(true);
    }
}