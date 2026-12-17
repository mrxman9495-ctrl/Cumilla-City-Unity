using UnityEngine;

/// <summary>Local device save for cash, position, health and mission progress.</summary>
public static class CumillaSaveSystem
{
    const string Prefix="CumillaCity.";
    public static void Save(Transform player,int cash,int health,int mission){
        if(player){PlayerPrefs.SetFloat(Prefix+"PX",player.position.x);PlayerPrefs.SetFloat(Prefix+"PY",player.position.y);PlayerPrefs.SetFloat(Prefix+"PZ",player.position.z);
            PlayerPrefs.SetFloat(Prefix+"RY",player.eulerAngles.y);}
        PlayerPrefs.SetInt(Prefix+"Cash",cash);PlayerPrefs.SetInt(Prefix+"Health",health);PlayerPrefs.SetInt(Prefix+"Mission",mission);
        PlayerPrefs.Save();
    }
    public static bool Load(Transform player,out int cash,out int health,out int mission){
        cash=PlayerPrefs.GetInt(Prefix+"Cash",0);health=PlayerPrefs.GetInt(Prefix+"Health",100);mission=PlayerPrefs.GetInt(Prefix+"Mission",0);
        if(!PlayerPrefs.HasKey(Prefix+"PX"))return false;
        if(player){player.position=new Vector3(PlayerPrefs.GetFloat(Prefix+"PX"),PlayerPrefs.GetFloat(Prefix+"PY"),PlayerPrefs.GetFloat(Prefix+"PZ"));player.rotation=Quaternion.Euler(0,PlayerPrefs.GetFloat(Prefix+"RY"),0);}
        return true;
    }
    public static void ResetSave(){PlayerPrefs.DeleteKey(Prefix+"PX");PlayerPrefs.DeleteKey(Prefix+"PY");PlayerPrefs.DeleteKey(Prefix+"PZ");PlayerPrefs.DeleteKey(Prefix+"RY");PlayerPrefs.DeleteKey(Prefix+"Cash");PlayerPrefs.DeleteKey(Prefix+"Health");PlayerPrefs.DeleteKey(Prefix+"Mission");PlayerPrefs.Save();}
}
