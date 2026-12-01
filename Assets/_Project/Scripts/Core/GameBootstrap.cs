using Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>
    /// Prepara cada escena sin tener que tocarla a mano: agrega la sacudida a la cámara, aplica el volumen de la música
    /// y asegura el menú de pausa.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded += (scene, mode) => Prepare();
            Prepare();
            PauseMenu.Ensure();
        }

        private static void Prepare()
        {
            Camera camera = Camera.main;
            if (camera != null && camera.GetComponent<CameraShake>() == null) camera.gameObject.AddComponent<CameraShake>();

            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source.loop && source.playOnAwake && source.GetComponent<MusicSource>() == null)
                {
                    source.gameObject.AddComponent<MusicSource>();
                }
            }
        }
    }
}
