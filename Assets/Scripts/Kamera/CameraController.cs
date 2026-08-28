using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Hareket Ayarları")]
    [SerializeField] private float moveSpeed = 15f;
    [SerializeField] private float edgeScrollSensitivity = 10f; // Ekran kenarı kaydırma hızı
    [SerializeField] private bool useEdgeScrolling = false; // İsteğe bağlı ekran kenarı hareketi

    [Header("Zoom Ayarları")]
    [SerializeField] private float zoomSpeed = 5f;
    [SerializeField] private float minZoom = 3f;
    [SerializeField] private float maxZoom = 20f;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        HandleMovement();
        HandleZoom();
    }

    private void HandleMovement()
    {
        float x = Input.GetAxisRaw("Horizontal"); // A-D veya Sol-Sağ ok tuşları
        float y = Input.GetAxisRaw("Vertical");   // W-S veya Yukarı-Aşağı ok tuşları

        Vector3 moveDirection = new Vector3(x, y, 0f).normalized;

        // Ekran kenarından kaydırma (Edge Scroll) mantığı
        if (useEdgeScrolling)
        {
            if (Input.mousePosition.x >= Screen.width - edgeScrollSensitivity) moveDirection.x = 1f;
            if (Input.mousePosition.x <= edgeScrollSensitivity) moveDirection.x = -1f;
            if (Input.mousePosition.y >= Screen.height - edgeScrollSensitivity) moveDirection.y = 1f;
            if (Input.mousePosition.y <= edgeScrollSensitivity) moveDirection.y = -1f;
        }

        transform.position += moveDirection * moveSpeed * Time.deltaTime;
    }

    private void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        
        if (scroll != 0f)
        {
            cam.orthographicSize -= scroll * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
    }
}