using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CumillaCity.UI
{
    public class GameHud : MonoBehaviour
    {
        [Header("Player")]
        public TMP_Text PlayerNameText;
        public TMP_Text LevelText;
        public Image XpBar;
        public TMP_Text MoneyText;

        [Header("Mission")]
        public TMP_Text MissionTitleText;
        public TMP_Text MissionObjectiveText;
        public TMP_Text MissionDistanceText;
        public Transform MissionTarget;
        public Transform Player;

        [Header("Wanted")]
        public Image[] WantedStars;
        public Color WantedOn = new Color(0.25f, 0.65f, 1f);
        public Color WantedOff = new Color(0.18f, 0.20f, 0.24f, 0.85f);

        public void SetPlayer(string playerName, int level, float xp01, int money)
        {
            if (PlayerNameText) PlayerNameText.text = playerName;
            if (LevelText) LevelText.text = "Lv. " + level;
            if (XpBar) XpBar.fillAmount = Mathf.Clamp01(xp01);
            if (MoneyText) MoneyText.text = "$ " + money.ToString("N0");
        }

        public void SetMission(string title, string objective)
        {
            if (MissionTitleText) MissionTitleText.text = title;
            if (MissionObjectiveText) MissionObjectiveText.text = objective;
        }

        public void SetWanted(int stars)
        {
            if (WantedStars == null) return;
            for (int i = 0; i < WantedStars.Length; i++)
                if (WantedStars[i]) WantedStars[i].color = i < stars ? WantedOn : WantedOff;
        }

        private void Update()
        {
            if (MissionDistanceText && MissionTarget && Player)
            {
                float metres = Vector3.Distance(Player.position, MissionTarget.position);
                MissionDistanceText.text = "( " + Mathf.RoundToInt(metres) + " m )";
            }
        }
    }
}
