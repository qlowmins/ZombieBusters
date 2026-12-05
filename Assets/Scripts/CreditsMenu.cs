using System.Collections;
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
    [SerializeField] private Button switchSectionButton;
    [SerializeField] private TMP_Text switchSectionLabel;
    [SerializeField] private ScrollRect scrollView;
    [SerializeField] private TMP_Text panelTitle;
    [SerializeField] private TMP_Text panelBody;
    [SerializeField, TextArea(6, 20)] private string mechanicsText;
    [SerializeField] private PauseManager pauseManager;
    [SerializeField] private GameObject weaponStorePanel;

    private bool pauseWasEnabled;
    private Button returnButton;
    private string creditsText;
    private bool showingMechanics;

    private void Awake()
    {
        creditsText = panelBody.text;
        openButton.onClick.AddListener(() => Open(openButton, false));
        mechanicsButton.onClick.AddListener(() => Open(mechanicsButton, true));
        switchSectionButton.onClick.AddListener(() => ShowSection(!showingMechanics));
        backButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        if (panel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            StartCoroutine(CloseAfterEscape());
        }
    }

    private void Open(Button sourceButton, bool mechanics)
    {
        if (pauseManager.pauseMenuUI.activeSelf || weaponStorePanel.activeSelf)
        {
            return;
        }

        pauseWasEnabled = pauseManager.enabled;
        pauseManager.enabled = false;
        returnButton = sourceButton;
        menuButtons.SetActive(false);
        panel.SetActive(true);
        ShowSection(mechanics);
        backButton.Select();
    }

    private void ShowSection(bool mechanics)
    {
        showingMechanics = mechanics;
        panelTitle.text = mechanics ? "Mechanics" : "Credits";
        panelBody.text = mechanics ? mechanicsText : creditsText;
        switchSectionLabel.text = mechanics ? "Credits" : "Mechanics";
        Canvas.ForceUpdateCanvases();
        scrollView.StopMovement();
        scrollView.verticalNormalizedPosition = 1f;
    }

    private void Close()
    {
        panel.SetActive(false);
        menuButtons.SetActive(true);
        pauseManager.enabled = pauseWasEnabled;
        returnButton.Select();
    }

    private IEnumerator CloseAfterEscape()
    {
        // Restore pause input after the Escape press has passed.
        yield return null;
        if (panel.activeSelf)
        {
            Close();
        }
    }
}
