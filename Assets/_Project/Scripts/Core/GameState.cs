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
        public const int MaxSpellLevel = 3;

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

        // ------------------------------------------------------------ hechizos

        public static ElementType SelectedSpell
        {
            get => Data.selectedSpell;
            set => Data.selectedSpell = value;
        }

        /// <summary>Compra un hechizo con oro. Queda sin activar (nivel 0).</summary>
        public static bool TryBuySpell(ElementType element, int goldCost)
        {
            SpellProgress spell = GetSpell(element);
            if (spell.owned || goldCost < 0 || Data.gold < goldCost) return false;

            Data.gold -= goldCost;
            spell.owned = true;
            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Entrega un hechizo exclusivo (pergamino de sala secreta). Devuelve false si ya se tenía.</summary>
        public static bool UnlockSpell(ElementType element)
        {
            SpellProgress spell = GetSpell(element);
            if (spell.owned) return false;

            spell.owned = true;
            spell.level = Mathf.Max(spell.level, 1);
            Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Activa (nivel 1) o sube de nivel un hechizo comprado, pagando con EXP.</summary>
        public static bool TryUpgradeSpell(ElementType element, int experienceCost)
        {
            SpellProgress spell = GetSpell(element);
            if (!spell.owned || spell.level >= MaxSpellLevel) return false;
            if (experienceCost < 0 || Data.experience < experienceCost) return false;

            Data.experience -= experienceCost;
            spell.level++;
            Save();
            Changed?.Invoke();
            return true;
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

            // El Fuego es el hechizo inicial: siempre disponible
            SpellProgress fire = GetSpell(ElementType.Fire);
            fire.owned = true;
            fire.level = Mathf.Clamp(fire.level, 1, MaxSpellLevel);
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
