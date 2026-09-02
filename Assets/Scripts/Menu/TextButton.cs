using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.SceneManagement;

public class TextButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Renk Ayarları")]
    public Color normalColor = Color.white;
    public Color hoverColor = Color.yellow; // Fare üzerine geldiğinde alacağı renk

    [Header("Hedef Sahne")]
    [Tooltip("Tıklandığında açılacak sahne adı (Örn: create, join, settings, about). Çıkış yazısı ise boş bırakın.")]
    public string targetSceneName;

    [Header("Özel İşlev")]
    public bool isExitButton = false; // Çıkış yazısı için bunu tiki işaretleyin

    private TMP_Text textComponent;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
        if (textComponent != null)
        {
            textComponent.color = normalColor;
        }
    }

    // Fare yazının üzerine geldiğinde
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (textComponent != null)
        {
            textComponent.color = hoverColor;
        }
    }

    // Fare yazının üzerinden ayrıldığında
    public void OnPointerExit(PointerEventData eventData)
    {
        if (textComponent != null)
        {
            textComponent.color = normalColor;
        }
    }

    // Yazıya tıklandığında
    public void OnPointerClick(PointerEventData eventData)
    {
        if (isExitButton)
        {
            Debug.Log("Oyundan çıkılıyor...");
            Application.Quit();

            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #endif
        }
        else if (!string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogWarning($"{gameObject.name} üzerindeki TextButton script'ine hedef sahne adı girilmemiş!");
        }
    }
}