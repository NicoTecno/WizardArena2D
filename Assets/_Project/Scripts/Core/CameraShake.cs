using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Sacudida de cámara. Va en la Main Camera (la agrega sola el arranque del juego) y corre después de Cinemachine,
    /// así que suma el temblor encima de la posición que calculó.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class CameraShake : MonoBehaviour
    {
        private static float strength;
        private static float duration;
        private static float age;

        private Vector3 appliedPosition;
        private Vector3 appliedOffset;
        private bool hasApplied;

        /// <summary>strength = desplazamiento máximo en unidades; duration en segundos.</summary>
        public static void Shake(float shakeStrength, float shakeDuration)
        {
            // Una sacudida nueva solo reemplaza a la actual si es más fuerte que lo que le queda
            float remaining = duration <= 0f ? 0f : strength * Mathf.Clamp01(1f - age / duration);
            if (shakeStrength < remaining) return;

            strength = shakeStrength;
            duration = shakeDuration;
            age = 0f;
        }

        private void LateUpdate()
        {
            // Si Cinemachine no movió la cámara este cuadro, primero se deshace el temblor anterior
            Vector3 position = transform.position;
            if (hasApplied && position == appliedPosition) position -= appliedOffset;

            appliedOffset = Vector3.zero;
            if (duration > 0f && age < duration)
            {
                age += Time.unscaledDeltaTime;
                float falloff = Mathf.Clamp01(1f - age / duration);
                Vector2 random = Random.insideUnitCircle * (strength * falloff);
                appliedOffset = new Vector3(random.x, random.y, 0f);
            }

            transform.position = position + appliedOffset;
            appliedPosition = transform.position;
            hasApplied = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            strength = duration = age = 0f;
        }
    }
}
