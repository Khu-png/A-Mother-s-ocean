using UnityEngine;

public static class VibrationSettings
{
    private const string EnabledKey = "VibrationEnabled";
    public static bool IsEnabled => PlayerPrefs.GetInt(EnabledKey, 1) == 1;

    public static void Toggle()
    {
        PlayerPrefs.SetInt(EnabledKey, IsEnabled ? 0 : 1);
        PlayerPrefs.Save();
        Vibrate(HapticStrength.Medium);
    }

    public static void Vibrate(HapticStrength strength = HapticStrength.Light)
    {
        if (!IsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptics.Play(strength);
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
