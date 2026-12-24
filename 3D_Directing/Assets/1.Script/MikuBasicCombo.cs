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
        [Header("Hit stop (real seconds)")]
        [Min(0)] public float hitStopSeconds;
        public Recoil recoil = new Recoil { distanceMeters = .15f, outSeconds = .05f, returnSeconds = .13f };
    }

    [SerializeField, Range(0, 1)] private float hitStopTimeScale;
    [SerializeField] private Hit first = new Hit();
    [SerializeField] private Hit second = new Hit();
    [SerializeField] private Hit third = new Hit();
    public float HitStopTimeScale => hitStopTimeScale;
    public Hit GetHit(AttackStep step) => step switch
    {
        AttackStep.First => first,
        AttackStep.Second => second,
        AttackStep.Third => third,
        _ => throw new ArgumentOutOfRangeException(nameof(step))
    };
}
