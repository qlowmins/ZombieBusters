using System;
using System.IO;
using UnityEngine;

public static class WeaponProfile
{
    [Serializable]
    private sealed class SaveData
    {
        public int bankedCoins;
        public bool heavyPistolOwned;
        public WeaponId equipped;
        public bool starterPistolUpgraded;
        public bool heavyPistolUpgraded;
        public bool shotgunOwned;
        public bool shotgunUpgraded;

        public SaveData Copy() => (SaveData)MemberwiseClone();
    }

    private const string SaveFile = "weapon-profile.json";
    private static string profilePath;
    private static SaveData profile;

    public static int BankedCoins => Profile.bankedCoins;
    public static WeaponId Equipped => Profile.equipped;

    public static bool Owns(WeaponId weapon) => Owns(Profile, weapon);

    private static bool Owns(SaveData saved, WeaponId weapon) => weapon switch
    {
        WeaponId.StarterPistol => true,
        WeaponId.HeavyPistol => saved.heavyPistolOwned,
        WeaponId.Shotgun => saved.shotgunOwned,
        _ => false
    };

    public static bool TryBuy(WeaponId weapon)
    {
        int price = WeaponCatalog.Get(weapon).Price;
        if (price == 0 || Owns(weapon) || BankedCoins < price)
        {
            return false;
        }

        SaveData updated = Profile.Copy();
        updated.bankedCoins -= price;
        switch (weapon)
        {
            case WeaponId.HeavyPistol: updated.heavyPistolOwned = true; break;
            case WeaponId.Shotgun: updated.shotgunOwned = true; break;
            default: return false;
        }
        return TrySave(updated);
    }

    public static bool IsUpgraded(WeaponId weapon) => weapon switch
    {
        WeaponId.StarterPistol => Profile.starterPistolUpgraded,
        WeaponId.HeavyPistol => Profile.heavyPistolUpgraded,
        WeaponId.Shotgun => Profile.shotgunUpgraded,
        _ => false
    };

    public static int Damage(WeaponId weapon)
    {
        WeaponSpec spec = WeaponCatalog.Get(weapon);
        return spec.Damage + (IsUpgraded(weapon) ? spec.UpgradeDamageBonus : 0);
    }

    public static bool TryBuyUpgrade(WeaponId weapon)
    {
        if (!Owns(weapon) || IsUpgraded(weapon))
        {
            return false;
        }

        int price = WeaponCatalog.Get(weapon).UpgradePrice;
        if (BankedCoins < price)
        {
            return false;
        }

        SaveData updated = Profile.Copy();
        updated.bankedCoins -= price;
        switch (weapon)
        {
            case WeaponId.StarterPistol: updated.starterPistolUpgraded = true; break;
            case WeaponId.HeavyPistol: updated.heavyPistolUpgraded = true; break;
            case WeaponId.Shotgun: updated.shotgunUpgraded = true; break;
        }
        return TrySave(updated);
    }

    public static bool TryEquip(WeaponId weapon)
    {
        if (!Owns(weapon))
        {
            return false;
        }

        if (Equipped == weapon)
        {
            return true;
        }

        SaveData updated = Profile.Copy();
        updated.equipped = weapon;
        return TrySave(updated);
    }

    public static int? Deposit(int amount)
    {
        if (amount <= 0)
        {
            return 0;
        }

        int deposit = Mathf.Min(amount, int.MaxValue - BankedCoins);
        SaveData updated = Profile.Copy();
        updated.bankedCoins += deposit;
        return TrySave(updated) ? deposit : (int?)null;
    }

    private static SaveData Profile
    {
        get
        {
            if (profile == null)
            {
                profile = Load();
            }

            return profile;
        }
    }

    private static SaveData Load()
    {
        try
        {
            if (File.Exists(profilePath))
            {
                var saved = JsonUtility.FromJson<SaveData>(File.ReadAllText(profilePath));
                if (saved != null)
                {
                    saved.bankedCoins = Mathf.Max(0, saved.bankedCoins);
                    if (!Owns(saved, saved.equipped))
                    {
                        saved.equipped = WeaponId.StarterPistol;
                    }
                    return saved;
                }
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
        {
            Debug.LogWarning($"Could not read the weapon profile: {exception.Message}");
        }

        return new SaveData();
    }

    private static bool TrySave(SaveData updated)
    {
        string pendingPath = $"{profilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(profilePath));
            File.WriteAllText(pendingPath, JsonUtility.ToJson(updated));
            if (File.Exists(profilePath))
            {
                File.Replace(pendingPath, profilePath, null);
            }
            else
            {
                File.Move(pendingPath, profilePath);
            }
            profile = updated;
            return true;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not save the weapon profile: {exception.Message}");
            try
            {
                File.Delete(pendingPath);
            }
            catch (Exception cleanupError) when (cleanupError is IOException || cleanupError is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not remove the temporary weapon profile: {cleanupError.Message}");
            }
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        profile = null;
        string directory = Application.persistentDataPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // A separate directory keeps development playtests away from the regular save.
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-zb-profile") + 1;
        if (index > 0 && index < args.Length && Path.IsPathRooted(args[index]))
        {
            directory = args[index];
        }
#endif
        profilePath = Path.Combine(directory, SaveFile);
    }
}
