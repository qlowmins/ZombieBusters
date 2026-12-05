using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class CreditsMenu : MonoBehaviour
{
    [SerializeField] private GameObject menuButtons;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button openButton;
    [SerializeField] private Button mechanicsButton;
    [SerializeField] private Button backButton;
    [SerializeField] private ScrollRect scrollView;
    [SerializeField] private TMP_Text panelTitle;
    [SerializeField] private TMP_Text panelBody;
    [SerializeField, TextArea(6, 20)] private string mechanicsText;
    [SerializeField] private PauseManager pauseManager;
    [SerializeField] private GameObject weaponStorePanel;

    private bool pauseWasEnabled;
    private Button returnButton;

    private void Awake()
    {
        string creditsText = panelBody.text;
        openButton.onClick.AddListener(() => Open(openButton, "Credits", creditsText));
        mechanicsButton.onClick.AddListener(() => Open(mechanicsButton, "Mechanics", mechanicsText));
        backButton.onClick.AddListener(Close);
    }

    private void Open(Button sourceButton, string title, string body)
    {
        if (pauseManager.pauseMenuUI.activeSelf || weaponStorePanel.activeSelf)
        {
            return;
        }

        pauseWasEnabled = pauseManager.enabled;
        pauseManager.enabled = false;
        returnButton = sourceButton;
        panelTitle.text = title;
        panelBody.text = body;
        menuButtons.SetActive(false);
        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        scrollView.StopMovement();
        scrollView.verticalNormalizedPosition = 1f;
        backButton.Select();
    }

    private void Close()
    {
        panel.SetActive(false);
        menuButtons.SetActive(true);
        pauseManager.enabled = pauseWasEnabled;
        returnButton.Select();
    }
}
