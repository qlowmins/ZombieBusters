using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class WaveProgression : MonoBehaviour
{
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField, Min(1)] private int requiredSamples;
    [SerializeField] private bool defeatBossToClear;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private int health = 100;
    [SerializeField] private Image healthFill;
    [SerializeField] private string enemyTag;
    [SerializeField] private int contactDamage;
    [SerializeField] private int sustainedDamage;
    [SerializeField] private string clearedScene;
    [SerializeField] private string gameOverScene;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private CoinPickup coinPrefab;
    [SerializeField] private WaveDepositNotice depositNotice;
    [SerializeField] private FieldWatchMessage fieldWatch;
    [SerializeField] private CanvasGroup clearFade;
    [Header("Extraction encounter")]
    [SerializeField] private BoxCollider bossApproach;
    [SerializeField] private Widowmayer extractionBoss;
    [SerializeField] private GameObject bossHud;
    [SerializeField] private GameObject extractionGate;
    [SerializeField] private BoxCollider landingZone;

    private int samplesCollected;
    private int unbankedCoins;
    private bool bossDefeated;
    private bool reachedLandingZone;
    private bool outcomeResolved;
    private AudioSource pickupAudio;

    public int CurrentHealth => health;
    public int MaxHealth { get; private set; }
    internal int SamplesCollected => samplesCollected;
    internal bool CollectingSamples => !defeatBossToClear && !outcomeResolved && health > 0 && samplesCollected < requiredSamples;

    private void Awake()
    {
        pickupAudio = GetComponent<AudioSource>();
        MaxHealth = health;
        UpdateHealthDisplay();
        UpdateObjectiveText();
        UpdateCoinText();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (outcomeResolved || health <= 0)
        {
            return;
        }

        if (other == bossApproach)
        {
            bossApproach.enabled = false;
            bossHud.SetActive(true);
            extractionBoss.gameObject.SetActive(true);
            UpdateObjectiveText();
            return;
        }

        if (other == landingZone)
        {
            reachedLandingZone = bossDefeated;
            return;
        }

        if (other.TryGetComponent(out CoinPickup coin))
        {
            if (coin.TryCollect())
            {
                unbankedCoins += coin.Amount;
                UpdateCoinText();
                pickupAudio.Play();
            }
            return;
        }

        GameObject pickup = other.gameObject;
        if (defeatBossToClear || !pickup.CompareTag("vessel") || !pickup.activeSelf)
        {
            return;
        }

        // Claim the pickup immediately, even if physics has queued another contact.
        pickup.SetActive(false);
        Destroy(pickup);
        pickupAudio.Play();

        samplesCollected++;
        UpdateObjectiveText();
        fieldWatch?.ShowSampleMilestone(samplesCollected);
    }

    public void DropCoins(Vector3 position, int amount)
    {
        if (!outcomeResolved && health > 0 && coinPrefab != null)
        {
            Instantiate(coinPrefab, position, Quaternion.identity).Amount = amount;
        }
    }

    public void AbandonWave()
    {
        outcomeResolved = true;
        unbankedCoins = 0;
        UpdateCoinText();
    }

    private void UpdateCoinText()
    {
        if (coinText != null)
        {
            coinText.text = $"UNBANKED COINS   {unbankedCoins}";
        }
    }

    private void UpdateObjectiveText()
    {
        if (objectiveText == null)
        {
            return;
        }

        if (!defeatBossToClear)
        {
            objectiveText.text = $"DNA Samples  {samplesCollected} / {requiredSamples}";
        }
        else if (bossDefeated && landingZone != null)
        {
            objectiveText.text = "Reach the helicopter landing pad";
        }
        else if (bossApproach != null && bossApproach.enabled)
        {
            objectiveText.text = "Head to the extraction point";
        }
        else
        {
            objectiveText.text = "Defeat Widowmayer";
        }
    }

    public void SignalBossDefeated()
    {
        bossDefeated = true;
        if (landingZone != null)
        {
            Destroy(extractionBoss.gameObject);
            bossHud.SetActive(false);
            extractionGate.SetActive(false);
            landingZone.enabled = true;
            UpdateObjectiveText();
            fieldWatch?.ShowImmediately("<color=#FF5C5C>Head to the helipad</color> real quick! Rescue is here!");
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        ApplyContactDamage(collision, contactDamage);
    }

    private void OnCollisionStay(Collision collision)
    {
        ApplyContactDamage(collision, sustainedDamage);
    }

    private void ApplyContactDamage(Collision collision, int damage)
    {
        if (outcomeResolved || damage == 0 || !collision.gameObject.CompareTag(enemyTag))
        {
            return;
        }

        TakeDamage(damage);
    }

    public void TakeDamage(int damage)
    {
        if (outcomeResolved || health <= 0 || damage <= 0)
        {
            return;
        }

        health = Mathf.Max(0, health - damage);
        UpdateHealthDisplay();
    }

    public bool TryHeal(int amount)
    {
        if (outcomeResolved || health <= 0 || health == MaxHealth || amount <= 0)
        {
            return false;
        }

        health += Mathf.Min(MaxHealth - health, amount);
        UpdateHealthDisplay();
        return true;
    }

    private void UpdateHealthDisplay()
    {
        healthText.text = $"HEALTH  {health} / {MaxHealth}";
        if (healthFill != null)
        {
            healthFill.fillAmount = (float)health / MaxHealth;
        }
    }

    private void LateUpdate()
    {
        // Both pickup and damage callbacks for this frame have already run.
        bool playerDied = health <= 0;
        bool cleared = defeatBossToClear
            ? bossDefeated && (landingZone == null || reachedLandingZone)
            : samplesCollected >= requiredSamples;
        if (outcomeResolved || (!playerDied && !cleared))
        {
            return;
        }

        outcomeResolved = true;
        int? deposited = playerDied ? 0 : WeaponProfile.Deposit(unbankedCoins);
        unbankedCoins = 0;
        UpdateCoinText();
        if (playerDied)
        {
            SceneManager.LoadScene(gameOverScene);
            return;
        }

        StartCoroutine(CompleteWave(deposited));
    }

    private IEnumerator CompleteWave(int? deposited)
    {
        while ((fieldWatch != null && fieldWatch.HasPendingMessages) || WavePause.BlocksGameplayInput)
        {
            yield return null;
        }

        if (clearFade != null)
        {
            const float fadeSeconds = 0.65f;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                bool paused = WavePause.BlocksGameplayInput;
                clearFade.gameObject.SetActive(!paused);
                if (!paused)
                {
                    elapsed += Time.unscaledDeltaTime;
                    clearFade.alpha = Mathf.Clamp01(elapsed / fadeSeconds);
                }
                yield return null;
            }
        }

        if (depositNotice != null)
        {
            Instantiate(depositNotice).Show(deposited);
        }
        SceneManager.LoadScene(clearedScene);
    }
}
