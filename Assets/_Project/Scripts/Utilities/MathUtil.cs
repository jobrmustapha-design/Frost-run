using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Petits helpers mathématiques sans allocation.</summary>
    public static class MathUtil
    {
        public static float Clamp01(float value) { return Mathf.Clamp01(value); }

        public static float Lerp(float a, float b, float t) { return Mathf.Lerp(a, b, t); }

        public static float InverseLerp(float a, float b, float value) { return Mathf.InverseLerp(a, b, value); }

        /// <summary>Remappe value de [inMin,inMax] vers [outMin,outMax] (borné).</summary>
        public static float Remap(float value, float inMin, float inMax, float outMin, float outMax)
        {
            return Mathf.Lerp(outMin, outMax, Mathf.InverseLerp(inMin, inMax, value));
        }

        /// <summary>
        /// Lissage exponentiel indépendant du framerate (suivi caméra, voies...).
        /// lambda ~ vitesse de rattrapage : 5 = doux, 12 = vif.
        /// </summary>
        public static float Damp(float current, float target, float lambda, float deltaTime)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * deltaTime));
        }

        public static Vector3 Damp(Vector3 current, Vector3 target, float lambda, float deltaTime)
        {
            return Vector3.Lerp(current, target, 1f - Mathf.Exp(-lambda * deltaTime));
        }

        public static float SmoothDamp(float current, float target, ref float velocity,
            float smoothTime, float deltaTime)
        {
            return Mathf.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
        }

        public static Vector3 SmoothDamp(Vector3 current, Vector3 target, ref Vector3 velocity,
            float smoothTime, float deltaTime)
        {
            return Vector3.SmoothDamp(current, target, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
        }

        /// <summary>Angle ramené dans [-180, 180].</summary>
        public static float WrapAngle(float angle)
        {
            return Mathf.DeltaAngle(0f, angle);
        }

        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseInOutSine(float t)
        {
            t = Mathf.Clamp01(t);
            return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
        }

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float inv = t - 1f;
            return 1f + c3 * inv * inv * inv + c1 * inv * inv;
        }
    }
}
