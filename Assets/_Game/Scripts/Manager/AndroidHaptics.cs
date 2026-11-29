using UnityEngine;

public enum HapticStrength
{
    Light,
    Medium,
    Heavy
}

// A short tap from the phone's vibrator instead of Unity's long buzz.
public static class AndroidHaptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    // The first Android version with VibrationEffect (length and strength per tap).
    private const int EFFECT_SDK = 26;
    private static AndroidJavaObject vibrator;
    private static int sdk;

    public static void Play(HapticStrength strength)
    {
        // Looked up on first use, then kept for the life of the app.
        if (vibrator == null) Connect();
        if (sdk < EFFECT_SDK)
        {
            // Older phones only have the long buzz. This call also makes Unity request
            // the VIBRATE permission.
            Handheld.Vibrate();
            return;
        }
        long milliseconds = strength == HapticStrength.Light ? 18L
            : strength == HapticStrength.Medium ? 35L : 70L;
        int amplitude = strength == HapticStrength.Light ? 70
            : strength == HapticStrength.Medium ? 150 : 255;
        using (AndroidJavaClass effects = new AndroidJavaClass("android.os.VibrationEffect"))
        using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>(
            "createOneShot", milliseconds, amplitude))
        {
            vibrator.Call("vibrate", effect);
        }
    }

    private static void Connect()
    {
        using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            sdk = version.GetStatic<int>("SDK_INT");
        using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
    }
#endif
}
