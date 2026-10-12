using UnityEngine;
using TMPro; // TextMeshPro kullanılıyorsa gereklidir

public class ExitButtonController : MonoBehaviour
{
    [Header("Renk Değişimi Ayarları")]
    public Color normalColor = Color.white;
    public Color hoverColor = Color.yellow;
    public Color clickColor = Color.red;

    // Bileşen referansları
    private SpriteRenderer spriteRenderer;
    private TextMeshPro tmpText;

    private void Start()
    {
        // Görsel veya yazı bileşenini al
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
        QuitGame();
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

    private void QuitGame()
    {
        Debug.Log("Oyundan çıkış yapılıyor...");

        #if UNITY_EDITOR
            // Unity Editor içinde denerken Play modunu kapatır
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            // Oyun build alındığında uygulamayı kapatır
            Application.Quit();
        #endif
    }
}