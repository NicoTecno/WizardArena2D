using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// Puerta que queda cerrada hasta limpiar ciertas salas (por ejemplo, la entrada del jefe).
    /// Sirve para niveles con ramas: no importa por dónde se llegue, hay que haber limpiado las salas obligatorias.
    /// </summary>
    public class RoomGate : MonoBehaviour
    {
        [SerializeField] private List<RoomController> requiredRooms = new List<RoomController>();
        [SerializeField] private List<GameObject> doors = new List<GameObject>();

        private void Start()
        {
            SetDoors(true);
        }

        private void Update()
        {
            foreach (RoomController room in requiredRooms)
            {
                if (room != null && !room.IsCleared) return;
            }

            SetDoors(false);
            enabled = false;
        }

        private void SetDoors(bool closed)
        {
            foreach (GameObject door in doors)
            {
                if (door != null) door.SetActive(closed);
            }
        }
    }
}
