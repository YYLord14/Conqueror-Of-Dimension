using UnityEngine;

public class Region : MonoBehaviour
{
    [Header("Bölge Durumu")]
    public string regionName;
    public int ownerPlayerID = -1; // -1: Sahipsiz, 0-7: Oyuncular
    public bool isSelected = false; // Seçildi mi?
    public bool isCapital = false;  // Başkent mi?

    [Header("Bina Kapasitesi")]
    public int maxBuildingSlots = 5;
    public int currentBuildingCount = 0;

    [Header("Görsel Efektler")]
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 0.8f, 1f);
    [SerializeField] private Color selectedColor = Color.green; // Geçici seçim rengi

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }

        if (string.IsNullOrEmpty(regionName))
        {
            regionName = gameObject.name;
        }
    }

    private void OnMouseEnter()
    {
        // Eğer bölge henüz seçilmediyse fare üzerine gelince parlasın
        if (!isSelected && spriteRenderer != null)
        {
            spriteRenderer.color = hoverColor;
        }
    }

    private void OnMouseExit()
    {
        // Eğer seçilmediyse fare ayrılınca orijinal rengine dönsün
        if (!isSelected && spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }

    private void OnMouseDown()
    {
        // Zaten alınmış bir bölgeyse tıklamaya izin verme
        if (isSelected)
        {
            Debug.LogWarning($"{regionName} zaten {ownerPlayerID}. oyuncu tarafından seçilmiş!");
            return;
        }

        // Seçim yöneticisine tıklanan bölgeyi bildir (DraftManager hazır olunca burası çalışacak)
        if (DraftManager.Instance != null)
        {
            DraftManager.Instance.OnRegionClicked(this);
        }
    }

    // Bölgeyi bir oyuncuya atamak için çağrılan metod
    public void SetOwner(int playerID, Color playerColor, bool setAsCapital = false)
    {
        isSelected = true;
        ownerPlayerID = playerID;
        isCapital = setAsCapital;

        if (spriteRenderer != null)
        {
            // Bölgenin rengini oyuncunun rengine dönüştür
            spriteRenderer.color = playerColor;
            originalColor = playerColor; // Artık yeni varsayılan rengi oyuncunun rengi
        }

        Debug.Log($"{regionName} bölgesi {playerID}. oyuncuya verildi. (Başkent mi: {isCapital})");
    }
}