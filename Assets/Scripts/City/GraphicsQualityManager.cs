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
            // Pass 3: shadows, AA, textures, lights scale with quality.
            switch (quality)
            {
                case CumillaQuality.Low:
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowCascades = 1;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.globalTextureMipmapLimit = 2;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    break;
                case CumillaQuality.Medium:
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;
                case CumillaQuality.High:
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;
                default: // Ultra / ExperimentalExtreme
                    QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 8;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.pixelLightCount = 8;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;
            }
            PlayerPrefs.SetInt("cumilla_quality", (int)quality);
            PlayerPrefs.Save();
        }
    }
}
