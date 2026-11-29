using System;
using System.Globalization;
using UnityEngine;

// What the baby sharks earn. Every LEVELS_PER_BABY levels beaten brings one more baby; each
// full hour each baby adds COINS_PER_BABY, also while the game is closed. At most MAX_HOURS
// wait to be collected.
public static class BabyTank
{
    public const int LEVELS_PER_BABY = 10;
    public const int COINS_PER_BABY = 10;
    public const int SECONDS_PER_PAYOUT = 60 * 60;
    public const int MAX_HOURS = 8;
    private const string BANKED_KEY = "TankBankedCoins";
    private const string SINCE_KEY = "TankSinceUtc";
    private const string COUNTED_KEY = "TankCountedBabies";
    private const string SEEN_KEY = "TankSeenBabies";

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private static int Banked => Mathf.Max(0, PlayerPrefs.GetInt(BANKED_KEY, 0));

    // Every baby earns, even beyond the number the tank has room to show.
    public static int Babies => MenuPlayerProgress.CompletedLevels / LEVELS_PER_BABY;

    // Babies the player has already watched swim in.
    public static int SeenBabies
    {
        get => PlayerPrefs.GetInt(SEEN_KEY, 0);
        set
        {
            PlayerPrefs.SetInt(SEEN_KEY, value);
            PlayerPrefs.Save();
        }
    }

    public static int ReadyCoins
    {
        get
        {
            CatchUp();
            return Banked;
        }
    }

    // Moves everything that is ready into the wallet and says how much it was.
    public static int Collect()
    {
        int coins = ReadyCoins;
        if (coins == 0) return 0;
        PlayerPrefs.SetInt(BANKED_KEY, 0);
        MenuPlayerProgress.GrantCompletionCoins(coins);
        return coins;
    }

    // Pays the full hours that have passed to the babies that were there, then counts the
    // babies again, so a newcomer never earns for time before it arrived.
    private static void CatchUp()
    {
        int babies = Babies;
        long now = Now;
        int counted = PlayerPrefs.GetInt(COUNTED_KEY, 0);
        // Nobody earning yet, or the phone clock was turned back: the wait starts now.
        if (counted == 0 || !PlayerPrefs.HasKey(SINCE_KEY) || ReadSince() > now)
        {
            if (babies == 0) return;
            Save(Banked, now, babies);
            return;
        }
        long since = ReadSince();
        long hours = (now - since) / SECONDS_PER_PAYOUT;
        if (hours <= 0 && babies == counted) return;
        int earned = counted * COINS_PER_BABY * (int)Math.Min(hours, MAX_HOURS);
        int room = counted * COINS_PER_BABY * MAX_HOURS;
        int banked = Mathf.Max(Banked, Mathf.Min(Banked + earned, room));
        // Time beyond the limit is lost; otherwise the started hour keeps counting.
        long next = hours >= MAX_HOURS ? now : since + hours * SECONDS_PER_PAYOUT;
        Save(banked, next, babies);
    }

    private static void Save(int banked, long since, int babies)
    {
        PlayerPrefs.SetInt(BANKED_KEY, banked);
        // PlayerPrefs has no 64-bit number, so the time is kept as text.
        PlayerPrefs.SetString(SINCE_KEY, since.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.SetInt(COUNTED_KEY, babies);
        PlayerPrefs.Save();
    }

    private static long ReadSince()
    {
        return long.Parse(PlayerPrefs.GetString(SINCE_KEY), CultureInfo.InvariantCulture);
    }
}
