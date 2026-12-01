using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Core
{
    /// <summary>
    /// Único lugar desde donde se cambia de escena: fundido a negro, guardado y carga.
    /// Se crea solo la primera vez que se usa; no hay que ponerlo en ninguna escena.
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        // Los nombres de escena se escriben una sola vez, acá
        public const string HubScene = "Scene_Hub";
        public const string DungeonScene = "SampleScene";
        public const string MenuScene = "Scene_MainMenu";

        private const float FadeTime = 0.25f;

        private static SceneFlow instance;

        private CanvasGroup group;

        public static bool IsLoading { get; private set; }

        public static void LoadHub()
        {
            Load(HubScene);
        }

        public static void LoadMenu()
        {
            Load(MenuScene);
        }

        public static void Load(string sceneName)
        {
            if (IsLoading) return; // ya hay un viaje en curso

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"SceneFlow: la escena '{sceneName}' no existe o falta en Build Settings.");
                return;
            }

            if (instance == null) instance = Create();

            IsLoading = true;
            instance.StartCoroutine(instance.Transition(sceneName));
        }

        private static SceneFlow Create()
        {
            GameObject go = new GameObject("SceneFlow");
            DontDestroyOnLoad(go);

            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2000; // por encima de la pantalla de muerte
            go.AddComponent<GraphicRaycaster>();

            SceneFlow flow = go.AddComponent<SceneFlow>();
            flow.group = go.AddComponent<CanvasGroup>();
            flow.group.alpha = 0f;
            flow.group.blocksRaycasts = false;

            Image image = new GameObject("Fade", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(go.transform, false);
            image.color = Color.black;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;

            return flow;
        }

        private IEnumerator Transition(string sceneName)
        {
            PlayerControlLock.Lock(this);
            group.blocksRaycasts = true;

            yield return Fade(1f);

            GameState.Save();
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(sceneName);

            yield return Fade(0f);

            group.blocksRaycasts = false;
            PlayerControlLock.Unlock(this);
            IsLoading = false;
        }

        // Usa tiempo sin escala: funciona también con el juego en pausa
        private IEnumerator Fade(float target)
        {
            float start = group.alpha;
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, t / FadeTime);
                yield return null;
            }
            group.alpha = target;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
            IsLoading = false;
        }
    }
}
