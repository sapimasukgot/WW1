using UnityEngine;

namespace WW1GrandStrategy.Core
{
    /// <summary>
    /// Menyimpan konteks sesi permainan antar-scene (MainMenu -> WorldMap -> TacticalClash).
    /// </summary>
    public class GameSessionContext : MonoBehaviour
    {
        public static GameSessionContext Instance { get; private set; }

        public string PlayerCountryId { get; set; } = "GER";
        public bool IsCountrySelected { get; set; }
        public bool CampaignStarted { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void ResetForNewCampaign()
        {
            IsCountrySelected = false;
            CampaignStarted = false;
        }
    }
}
