using UnityEngine;
using UnityEngine.UI;

public sealed class CombatHud : MonoBehaviour
{
    [SerializeField] private MikuCharacter player;
    [SerializeField] private Canvas hud;
    [SerializeField] private Image health;
    [SerializeField] private Image ultimate;
    [SerializeField] private Text ultimateKey;
    [SerializeField] private Image[] skillIcons;
    [SerializeField] private Text[] cooldownLabels;

    private static readonly Color Ready = new Color32(105, 221, 208, 255);
    private static readonly Color Unavailable = new Color32(137, 151, 164, 255);
    private readonly int[] lastSeconds = { -1, -1, -1 };

    private void LateUpdate()
    {
        hud.enabled = !FinalBlowClock.Active && player.isActiveAndEnabled && !player.IsInRoom && player.playerState != PlayerState.Cutscene;
        if (!hud.enabled) return;

        health.fillAmount = player.HealthFraction;
        ultimate.fillAmount = player.UltimateFraction;
        ultimateKey.color = player.UltimateAvailable ? Ready : Unavailable;
        for (int i = 0; i < skillIcons.Length; ++i)
        {
            float remaining = player.SkillCooldownRemaining(i);
            bool missing = float.IsPositiveInfinity(remaining);
            int seconds = missing ? 0 : Mathf.CeilToInt(remaining);
            skillIcons[i].color = !missing && seconds == 0 && player.SkillInputAvailable ? Color.white : Unavailable;
            if (seconds == lastSeconds[i]) continue;
            lastSeconds[i] = seconds;
            cooldownLabels[i].text = seconds > 0 ? seconds.ToString() : string.Empty;
        }
    }
}
