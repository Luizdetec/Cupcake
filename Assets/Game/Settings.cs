using UnityEngine;

namespace Mare
{
    public sealed class Settings
    {
        bool highContrast = PlayerPrefs.GetInt("highContrast", 0) != 0;
        bool reduceMotion = PlayerPrefs.GetInt("shake", 1) == 0;
        bool reduceFlashes = PlayerPrefs.GetInt("reduceFlashes", 0) != 0;
        bool extraDodgeTime = PlayerPrefs.GetInt("extraDodgeTime", 0) != 0;
        bool autoAim = PlayerPrefs.GetInt("autoAim", 0) != 0;
        int music = PlayerPrefs.GetInt("music", 6);
        int effects = PlayerPrefs.GetInt("effects", 8);
        public event System.Action Changed;
        // Checks flip options on the live game without overwriting the ones the player saved.
        public bool Persist { get; set; } = true;

        public bool HighContrast { get => highContrast; set { highContrast = value; Save("highContrast", value ? 1 : 0); } }
        public bool ReduceMotion { get => reduceMotion; set { reduceMotion = value; Save("shake", value ? 0 : 1); } }
        public bool ReduceFlashes { get => reduceFlashes; set { reduceFlashes = value; Save("reduceFlashes", value ? 1 : 0); } }
        public bool ExtraDodgeTime { get => extraDodgeTime; set { extraDodgeTime = value; Save("extraDodgeTime", value ? 1 : 0); } }
        public bool AutoAim { get => autoAim; set { autoAim = value; Save("autoAim", value ? 1 : 0); } }
        public int Music { get => music; set { music = value; Save("music", value); } }
        public int Effects { get => effects; set { effects = value; Save("effects", value); } }

        void Save(string key, int value)
        {
            if (Persist)
            {
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
        }
    }
}
