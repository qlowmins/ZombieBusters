using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class WavePause : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button storeButton;
    [SerializeField] private WeaponStore store;
    [SerializeField] private bool enableStore;

    private static int inputBlockedFrame = -1;
    private CursorLockMode previousLockState;
    private bool wasCursorVisible;

    public bool IsPaused { get; private set; }
    public static bool BlocksGameplayInput => Time.timeScale == 0f || Time.frameCount == inputBlockedFrame;

    private void Awake()
    {
        panel.SetActive(false);
        if (storeButton != null) storeButton.gameObject.SetActive(enableStore);
        if (store != null) store.gameObject.SetActive(enableStore);
        if (enableStore)
        {
            storeButton.onClick.AddListener(OpenStore);
            store.Closed += ReturnFromStore;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (enableStore && store.IsOpen)
            {
                store.Close();
            }
            else
            {
                TogglePause();
            }
        }
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void Resume()
    {
        SetPaused(false);
    }

    public void ReturnToMenu()
    {
        FindObjectOfType<WaveProgression>()?.AbandonWave();
        SetPaused(false);
        ReleaseCursor();
        SceneManager.LoadScene("MainMenu");
    }

    private void SetPaused(bool paused)
    {
        if (paused)
        {
            previousLockState = Cursor.lockState;
            wasCursorVisible = Cursor.visible;
            EventSystem.current?.SetSelectedGameObject(null);
        }

        IsPaused = paused;
        if (!paused && enableStore && store.IsOpen) store.Close();
        panel.SetActive(paused);
        inputBlockedFrame = Time.frameCount;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        Cursor.lockState = paused ? CursorLockMode.None : previousLockState;
        Cursor.visible = paused || wasCursorVisible;
    }

    private void OpenStore()
    {
        panel.SetActive(false);
        store.Open();
    }

    private void ReturnFromStore()
    {
        if (!IsPaused) return;

        panel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(storeButton.gameObject);
    }

    private void OnDisable()
    {
        if (IsPaused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }
        ReleaseCursor();
    }

    private static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
