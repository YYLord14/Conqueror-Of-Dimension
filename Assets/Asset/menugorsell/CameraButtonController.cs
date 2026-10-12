using UnityEngine;
using TMPro; // Eğer TextMeshPro kullanıyorsan gereklidir

public class CameraButtonController : MonoBehaviour
{
    [Header("Kamera Ayarları")]
    [Tooltip("Bu görsele/butona tıklandığında aktif edilecek kamera")]
    public GameObject targetCamera;

    [Tooltip("Tıklandığında sahnedeki diğer TÜM kameraları otomatik kapatsın mı?")]
    public bool disableAllOtherCameras = true;

    [Tooltip("Manuel kapatmak istediğiniz özel kameralar (disableAllOtherCameras kapalıysa kullanılır)")]
    public GameObject[] camerasToDisable;

    [Header("UI / Canvas Görünürlük Ayarları")]
    [Tooltip("Tıklandığında aktif edilecek/görünür yapılacak Canvas veya UI Paneli")]
    public GameObject targetUI;

    [Tooltip("İşaretlenirse, tıklandığında belirlenen tüm UI panellerini gizler")]
    public bool hideAllUI = false;

    [Tooltip("hideAllUI kutucuğu işaretliyken gizlenecek Canvas/UI Panelleri listesi")]
    public GameObject[] uiPanelsToHide;

    [Header("Renk Değişimi Ayarları")]
    public Color normalColor = Color.white;
    public Color hoverColor = Color.yellow;
    public Color clickColor = Color.red;

    // Bileşen referansları
    private SpriteRenderer spriteRenderer;
    private TextMeshPro tmpText;

    private void Start()
    {
        // Objede SpriteRenderer veya TextMeshPro var mı kontrol et
        spriteRenderer = GetComponent<SpriteRenderer>();
        tmpText = GetComponent<TextMeshPro>();

        SetColor(normalColor);
    }

    private void OnMouseEnter()
    {
        SetColor(hoverColor);
    }

    private void OnMouseExit()
    {
        SetColor(normalColor);
    }

    private void OnMouseDown()
    {
        SetColor(clickColor);
        ExecuteClickActions();
    }

    private void OnMouseUp()
    {
        SetColor(hoverColor);
    }

    private void SetColor(Color color)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = color;
        }
        else if (tmpText != null)
        {
            tmpText.color = color;
        }
    }

    private void ExecuteClickActions()
    {
        // 1. Sahnedeki diğer kameraları kapatma işlemi
        if (disableAllOtherCameras)
        {
            // Sahnedeki kapalı olanlar dahil tüm Kamera bileşenlerini bul ve nesnelerini kapat
            Camera[] allCameras = FindObjectsOfType<Camera>(true);
            foreach (Camera cam in allCameras)
            {
                if (cam != null)
                {
                    cam.gameObject.SetActive(false);
                }
            }
        }
        else if (camerasToDisable != null)
        {
            // Sadece dizide belirtilen kameraları kapat
            foreach (GameObject camObj in camerasToDisable)
            {
                if (camObj != null)
                {
                    camObj.SetActive(false);
                }
            }
        }

        // 2. Hedef Kamerayı Aktif Et
        if (targetCamera != null)
        {
            targetCamera.SetActive(true);
        }
        else
        {
            Debug.LogWarning(gameObject.name + " objesine Target Camera sürüklenmedi!");
        }

        // 3. Onay kutucuğu işaretliyse listelenen tüm Canvas/Panelleri gizle
        if (hideAllUI && uiPanelsToHide != null)
        {
            foreach (GameObject ui in uiPanelsToHide)
            {
                if (ui != null)
                {
                    ui.SetActive(false);
                }
            }
        }

        // 4. Hedef Canvas/Paneli Görünür Yap
        if (targetUI != null)
        {
            targetUI.SetActive(true);
        }
    }
}