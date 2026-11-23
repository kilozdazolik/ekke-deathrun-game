using UnityEngine;

namespace Deathrun
{
    // A játékos beállítása: kikapcsolva a halott futó egyben marad, és nincs vér.
    // Csak a megjelenítést érinti, ezért gépenként más is lehet.
    public static class GoreSettings
    {
        private const string Key = "gore";

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
