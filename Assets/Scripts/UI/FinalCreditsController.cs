using StarDrifter.Audio;
using StarDrifter.Core;
using TMPro;
using UnityEngine;

namespace StarDrifter.UI
{
    /// <summary>
    /// Controls the Final Sky / Credits screen shown after completing Level 10.
    /// </summary>
    public sealed class FinalCreditsController : MonoBehaviour
    {
        [SerializeField] private TMP_Text starsEarnedText;

        private void Start()
        {
            GameManager gm = GameManager.EnsureInstance();
            if (starsEarnedText != null)
            {
                int total = gm.SaveData.GetTotalStars();
                int max = gm.GetTotalLevels() * 3;
                starsEarnedText.text = $"Constellation Stars Earned: {total} / {max}";
            }
        }

        public void OnLevelMapClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadLevelMap();
        }

        public void OnMainMenuClicked()
        {
            AudioManager.EnsureInstance().PlayUiClick();
            GameManager.EnsureInstance().LoadMainMenu();
        }
    }
}
