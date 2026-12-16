using UnityEngine;

namespace CumillaCity.Player
{
    public enum CumillaOutfit
    {
        BunnySuit,
        TattooStreet,
        WhitePlaid,
        ArifCasual
    }

    public class OutfitManager : MonoBehaviour
    {
        public GameObject BunnySuit;
        public GameObject TattooStreet;
        public GameObject WhitePlaid;
        public GameObject ArifCasual;
        public CumillaOutfit Current { get; private set; }

        private void Start()
        {
            SetOutfit((CumillaOutfit)PlayerPrefs.GetInt("cumilla_outfit", 0));
        }

        public void NextOutfit()
        {
            SetOutfit((CumillaOutfit)(((int)Current + 1) % 4));
        }

        public void SetOutfit(CumillaOutfit outfit)
        {
            Current = outfit;
            if (BunnySuit) BunnySuit.SetActive(outfit == CumillaOutfit.BunnySuit);
            if (TattooStreet) TattooStreet.SetActive(outfit == CumillaOutfit.TattooStreet);
            if (WhitePlaid) WhitePlaid.SetActive(outfit == CumillaOutfit.WhitePlaid);
            if (ArifCasual) ArifCasual.SetActive(outfit == CumillaOutfit.ArifCasual);
            PlayerPrefs.SetInt("cumilla_outfit", (int)outfit);
            PlayerPrefs.Save();
        }
    }
}
