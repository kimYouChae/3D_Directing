using UnityEngine;

// Gameplay systems can keep updating their requested scale while the finisher owns the clock.
public static class FinalBlowClock
{
    public static bool Active { get; private set; }
    static float gameplayScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { Active = false; gameplayScale = 1f; }

    public static void SetGameplayScale(float value)
    {
        gameplayScale = value;
        if (!Active) Time.timeScale = value;
    }

    public static void Begin()
    {
        gameplayScale = Time.timeScale;
        Active = true;
        Time.timeScale = 0f;
    }

    public static void Recover(float progress)
    {
        Time.timeScale = Mathf.Lerp(.3f, gameplayScale, Mathf.SmoothStep(0, 1, progress));
    }

    public static void End()
    {
        if (!Active) return;
        Active = false;
        Time.timeScale = gameplayScale;
    }
}
