using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class WeaponStore : MonoBehaviour
{
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Button backButton;
    [SerializeField] private TMP_Text balance;
    [SerializeField] private TMP_Text feedback;
    [SerializeField] private TMP_Text starterStats;
    [SerializeField] private TMP_Text heavyStats;
    [SerializeField] private Button buyHeavy;
    [SerializeField] private TMP_Text buyLabel;
    [SerializeField] private Button equipStarter;
    [SerializeField] private TMP_Text starterEquipLabel;
    [SerializeField] private Button equipHeavy;
    [SerializeField] private TMP_Text heavyEquipLabel;

    [SerializeField] private Button upgradeStarter;
    [SerializeField] private TMP_Text starterUpgradeLabel;
    [SerializeField] private Button upgradeHeavy;
    [SerializeField] private TMP_Text heavyUpgradeLabel;
    [SerializeField] private TMP_Text shotgunStats;
    [SerializeField] private Button buyShotgun;
    [SerializeField] private TMP_Text shotgunBuyLabel;
    [SerializeField] private Button equipShotgun;
    [SerializeField] private TMP_Text shotgunEquipLabel;
    [SerializeField] private Button upgradeShotgun;
    [SerializeField] private TMP_Text shotgunUpgradeLabel;
    [SerializeField] private bool nextWave;

    public bool IsOpen => panel.activeSelf;
    public event Action Closed;

    private void Awake()
    {
        panel.SetActive(false);
        if (openButton != null) openButton.onClick.AddListener(Open);
        backButton.onClick.AddListener(Close);
        buyHeavy.onClick.AddListener(() => Buy(WeaponId.HeavyPistol));
        buyShotgun.onClick.AddListener(() => Buy(WeaponId.Shotgun));
        equipStarter.onClick.AddListener(() => Equip(WeaponId.StarterPistol));
        equipHeavy.onClick.AddListener(() => Equip(WeaponId.HeavyPistol));
        equipShotgun.onClick.AddListener(() => Equip(WeaponId.Shotgun));
        upgradeStarter.onClick.AddListener(() => BuyUpgrade(WeaponId.StarterPistol));
        upgradeHeavy.onClick.AddListener(() => BuyUpgrade(WeaponId.HeavyPistol));
        upgradeShotgun.onClick.AddListener(() => BuyUpgrade(WeaponId.Shotgun));
        Refresh();
    }

    private void Update()
    {
        if (!nextWave && IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    public void Open()
    {
        feedback.text = nextWave ? "Loadout changes apply on the next deployment." : string.Empty;
        Refresh();
        panel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        panel.SetActive(false);
        if (openButton != null) EventSystem.current.SetSelectedGameObject(openButton.gameObject);
        Closed?.Invoke();
    }

    private void Buy(WeaponId weapon)
    {
        WeaponSpec spec = WeaponCatalog.Get(weapon);
        if (WeaponProfile.TryBuy(weapon))
        {
            feedback.text = $"{spec.Name} purchased.";
        }
        else if (!WeaponProfile.Owns(weapon))
        {
            int shortfall = spec.Price - WeaponProfile.BankedCoins;
            feedback.text = shortfall > 0
                ? $"Insufficient funds. You need {shortfall} more {(shortfall == 1 ? "coin" : "coins")}."
                : "Could not save purchase. Try again.";
        }

        Refresh();
    }

    private void Equip(WeaponId weapon)
    {
        if (WeaponProfile.TryEquip(weapon))
        {
            string name = WeaponCatalog.Get(weapon).Name;
            feedback.text = nextWave ? $"{name} selected for next deployment." : $"{name} equipped.";
            Refresh();
        }
        else if (WeaponProfile.Owns(weapon))
        {
            feedback.text = "Could not save equipped weapon. Try again.";
        }
    }

    private void BuyUpgrade(WeaponId weapon)
    {
        WeaponSpec spec = WeaponCatalog.Get(weapon);
        if (WeaponProfile.TryBuyUpgrade(weapon))
        {
            feedback.text = $"{spec.Name} damage upgraded.";
        }
        else
        {
            int shortfall = spec.UpgradePrice - WeaponProfile.BankedCoins;
            feedback.text = shortfall > 0
                ? $"Insufficient funds. You need {shortfall} more {(shortfall == 1 ? "coin" : "coins")}."
                : "Could not save upgrade. Try again.";
        }

        Refresh();
    }

    private void Refresh()
    {
        balance.text = $"BANKED COINS   {WeaponProfile.BankedCoins}";
        SetBuyState(WeaponId.HeavyPistol, buyHeavy, buyLabel);
        SetBuyState(WeaponId.Shotgun, buyShotgun, shotgunBuyLabel);
        SetEquipState(WeaponId.StarterPistol, equipStarter, starterEquipLabel);
        SetEquipState(WeaponId.HeavyPistol, equipHeavy, heavyEquipLabel);
        SetEquipState(WeaponId.Shotgun, equipShotgun, shotgunEquipLabel);
        starterStats.text = Describe(WeaponId.StarterPistol);
        heavyStats.text = Describe(WeaponId.HeavyPistol);
        shotgunStats.text = Describe(WeaponId.Shotgun);
        SetUpgradeState(WeaponId.StarterPistol, upgradeStarter, starterUpgradeLabel);
        SetUpgradeState(WeaponId.HeavyPistol, upgradeHeavy, heavyUpgradeLabel);
        SetUpgradeState(WeaponId.Shotgun, upgradeShotgun, shotgunUpgradeLabel);
    }

    private static void SetBuyState(WeaponId weapon, Button button, TMP_Text label)
    {
        bool owned = WeaponProfile.Owns(weapon);
        button.interactable = !owned;
        label.text = owned ? "Owned" : "Buy";
    }

    private static void SetEquipState(WeaponId weapon, Button button, TMP_Text label)
    {
        bool owned = WeaponProfile.Owns(weapon);
        bool equipped = WeaponProfile.Equipped == weapon;
        button.interactable = owned && !equipped;
        label.text = equipped ? "Equipped" : owned ? "Equip" : "Locked";
    }

    private static void SetUpgradeState(WeaponId weapon, Button button, TMP_Text label)
    {
        WeaponSpec spec = WeaponCatalog.Get(weapon);
        bool owned = WeaponProfile.Owns(weapon);
        bool upgraded = WeaponProfile.IsUpgraded(weapon);
        string bonus = spec.Pellets > 1 ? $"+{spec.UpgradeDamageBonus}/pellet" : $"+{spec.UpgradeDamageBonus} Damage";
        button.interactable = owned && !upgraded;
        label.text = upgraded ? "Damage Upgraded"
            : owned ? $"{bonus}  /  {spec.UpgradePrice} Coins"
            : "Damage Upgrade Locked";
    }

    private static string Describe(WeaponId weapon)
    {
        WeaponSpec spec = WeaponCatalog.Get(weapon);
        string price = spec.Price == 0 ? "Free" : $"{spec.Price} coins";
        int damage = WeaponProfile.Damage(weapon);
        string damageText = spec.Pellets > 1 ? $"{spec.Pellets} x {damage}" : damage.ToString();
        return $"Price<pos=62%>{price}\nDamage<pos=62%>{damageText}\nMagazine<pos=62%>{spec.MagazineSize}\nStarting reserve<pos=62%>{spec.StartingReserve}";
    }
}
