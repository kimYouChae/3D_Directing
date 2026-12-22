using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
public sealed class ScreenWhiteOutController : MonoBehaviour
{
    Canvas overlay;
    CanvasGroup group;
    public void SetCoverage(float value)
    {
        if (!overlay) overlay = GetComponent<Canvas>();
        if (!group) group = GetComponent<CanvasGroup>();
        group.alpha = Mathf.Clamp01(value);
        overlay.enabled = value > 0;
    }
}
