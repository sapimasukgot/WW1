using UnityEngine;

namespace WW1GrandStrategy.Core
{
    /// <summary>
    /// Menyimpan konteks sesi permainan antar-scene (MainMenu -> WorldMap -> TacticalClash)
    /// serta memastikan build PC berjalan minimal pada resolusi HD/Full HD.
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

#if !UNITY_EDITOR
            if (Screen.width < 1280 || Screen.height < 720)
            {
                int w = Mathf.Max(1920, Display.main.systemWidth);
                int h = Mathf.Max(1080, Display.main.systemHeight);
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
#endif
        }

        public void ResetForNewCampaign()
        {
            IsCountrySelected = false;
            CampaignStarted = false;
        }
    }
}
