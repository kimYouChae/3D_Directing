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

    private Text hitLabel, timerText, cooldownText;
    private RawImage uppercutIcon;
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

        choicePanel = new GameObject("Second Hit Options", typeof(RectTransform));
        var root = (RectTransform)choicePanel.transform;
        root.SetParent(hud.transform, false);
        root.anchorMin = root.anchorMax = new Vector2(.5f, .17f);
        root.sizeDelta = new Vector2(620, 150);

        var art = Resources.Load<Texture2D>("SecondHitChoices");
        // Source rectangles use top-left pixel coordinates in the approved 2172 x 724 artwork.
        AddArt(root, art, "Timer track", new Rect(590, 283, 24, 110), Vector2.zero, new Vector2(355, 32));
        timerFill = AddArt(root, art, "Remaining time", new Rect(716, 314, 730, 49),
            Vector2.zero, new Vector2(355, 15)).rectTransform;
        uppercutIcon = AddArt(root, art, "Uppercut", new Rect(65, 110, 417, 503),
            new Vector2(-236, -7), new Vector2(122, 147));
        AddArt(root, art, "Third hit", new Rect(1693, 110, 418, 503),
            new Vector2(236, -7), new Vector2(122, 147));
        timerText = AddCaption(root, "Seconds remaining", new Vector2(0, -27), 20);
        cooldownText = AddCaption(root, "Uppercut cooldown", new Vector2(-236, -85), 15);
        cooldownText.text = "재사용 대기";
        choicePanel.SetActive(false);
    }

    private static RawImage AddArt(RectTransform parent, Texture2D texture, string name, Rect pixels,
        Vector2 position, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = position;
        image.texture = texture;
        image.uvRect = new Rect(pixels.x / 2172f, 1f - pixels.yMax / 724f,
            pixels.width / 2172f, pixels.height / 724f);
        image.raycastTarget = false;
        return image;
    }

    private Text AddCaption(RectTransform parent, string name, Vector2 position, int size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = new Vector2(140, 32);
        label.font = hitLabel.font;
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.gameObject.AddComponent<Shadow>();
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
            timerFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 355f * feedback.ChoiceRemaining);
            timerText.text = feedback.ChoiceSecondsRemaining.ToString("0.00") + " s";
            uppercutIcon.color = player.UppercutReady ? Color.white : Unavailable;
            cooldownText.enabled = !player.UppercutReady;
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
