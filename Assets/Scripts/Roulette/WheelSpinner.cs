using System;
using System.Collections;
using UnityEngine;

public class WheelSpinner : MonoBehaviour
{
    public RectTransform dial;
    public float spinDuration = 3.0f;
    public int minExtraTurns = 4;
    public int maxExtraTurns = 7;
    public AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);

    float totalRotation = 0f;
    bool spinning = false;

    static float NormalizeMod(float value, float mod) => ((value % mod) + mod) % mod;

    public bool IsSpinning => spinning;

    public void SpinTo(int number, Action onComplete)
    {
        if (spinning) return;
        StartCoroutine(SpinRoutine(number, onComplete));
    }

    IEnumerator SpinRoutine(int number, Action onComplete)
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

        float t = 0f;
        while (t < spinDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / spinDuration);
            float eased = easing.Evaluate(p);
            float z = Mathf.Lerp(startRotation, endRotation, eased);
            dial.localRotation = Quaternion.Euler(0, 0, z);
            yield return null;
        }

        dial.localRotation = Quaternion.Euler(0, 0, endRotation);
        totalRotation = endRotation;
        spinning = false;
        onComplete?.Invoke();
    }
}
