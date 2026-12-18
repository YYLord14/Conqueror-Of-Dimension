using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ConquerorOfDimension.UI;

namespace ConquerorOfDimension
{
    public class MainMenuSettingsOverlay : MonoBehaviour
    {
        private GameObject settingsCameraObj;
        private RectTransform languagePanel;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI currentLangText;
        private Button enButton;
        private Button trButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitOnSceneLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachIfMainMenu(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AttachIfMainMenu(scene);
        }

        private static void AttachIfMainMenu(Scene scene)
        {
            if (scene.name != "MainManu") return;
            // Yeni MainMenuNotebookUI sahnedeki tüm menü ve ayarları yönetir
            if (FindObjectOfType<MainMenuNotebookUI>() != null) return;
            if (FindObjectOfType<MainMenuSettingsOverlay>() != null) return;

            GameObject go = new GameObject("MainMenuNotebookRoot");
            go.AddComponent<MainMenuNotebookUI>();
        }

        private void Start()
        {
            settingsCameraObj = FindCameraEvenIfInactive("kamera (2)");
            BuildSettingsLanguageUI();
            L.OnLanguageChanged += RefreshUI;
            RefreshUI(L.CurrentLanguage);
        }

        private void OnDestroy()
        {
            L.OnLanguageChanged -= RefreshUI;
        }

        private void Update()
        {
            if (languagePanel == null) return;
            if (settingsCameraObj == null) settingsCameraObj = FindCameraEvenIfInactive("kamera (2)");

            bool shouldShow = settingsCameraObj != null && settingsCameraObj.activeInHierarchy;
            if (languagePanel.gameObject.activeSelf != shouldShow)
            {
                languagePanel.gameObject.SetActive(shouldShow);
            }
        }

        private static GameObject FindCameraEvenIfInactive(string camName)
        {
            Camera[] cams = Resources.FindObjectsOfTypeAll<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].gameObject.scene.IsValid() && cams[i].gameObject.name == camName)
                {
                    return cams[i].gameObject;
                }
            }
            return null;
        }

        private void BuildSettingsLanguageUI()
        {
            Canvas canvas = NotebookUITheme.EnsureOverlayCanvas("MainMenuSettingsCanvas", 30);
            languagePanel = NotebookUITheme.CreatePanel("LanguageSettingsPanel", canvas.transform, NotebookUITheme.PaperWhite, true);
            languagePanel.anchorMin = new Vector2(0.35f, 0.42f);
            languagePanel.anchorMax = new Vector2(0.65f, 0.68f);
            languagePanel.offsetMin = Vector2.zero;
            languagePanel.offsetMax = Vector2.zero;

            titleText = NotebookUITheme.CreateText("LangTitle", languagePanel, "SETTINGS — LANGUAGE", 22f, TextAlignmentOptions.Center, style: FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0.05f, 0.68f);
            titleText.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            titleText.rectTransform.offsetMin = Vector2.zero;
            titleText.rectTransform.offsetMax = Vector2.zero;

            currentLangText = NotebookUITheme.CreateText("CurLang", languagePanel, "Active: English", 15f, TextAlignmentOptions.Center, NotebookUITheme.SlateGray);
            currentLangText.rectTransform.anchorMin = new Vector2(0.05f, 0.50f);
            currentLangText.rectTransform.anchorMax = new Vector2(0.95f, 0.68f);
            currentLangText.rectTransform.offsetMin = Vector2.zero;
            currentLangText.rectTransform.offsetMax = Vector2.zero;

            enButton = NotebookUITheme.CreateButton("BtnEN", languagePanel, "English", () => L.SetLanguage(GameLanguage.English), 16f);
            RectTransform enRt = enButton.GetComponent<RectTransform>();
            enRt.anchorMin = new Vector2(0.08f, 0.16f);
            enRt.anchorMax = new Vector2(0.47f, 0.44f);
            enRt.offsetMin = Vector2.zero;
            enRt.offsetMax = Vector2.zero;

            trButton = NotebookUITheme.CreateButton("BtnTR", languagePanel, "Türkçe", () => L.SetLanguage(GameLanguage.Turkish), 16f);
            RectTransform trRt = trButton.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.53f, 0.16f);
            trRt.anchorMax = new Vector2(0.92f, 0.44f);
            trRt.offsetMin = Vector2.zero;
            trRt.offsetMax = Vector2.zero;

            languagePanel.gameObject.SetActive(false);
        }

        private void RefreshUI(GameLanguage lang)
        {
            if (titleText == null) return;

            titleText.text = L.T("SETTINGS — LANGUAGE", "AYARLAR — DİL SEÇİMİ");
            currentLangText.text = L.T("Active Language: English", "Aktif Dil: Türkçe");

            SetBtnHighlight(enButton, lang == GameLanguage.English);
            SetBtnHighlight(trButton, lang == GameLanguage.Turkish);
        }

        private static void SetBtnHighlight(Button btn, bool selected)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (img != null) img.color = selected ? NotebookUITheme.ButtonSelected : NotebookUITheme.ButtonNormal;
            if (txt != null) txt.color = selected ? Color.white : NotebookUITheme.InkBlack;
        }
    }
}
