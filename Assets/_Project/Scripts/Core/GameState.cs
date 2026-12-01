using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Estado persistente de la partida. Vive fuera de las escenas, así que se conserva al cambiar de una a otra,
    /// y se guarda en un archivo JSON para conservarlo al cerrar el juego.
    /// </summary>
    public static class GameState
    {
        private const string FileName = "save.json";

        private static SaveData data;

        /// <summary>Se dispara cuando cambia algún dato (para actualizar la interfaz).</summary>
        public static event Action Changed;

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static int Gold => Data.gold;
        public static int Experience => Data.experience;
        public static int HighestLevelCompleted => Data.highestLevelCompleted;
        public static int Deaths => Data.deaths;

        private static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        // ------------------------------------------------------------ recursos

        public static void AddGold(int amount)
        {
            if (amount <= 0) return;
            Data.gold += amount;
            Changed?.Invoke();
        }

        public static bool TrySpendGold(int amount)
        {
            if (amount < 0 || Data.gold < amount) return false;
            Data.gold -= amount;
            Save();
            Changed?.Invoke();
            return true;
        }

        public static void AddExperience(int amount)
        {
            if (amount <= 0) return;
            Data.experience += amount;
            Changed?.Invoke();
        }

        public static bool TrySpendExperience(int amount)
        {
            if (amount < 0 || Data.experience < amount) return false;
            Data.experience -= amount;
            Save();
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------ progreso

        public static void RegisterDeath()
        {
            Data.deaths++;
            Save();
            Changed?.Invoke();
        }

        public static void RegisterLevelCompleted(int level)
        {
            Data.highestLevelCompleted = Mathf.Max(Data.highestLevelCompleted, level);
            Save();
            Changed?.Invoke();
        }

        /// <summary>Progreso de un hechizo (lo crea sin comprar si todavía no existe).</summary>
        public static SpellProgress GetSpell(ElementType element)
        {
            SpellProgress spell = Data.spells.Find(s => s.element == element);
            if (spell == null)
            {
                spell = new SpellProgress { element = element };
                Data.spells.Add(spell);
            }
            return spell;
        }

        // ------------------------------------------------------------ archivo

        public static void Save()
        {
            if (data == null) return;

            try
            {
                // Primero se escribe un temporal: si el juego se cierra en medio, el guardado anterior sigue sano
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));

                if (File.Exists(SavePath)) File.Replace(temp, SavePath, null);
                else File.Move(temp, SavePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError("No se pudo guardar la partida: " + e.Message);
            }
        }

        public static void Load()
        {
            data = null;

            if (File.Exists(SavePath))
            {
                try
                {
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                }
                catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning("El archivo de guardado está dañado, se guarda una copia y se empieza de cero: " + e.Message);
                    File.Copy(SavePath, SavePath + ".corrupto", true);
                }
            }

            if (data == null) data = SaveData.CreateNew();
        }

        public static void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            data = SaveData.CreateNew();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            data = null;
            Changed = null;
            Application.quitting -= Save;
            Application.quitting += Save;
        }
    }
}
