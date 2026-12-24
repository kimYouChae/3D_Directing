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

    private Text hitLabel, uppercutOption, attackOption;
    private GameObject choicePanel;
    private RectTransform timerFill;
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

        var panel = new GameObject("Second Hit Options", typeof(RectTransform), typeof(Image));
        choicePanel = panel;
        var root = (RectTransform)panel.transform;
        root.SetParent(hud.transform, false);
        root.anchorMin = root.anchorMax = new Vector2(.5f, .24f);
        root.sizeDelta = new Vector2(410, 52);
        var background = panel.GetComponent<Image>();
        background.color = new Color(.03f, .07f, .10f, .9f);
        background.raycastTarget = false;
        uppercutOption = MakeOption(root, .25f, "[2] 어퍼컷");
        attackOption = MakeOption(root, .75f, "[좌클릭] 3타");
        var bar = new GameObject("Time Remaining", typeof(RectTransform), typeof(Image));
        timerFill = (RectTransform)bar.transform;
        timerFill.SetParent(root, false);
        timerFill.anchorMin = Vector2.zero;
        timerFill.anchorMax = Vector2.right;
        timerFill.pivot = Vector2.zero;
        timerFill.sizeDelta = new Vector2(0, 4);
        bar.GetComponent<Image>().color = Ready;
        bar.GetComponent<Image>().raycastTarget = false;
        panel.SetActive(false);
    }

    private Text MakeOption(RectTransform root, float x, string caption)
    {
        var label = new GameObject(caption, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(root, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(x, .5f);
        label.rectTransform.sizeDelta = new Vector2(202, 44);
        label.font = hitLabel.font;
        label.fontSize = 22;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = caption;
        return label;
    }

    private void LateUpdate()
    {
        hud.enabled = !FinalBlowClock.Active && player.isActiveAndEnabled && !player.IsInRoom && player.playerState != PlayerState.Cutscene;
        if (!hud.enabled) return;

        var feedback = player.HitFeedback;
        bool choosing = feedback.SecondHitWindow && player.playerState == PlayerState.Attacking;
        if (choicePanel.activeSelf != choosing) choicePanel.SetActive(choosing);
        if (choosing)
        {
            timerFill.anchorMax = new Vector2(feedback.ChoiceRemaining, 0);
            uppercutOption.text = player.UppercutReady ? "[2] 어퍼컷" : "[2] 재사용 대기";
            uppercutOption.color = player.UppercutReady ? Color.white : Unavailable;
            attackOption.color = Color.white;
        }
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
