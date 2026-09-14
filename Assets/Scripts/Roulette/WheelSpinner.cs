using System;
using System.Collections;
using UnityEngine;

public class WheelSpinner : MonoBehaviour
{
    public RectTransform dial;
    public RectTransform ball;
    public float spinDuration = 3.0f;
    public int minExtraTurns = 4;
    public int maxExtraTurns = 7;
    public AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Ball orbit (independent of the dial - spins the opposite way, then spirals in and bounces to a stop)")]
    public float pocketRadius = 175f;
    public float ballOuterRadius = 200f;
    public int minBallExtraTurns = 5;
    public int maxBallExtraTurns = 9;
    public float bounceAmplitude = 10f;
    public float bounceCycles = 4f;

    float totalRotation = 0f;
    bool spinning = false;

    static float NormalizeMod(float value, float mod) => ((value % mod) + mod) % mod;

    public bool IsSpinning => spinning;

    public void SpinTo(int number, Action onComplete) => SpinTo(number, spinDuration, onComplete);

    public void SpinTo(int number, float duration, Action onComplete)
    {
        if (spinning) return;
        StartCoroutine(SpinRoutine(number, duration, onComplete));
    }

    IEnumerator SpinRoutine(int number, float duration, Action onComplete)
    {
        spinning = true;

        int index = RouletteData.IndexOf(number);
        float segmentAngle = 360f / RouletteData.WheelOrder.Length;
        float placementAngle = index * segmentAngle; // clockwise angle from top when dial rotation = 0

        // Dial rotation is a standard CCW-positive Z rotation, so a peg's clockwise
        // screen angle equals placementAngle - rotationZ. We need that to land on 0
        // (the pointer, fixed at top), and we only ever spin the dial clockwise
        // (rotationZ decreasing) so the motion always reads as one consistent direction.
        float currentMod = NormalizeMod(totalRotation, 360f);
        float extraTurns = UnityEngine.Random.Range(minExtraTurns, maxExtraTurns + 1) * 360f;
        float adjust = NormalizeMod(currentMod - placementAngle, 360f);
        float delta = adjust + extraTurns;

        float startRotation = totalRotation;
        float endRotation = totalRotation - delta;

        // The ball rides on its own independent angle that always ends exactly at 0 (top,
        // under the pointer) at the same moment the dial stops - since the dial's math above
        // always brings the winning peg to that same spot, the ball visually drops right onto it.
        // A decreasing angle here moves counter-clockwise, i.e. against the dial's clockwise spin.
        float ballStartAngle = UnityEngine.Random.Range(minBallExtraTurns, maxBallExtraTurns + 1) * 360f;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);

            float eased = easing.Evaluate(p);
            float z = Mathf.Lerp(startRotation, endRotation, eased);
            dial.localRotation = Quaternion.Euler(0, 0, z);

            if (ball != null)
            {
                float ballEase = 1f - (1f - p) * (1f - p) * (1f - p); // ease-out cubic: fast start, decelerating
                float ballAngle = Mathf.Lerp(ballStartAngle, 0f, ballEase);

                float settleP = Mathf.Clamp01((p - 0.5f) / 0.5f); // radius only starts dropping halfway through
                float radius = Mathf.Lerp(ballOuterRadius, pocketRadius, settleP * settleP);
                float bounce = Mathf.Sin(settleP * Mathf.PI * bounceCycles) * bounceAmplitude * (1f - settleP);
                float ballRadius = radius + bounce;

                float rad = ballAngle * Mathf.Deg2Rad;
                ball.anchoredPosition = new Vector2(ballRadius * Mathf.Sin(rad), ballRadius * Mathf.Cos(rad));
            }

            yield return null;
        }

        dial.localRotation = Quaternion.Euler(0, 0, endRotation);
        if (ball != null) ball.anchoredPosition = new Vector2(0f, pocketRadius);
        totalRotation = endRotation;
        spinning = false;
        onComplete?.Invoke();
    }
}
