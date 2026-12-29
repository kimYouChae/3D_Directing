using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Miku Basic Combo")]
public sealed class MikuBasicCombo : ScriptableObject
{
    [Serializable]
    public struct Recoil
    {
        [Min(0f)] public float distanceMeters;
        [Min(.001f)] public float outSeconds;
        [Min(.001f)] public float returnSeconds;
    }

    [Serializable]
    public class Hit
    {
        [Header("Animation (normalized time)")]
        [Range(0, 1)] public float hitStart = .2f;
        [Range(0, 1)] public float hitEnd = .7f;
        [Range(0, 1)] public float comboInputStart = .35f;
        [Range(0, 1)] public float comboTransition = .8f;
        [Header("Approach (surface gap and normalized foot timing)")]
        [Min(0f)] public float surfaceReach = .1f;
        [Range(0f, 1f)] public float stepStart = .1f;
        [Range(0f, 1f)] public float stepEnd = .4f;

        [Header("Hit stop (real seconds)")]
        [Min(0)] public float hitStopSeconds;
        [Range(0f, 1f)] public float hitStopTimeScale;
        public Recoil recoil = new Recoil { distanceMeters = .15f, outSeconds = .05f, returnSeconds = .13f };
    }

    [SerializeField] private Hit first = new Hit();
    [SerializeField] private Hit second = new Hit();
    [SerializeField] private Hit third = new Hit();
    [Tooltip("Normalized third-hit progress when the screen starts brightening.")]
    [SerializeField, Range(0f, 1f)] private float thirdHitBrightenStart = 0.06f;
    [Tooltip("Peak black overlay opacity on the third hit.")]
    [SerializeField, Range(0f, 1f)] private float thirdHitDarkness = 0.5f;
    [Tooltip("Fraction of the third hit duration used to close the screen split.")]
    [SerializeField, Range(0f, 1f)] private float thirdHitSplitReturnFraction = .09f;
    public float ThirdHitSplitReturnFraction => thirdHitSplitReturnFraction;
    public float ThirdHitDarkness => thirdHitDarkness;
    public float ThirdHitBrightenStart => thirdHitBrightenStart;


    public Hit GetHit(AttackStep step) => step switch
    {
        AttackStep.First => first,
        AttackStep.Second => second,
        AttackStep.Third => third,
        _ => throw new ArgumentOutOfRangeException(nameof(step))
    };
}
