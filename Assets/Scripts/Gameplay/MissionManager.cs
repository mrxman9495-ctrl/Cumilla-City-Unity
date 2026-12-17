using UnityEngine;
using UnityEngine.Events;
using TMPro;

/// <summary>Trigger-driven mission chain with HUD objective text and simple reward.</summary>
public class MissionManager : MonoBehaviour
{
    [System.Serializable] public class Mission { public string title="Mission"; public string objective="Reach the marker"; public int cashReward=250; }
    public Mission[] missions;
    public TMP_Text objectiveLabel;
    public UnityEvent<int> onMissionComplete;
    int current; bool active;
    public int CurrentMission=>current;
    void Start(){BeginMission(0);}
    public void BeginMission(int index){
        if(missions==null||missions.Length==0){SetText("Free roam");return;}
        current=Mathf.Clamp(index,0,missions.Length-1);active=true;
        SetText(missions[current].title+"\n"+missions[current].objective);
    }
    public void CompleteCurrent(){
        if(!active||missions==null||missions.Length==0)return;
        active=false;onMissionComplete?.Invoke(missions[current].cashReward);
        SetText("MISSION COMPLETE  +$"+missions[current].cashReward);
    }
    public void AdvanceMission(){if(missions==null||missions.Length==0)return;BeginMission((current+1)%missions.Length);}
    void SetText(string value){if(objectiveLabel)objectiveLabel.text=value;}
    void OnTriggerEnter(Collider other){if(other.CompareTag("Player")&&active)CompleteCurrent();}
}
