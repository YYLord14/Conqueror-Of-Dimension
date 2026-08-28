using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    // 1. Dilediğin sahne adını OnClick()'ten parametre olarak gönderip geçiş yapabilirsin
    public void OpenScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("Sahne adı boş girildi!");
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    // 2. Oyundan Çıkış Fonksiyonu
    public void ExitGame()
    {
        Debug.Log("Oyundan çıkılıyor...");
        
        // Derlenmiş (Build alınmış) oyunda çalışır
        Application.Quit();

        // Unity Editor içinde test ederken Play modunu durdurmak için:
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
}