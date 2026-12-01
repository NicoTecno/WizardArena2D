using Game.UI;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// Sala sin enemigos (tesoro, secreta...). Con un trigger que cubre la sala, avisa la primera vez que entra el jugador.
    /// Los cofres y pergaminos son objetos aparte dentro de la sala.
    /// </summary>
    public class SpecialRoom : MonoBehaviour
    {
        [SerializeField] private string discoveryMessage = "¡Sala secreta!";

        private bool found;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (found || !other.CompareTag("Player")) return;

            found = true;
            if (!string.IsNullOrEmpty(discoveryMessage)) PlayerHUD.Notify(discoveryMessage);
        }
    }
}
