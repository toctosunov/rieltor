using UnityEngine;

/// <summary>
/// One piece of mess the player can clean by holding "interact" on it.
/// Progress is kept even if the player lets go and comes back later -
/// only a fully-held duration without ever starting over is NOT required,
/// which feels less punishing for a cleaning game than forcing a redo.
/// </summary>
public class DirtSpot : MonoBehaviour, IInteractable
{
    public float cleanDuration = 2f;

    private float _progress;
    public float ActionProgress => Mathf.Clamp01(_progress / Mathf.Max(0.001f, cleanDuration));
    private HouseConditionTracker _tracker;
    private int _index = -1;
    public int Index => _index;
    public bool Raised { get; private set; }
    Transform visual;
    string kind;
    public void Attach(string key,bool raised,float scale)
    {
        kind=key;Raised=raised;
        transform.localScale=Vector3.one*scale;
        var box=gameObject.AddComponent<BoxCollider>();
        box.isTrigger=true;
        box.size=new Vector3(.62f,key=="Rubbish"?.51f:.21f,.53f);
        box.center=Vector3.up*box.size.y*.5f;
        visual=VisitorArt.Pivot(transform,key,Vector3.zero);
        VisitorArt.Part(visual,key);
    }

    public void Init(HouseConditionTracker tracker, int index = -1)
    {
        _tracker = tracker;
        _index = index;
        _tracker.RegisterDirt(tracker.IsDirtAlreadyCleaned(index));
    }

    public int Tool=>kind switch {
        "Rubbish" or "Papers"=>0,"Spill" or "Paws"=>1,
        "Dust" or "Soil"=>2,"Web"=>3,_=>4
    };
    public string GetPrompt()
    {
        string task=kind switch
        {
            "Papers"=>"собрать бумагу",
            "Rubbish"=>"забрать мусор",
            "Dust"=>"смахнуть пыль",
            "Spill"=>"вытереть лужу",
            "Soil"=>"смести землю",
            "Web"=>"снять паутину",
            "Paws"=>"стереть следы",
            _=>"оттереть пятно"
        };
        if(!Workshop.CanUse(Tool))return $"{Tool+1}  {Workshop.Names[Tool]}  /  {task}";
        return $"Удерживайте E, чтобы {task}";
    }

    public void Sync(float amount)
    {
        if(ActionProgress>=1 || amount<=ActionProgress)return;
        _progress=0;
        OnInteractHeld(null,Mathf.Clamp01(amount)*cleanDuration);
    }

    public void OnInteractStart(PlayerInteractor interactor) { }

    public void OnInteractHeld(PlayerInteractor interactor, float deltaTime)
    {
        if(ActionProgress>=1)return;
        _progress += deltaTime;
        if(visual)
        {
            float t=ActionProgress;
            visual.localScale=Vector3.one*(1-.93f*t);
            visual.localRotation=Quaternion.Euler(0,Mathf.Sin(t*32)*7,0);
        }
        if (_progress < cleanDuration) return;

        WorkFX.Burst(transform.position+transform.up*.09f,false);
        GameAudio.PlayDirtCleaned(transform.position);
        _tracker.ReportDirtCleaned(_index);
        Destroy(gameObject);
    }

    public void OnInteractCanceled(PlayerInteractor interactor) { }
}
