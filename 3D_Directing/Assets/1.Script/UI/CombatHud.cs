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

    private Text hitLabel;
    private static readonly string[] HitLabels = { "", "1타", "2타", "3타" };

    private void Start()
    {
        hitLabel = new GameObject("Attack Hit Number", typeof(RectTransform)).AddComponent<Text>();
        var rect = hitLabel.rectTransform;
        rect.SetParent(hud.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .6f);
        rect.sizeDelta = new Vector2(150, 55);
        hitLabel.font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
        hitLabel.fontSize = 32;
        hitLabel.alignment = TextAnchor.MiddleCenter;
        hitLabel.raycastTarget = false;
        hitLabel.gameObject.AddComponent<Shadow>();
    }

    private void LateUpdate()
    {
        hud.enabled = !FinalBlowClock.Active && player.isActiveAndEnabled && !player.IsInRoom && player.playerState != PlayerState.Cutscene;
        if (!hud.enabled) return;

        var feedback = player.HitFeedback;
        hitLabel.enabled = feedback.LastHitNumber > 0 && Time.unscaledTime - feedback.LastAttackHitAt < .85f;
        if (hitLabel.enabled)
        {
            hitLabel.text = HitLabels[feedback.LastHitNumber];
            hitLabel.color = feedback.LastHitNumber == 3 ? new Color32(255, 210, 112, 255) : Color.white;
        }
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
