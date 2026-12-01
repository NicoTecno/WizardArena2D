using UnityEngine;

namespace Game.Rooms
{
    public class RoomTrigger : MonoBehaviour
    {
        private RoomController parentRoom;

        public void Initialize(RoomController room)
        {
            parentRoom = room;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                parentRoom?.OnPlayerEnter();
            }
        }
    }
}