using UnityEngine;

namespace Game.Core
{
    /// <summary>Va en cada fuente de música: aplica el volumen elegido sobre el volumen original.</summary>
    public class MusicSource : MonoBehaviour
    {
        private AudioSource source;
        private float baseVolume;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        private void Update()
        {
            source.volume = baseVolume * GameAudio.MusicVolume;
        }
    }
}
