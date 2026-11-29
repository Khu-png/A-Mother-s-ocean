using System;
using System.Globalization;
using UnityEngine;

// The stored hearts. While below the maximum one comes back every SECONDS_PER_HEART, also
// while the game is closed: the start of the running wait is saved and caught up on read.
public static class HeartRegen
{
    public const int SECONDS_PER_HEART = 10 * 60;
    private const string LIVES_KEY = "Lives";
    private const string SINCE_KEY = "LivesRefillSinceUtc";

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private static int Stored => Mathf.Clamp(
        PlayerPrefs.GetInt(LIVES_KEY, MenuPlayerProgress.MaxLives), 0, MenuPlayerProgress.MaxLives);

    public static int Lives
    {
        get
        {
            CatchUp();
            return Stored;
        }
    }

    // Zero when the hearts are full.
    public static int SecondsUntilNext
    {
        get
        {
            CatchUp();
            if (Stored >= MenuPlayerProgress.MaxLives) return 0;
            return (int)(SECONDS_PER_HEART - (Now - ReadSince()));
        }
    }

    // "mm:ss" until the next heart.
    public static string Countdown
    {
        get
        {
            int seconds = SecondsUntilNext;
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }

    // Spending from a full set starts the wait; reaching the maximum ends it.
    public static void Set(int lives)
    {
        CatchUp();
        int clamped = Mathf.Clamp(lives, 0, MenuPlayerProgress.MaxLives);
        PlayerPrefs.SetInt(LIVES_KEY, clamped);
        if (clamped >= MenuPlayerProgress.MaxLives) PlayerPrefs.DeleteKey(SINCE_KEY);
        else if (!PlayerPrefs.HasKey(SINCE_KEY)) WriteSince(Now);
        PlayerPrefs.Save();
    }

    private static void CatchUp()
    {
        int lives = Stored;
        if (lives >= MenuPlayerProgress.MaxLives) return;
        long now = Now;
        // No wait saved yet (an older save), or the phone clock was turned back: start now.
        if (!PlayerPrefs.HasKey(SINCE_KEY) || ReadSince() > now)
        {
            WriteSince(now);
            PlayerPrefs.Save();
            return;
        }
        long gained = (now - ReadSince()) / SECONDS_PER_HEART;
        if (gained <= 0) return;
        int refilled = (int)Math.Min(MenuPlayerProgress.MaxLives, lives + gained);
        PlayerPrefs.SetInt(LIVES_KEY, refilled);
        if (refilled >= MenuPlayerProgress.MaxLives) PlayerPrefs.DeleteKey(SINCE_KEY);
        else WriteSince(ReadSince() + gained * SECONDS_PER_HEART);
        PlayerPrefs.Save();
    }

    // PlayerPrefs has no 64-bit number, so the time is kept as text.
    private static long ReadSince()
    {
        return long.Parse(PlayerPrefs.GetString(SINCE_KEY), CultureInfo.InvariantCulture);
    }

    private static void WriteSince(long seconds)
    {
        PlayerPrefs.SetString(SINCE_KEY, seconds.ToString(CultureInfo.InvariantCulture));
    }
}
