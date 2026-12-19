using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-50)]
public class CameraController : MonoBehaviour
{
    public static bool WasLeftDragged { get; private set; }

    [Header("Hareket ve Sürükleme")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float dragThresholdPixels = 6f;
    [SerializeField] private Vector2 minBounds = new Vector2(-12f, -8f);
    [SerializeField] private Vector2 maxBounds = new Vector2(12f, 8f);

    [Header("Zoom Ayarları")]
    [SerializeField] private float zoomSpeed = 4.5f;
    [SerializeField] private float minZoom = 2.0f;
    [SerializeField] private float maxZoom = 11.0f;

    private Camera cam;
    private bool leftTracking = false;
    private Vector3 leftDownScreenPos;
    private Vector3 dragOriginWorld;

    private bool rightDragging = false;
    private Vector3 rightDragOriginWorld;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Update()
    {
        if (ConquerorOfDimension.UI.SettlementInteriorViewUI.IsOpen ||
            ConquerorOfDimension.UI.CampaignRoutePlannerUI.IsOpen) return;

        HandleLeftMouseDrag();
        HandleRightMouseDrag();
        HandleKeyboardMovement();
        HandleZoom();
        ClampPosition();
    }

    private void HandleLeftMouseDrag()
    {
        if (cam == null) return;

        if (Input.GetMouseButtonDown(0))
        {
            WasLeftDragged = false;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                leftTracking = false;
                return;
            }
            leftTracking = true;
            leftDownScreenPos = Input.mousePosition;
            dragOriginWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.GetMouseButton(0) && leftTracking)
        {
            if (!WasLeftDragged && (Input.mousePosition - leftDownScreenPos).magnitude > dragThresholdPixels)
            {
                WasLeftDragged = true;
                dragOriginWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            }

            if (WasLeftDragged)
            {
                Vector3 currentWorld = cam.ScreenToWorldPoint(Input.mousePosition);
                Vector3 delta = dragOriginWorld - currentWorld;
                delta.z = 0f;
                transform.position += delta;
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            leftTracking = false;
        }
    }

    private void HandleRightMouseDrag()
    {
        if (cam == null) return;

        if (Input.GetMouseButtonDown(1))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            rightDragging = true;
            rightDragOriginWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.GetMouseButton(1) && rightDragging)
        {
            Vector3 currentWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector3 delta = rightDragOriginWorld - currentWorld;
            delta.z = 0f;
            transform.position += delta;
        }

        if (Input.GetMouseButtonUp(1))
        {
            rightDragging = false;
        }
    }

    private void HandleKeyboardMovement()
    {
        if (ConquerorOfDimension.UI.InGameChatManager.IsTyping) return;
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        if (Mathf.Approximately(x, 0f) && Mathf.Approximately(y, 0f)) return;

        Vector3 moveDirection = new Vector3(x, y, 0f).normalized;
        transform.position += moveDirection * moveSpeed * Time.deltaTime;
    }

    private void HandleZoom()
    {
        if (cam == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            cam.orthographicSize -= scroll * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
    }

    private void ClampPosition()
    {
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, minBounds.x, maxBounds.x);
        p.y = Mathf.Clamp(p.y, minBounds.y, maxBounds.y);
        transform.position = p;
    }
}
