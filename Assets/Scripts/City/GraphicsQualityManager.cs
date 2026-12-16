using UnityEngine;

namespace CumillaCity.City
{
    public enum CumillaQuality { Low, Medium, High, Ultra, ExperimentalExtreme }

    public class GraphicsQualityManager : MonoBehaviour
    {
        public CumillaQuality Current { get; private set; } = CumillaQuality.High;

        private void Start()
        {
            SetQuality((CumillaQuality)PlayerPrefs.GetInt("cumilla_quality", (int)CumillaQuality.High));
        }

        public void SetQuality(CumillaQuality quality)
        {
            Current = quality;
            switch (quality)
            {
                case CumillaQuality.Low:
                    QualitySettings.shadowDistance = 45f;
                    QualitySettings.lodBias = 0.7f;
                    Application.targetFrameRate = 60;
                    break;
                case CumillaQuality.Medium:
                    QualitySettings.shadowDistance = 75f;
                    QualitySettings.lodBias = 1f;
                    Application.targetFrameRate = 60;
                    break;
                case CumillaQuality.High:
                    QualitySettings.shadowDistance = 110f;
                    QualitySettings.lodBias = 1.35f;
                    Application.targetFrameRate = 60;
                    break;
                case CumillaQuality.Ultra:
                    QualitySettings.shadowDistance = 150f;
                    QualitySettings.lodBias = 1.8f;
                    Application.targetFrameRate = 60;
                    break;
                case CumillaQuality.ExperimentalExtreme:
                    QualitySettings.shadowDistance = 200f;
                    QualitySettings.lodBias = 2.4f;
                    Application.targetFrameRate = 60;
                    break;
            }
            PlayerPrefs.SetInt("cumilla_quality", (int)quality);
            PlayerPrefs.Save();
        }
    }
}
