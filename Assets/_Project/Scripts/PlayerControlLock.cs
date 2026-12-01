using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bloqueo de ataque y dash (diálogos, pantalla de muerte y futuras ventanas).
/// Quien abre una ventana llama a Lock(this) y al cerrarla a Unlock(this).
/// </summary>
public static class PlayerControlLock
{
    private static readonly HashSet<Object> owners = new HashSet<Object>();
    private static int releasedFrame = -1;

    // También cuenta el frame en que se liberó: así la tecla que cierra un diálogo no dispara un dash
    public static bool IsLocked => owners.Count > 0 || Time.frameCount <= releasedFrame;

    public static void Lock(Object owner)
    {
        owners.Add(owner);
    }

    public static void Unlock(Object owner)
    {
        if (owners.Remove(owner) && owners.Count == 0)
        {
            releasedFrame = Time.frameCount;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        owners.Clear();
        releasedFrame = -1;
    }
}
