using UnityEngine;

public class PanelAnimator : MonoBehaviour
{
    [Header("Mesafe Ayarları")]
    public Vector2 closedPosition; // Kapalı durumdaki RectTransform pozisyonu
    public Vector2 openPosition;   // Açık durumdaki RectTransform pozisyonu
    public float speed = 10f;

    private RectTransform rectTransform;
    private bool isOpen = false;
    private Vector2 targetPosition;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        targetPosition = closedPosition; // Başlangıçta kapalı
    }

    private void Update()
    {
        // Paneli hedeflenen pozisyona pürüzsüzce kaydır
        rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPosition, Time.deltaTime * speed);
    }

    // Butona tıklandığında çalışacak fonksiyon
    public void TogglePanel()
    {
        isOpen = !isOpen;
        targetPosition = isOpen ? openPosition : closedPosition;
    }
}