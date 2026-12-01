using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Estado de un hechizo dentro de la partida (lo usará la tienda de la Etapa 3).</summary>
    [Serializable]
    public class SpellProgress
    {
        public ElementType element;
        public bool owned;
        public int level; // 0 = sin activar, 1 a 3 = nivel
    }

    /// <summary>
    /// Todo lo que se escribe en el archivo de guardado.
    /// Para agregar datos: sumar un campo con un valor inicial. Los archivos viejos siguen cargando.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int gold;
        public int experience;
        public int highestLevelCompleted;
        public int deaths;
        public ElementType selectedSpell = ElementType.Fire;
        public List<SpellProgress> spells = new List<SpellProgress>();

        public static SaveData CreateNew()
        {
            SaveData data = new SaveData();
            data.spells.Add(new SpellProgress { element = ElementType.Fire, owned = true, level = 1 });
            return data;
        }
    }
}
