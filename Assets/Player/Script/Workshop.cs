using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.IO;

[DefaultExecutionOrder(220)]
public sealed class Workshop:MonoBehaviour
{
    public static Workshop Local;
    public static readonly string[] Names={"Перчатки","Швабра","Пылесос","Метёлка","Губка","Валик","Кисть","Шлифмашина"};
    public static readonly string[] Uses={"Мусор и бумага","Лужи и следы лап","Пыль и земля","Паутина","Пятна на стенах","Покраска стен","Покраска панелей","Обработка пола"};
    static readonly int[] costs={8,12,32,10,8,22,14,36};
    static readonly string[] paints={"Сливки","Шалфей","Лагуна","Коралл","Сирень","Мёд"};
    static readonly string[] woods={"Дуб","Орех","Ясень","Вишня","Венге","Лён"};
    static int closed=-1;
    public static bool Shopping=>Local && Local.shop && (Local.store && Local.store.activeSelf || Local.shop.activeSelf || Local.sale && Local.sale.activeSelf || Local.picker && Local.picker.activeSelf);
    public static bool MenuKey=>Building || Shopping || closed==Time.frameCount;
    public static bool Blocked=>Shopping || (Local && Local.pose!=0);
    public static bool Finishing=>Local && Local.slot>=5;
    public static bool CanUse(int id)=>!Local || Local.slot==id && Local.Level>0;
    public static float Mult(int level)=>level==0?.45f:1+.4f*(Mathf.Clamp(level,1,3)-1);
    public static float Rate=>Local?Mult(Local.levels[Local.slot]):1;
    public int slot,variant,pose,seat=-1,job=-1;
    public float progress;
    public int Level=>levels[slot]>0?levels[slot]:loan[slot]?1:0;
    public int[] levels;
    readonly bool[] loan=new bool[8];
    int[] finish;
    InteriorStyle[] rooms;
    Transform[] seats;
    HousePurchaseRecord record;
    Animator model;
    PlayerInteractor interactor;
    readonly ToolProp prop=new ToolProp();
    Moving moving;
    public int SeatBody(int id)=>id<0 || id>=seats.Length?-1:SteamHouse.Furniture.IndexOf(seats[id].GetComponent<Rigidbody>());
    public Vector3 SurfaceNormal(int job)=>job>=1000?Vector3.up:rooms[job/9].transform.rotation*Quaternion.Euler(0,job%9%4*90,0)*Vector3.forward;
    public Vector3 Contact(int job,Vector3 at){
        if(job>=1000)return ItemPoint(job,at);
        if(job<0 || job>=finish.Length)return at;
        var room=rooms[job/9];
        var n=SurfaceNormal(job);
        if(job%9==8)return new Vector3(at.x,room.transform.position.y+.01f,at.z)+room.transform.forward*.57f;
        return room.WorkPoint(at,n,job%9<4?1.18f:.46f);
    }
    int near=-1,last=-1;
    float until;
    string info;
    public GameObject shop,bar;
    public TMP_Text hint,balance,detail,buttonLabel;
    public TMP_Text[] entries=new TMP_Text[8],badges=new TMP_Text[8];
    public Image[] slots=new Image[8];
    public Image meter,chip;
    public Button buy;
    public int selected;
    public int Price=>costs[selected]*(levels[selected]+1);
    public int Money=>PlayerWallet.Instance?PlayerWallet.Instance.Money:0;
    // Catalogue indices are part of the save and wire format. Append only.
    static readonly string[] keys={"Sofa","Armchair","CoffeeTable","TV","Lamp","Bed","Wardrobe","Dresser","Nightstand","Chair","Table","Fridge","Stove","KitchenSink","Cupboard","Bathtub","Vanity","Toilet","ShoeRack","CoatRack"};
    public static readonly string[] goods={"Диван","Кресло","Журнальный стол","Телевизор","Торшер","Кровать","Шкаф","Комод","Тумбочка","Стул","Обеденный стол","Холодильник","Плита","Мойка","Буфет","Ванна","Раковина","Унитаз","Обувница","Вешалка"};
    public static readonly int[] prices={42,22,12,36,9,38,27,19,10,6,24,41,32,21,18,39,22,16,9,8};
    static readonly int[] kilos={28,16,11,19,5,30,30,18,8,6,18,30,25,32,20,32,14,25,10,7};
    const int Capacity=24;
    int originalCount;
    int[] stock;
    bool[] removed;
    public GameObject store;
    public TMP_Text storeNote;
    Transform ghostRoot;
    Material guide;
    float scaleFactor,distanceToItem=2.1f,angle;
    Vector3 size;
    bool snap=true;
    int placing=-1,removing=-1,started;
    public static bool Building=>Local && (Local.placing>=0 || Local.removing>=0);
    static System.Collections.Generic.List<Rigidbody> Objects=>SteamHouse.Furniture;
    static Transform MakeVisual(Transform parent){
        var proportions=new GameObject("Proportions").transform;
        proportions.SetParent(parent,false);
        var visual=new GameObject("Visual",typeof(MeshFilter),typeof(MeshRenderer)).transform;
        visual.SetParent(proportions,false);
        return visual;
    }
    static bool Seat(Transform t)=>t && t.GetComponent<BoxCollider>().enabled && t.name is "Furniture_Sofa" or "Furniture_Chair" or "Furniture_Armchair" or "Furniture_Bed";
    void InitStore(){
        originalCount=Objects.Count;
        scaleFactor=Mathf.Min(1,(rooms[0].transform.Find("Floor").localScale.x*.5f-(GameSession.SelectedHouse?GameSession.SelectedHouse.wallThickness:.2f))/4.8f);
        stock=new int[Capacity];removed=new bool[originalCount];
        var saved=record?.catalogue;
        var discarded=record?.dismantled;
        bool valid=discarded?.Length==originalCount && saved?.Length==Capacity;
        for(int i=0;i<Capacity;i++){
            var obj=new GameObject("Empty");
            var rb=obj.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            obj.AddComponent<BoxCollider>().enabled=false;
            MakeVisual(obj.transform).GetComponent<MeshRenderer>().enabled=false;
            Objects.Add(rb);
            if(valid)SetStock(i,saved[i]);
        }
        seats=Objects.Select(item=>item.transform).ToArray();
        if(valid)for(int i=0;i<originalCount;i++)if(discarded[i])Discard(i);
        if(record==null)return;
        record.catalogue=stock;record.dismantled=removed;
        if(record.furnishing?.Length==originalCount)System.Array.Resize(ref record.furnishing,Objects.Count);
        if(record.furnitureYaw?.Length==originalCount)System.Array.Resize(ref record.furnitureYaw,Objects.Count);
    }
    void SetStock(int i,int code){
        if(code==stock[i] || code<0 || code>keys.Length)return;
        stock[i]=code;
        int id=originalCount+i;
        var rb=Objects[id];
        var visual=rb.transform.Find("Proportions/Visual");
        var box=rb.GetComponent<BoxCollider>();
        box.enabled=visual.GetComponent<MeshRenderer>().enabled=code!=0;
        if(code==0){rb.name="Empty";return;}
        int sku=code-1;
        rb.name="Furniture_"+keys[sku];rb.mass=kilos[sku];
        box.size=FurnitureSpawner.Fit(visual,keys[sku],scaleFactor,false);
        rb.position=new Vector3(0,box.size.y*.5f+.006f,0);
        if(moving!=null)moving.ResetSlot(id,rb);
    }
    void Discard(int id){
        if(id>=originalCount){SetStock(id-originalCount,0);return;}
        if(removed[id])return;
        removed[id]=true;
        var rb=Objects[id];
        rb.GetComponent<BoxCollider>().enabled=false;
        foreach(var rend in rb.GetComponentsInChildren<MeshRenderer>())rend.enabled=false;
        pristine[id]=null;restored[id]=false;
        if(objective)CountRepairs();
    }
    void WriteStock(BinaryWriter w){
        foreach(int code in stock)w.Write((byte)code);
        foreach(bool b in removed)w.Write(b);
    }
    void ReadStock(BinaryReader r){
        for(int i=0;i<Capacity;i++)SetStock(i,r.ReadByte());
        for(int i=0;i<originalCount;i++)if(r.ReadBoolean())Discard(i);
    }
    public void Catalogue(bool show){
        store.SetActive(show);shop.SetActive(!show);
        storeNote.text=!Owner?"Покупки доступны владельцу дома":visit!=Visit.Idle?"Сначала завершите показ дома":
            $"Баланс   ${Money}    •    Мест для покупок   {stock.Count(x=>x==0)} / {Capacity}";
    }
    public void BeginPlace(int sku){
        if(!Owner || visit!=Visit.Idle)return;
        if(pose!=0){storeNote.text="Сначала встаньте с мебели (F).";return;}
        if(Money<prices[sku]){storeNote.text="Недостаточно денег. Баланс   $"+Money;return;}
        if(!stock.Contains(0)){storeNote.text="Нет свободных мест. Демонтируйте купленный предмет.";return;}
        Catalogue(false);Toggle();
        placing=sku;started=Time.frameCount;distanceToItem=2.1f;
        angle=Camera.main?Camera.main.transform.eulerAngles.y+180:180;
        ghostRoot=new GameObject("Placement preview").transform;
        var visual=MakeVisual(ghostRoot);
        size=FurnitureSpawner.Fit(visual,keys[sku],scaleFactor,true);
        var renderer=visual.GetComponent<MeshRenderer>();
        guide=new Material(Resources.Load<Material>("WorkParticles"));
        guide.SetTexture("_BaseMap",Texture2D.whiteTexture);
        renderer.sharedMaterial=guide;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void EndBuild(){
        if(ghostRoot)Destroy(ghostRoot.gameObject);
        if(guide)Destroy(guide);
        placing=removing=-1;closed=Time.frameCount;if(meter)meter.fillAmount=0;
    }
    bool CanPlace(Vector3 p,Quaternion rot){
        var half=size*.5f;
        if(SteamHouse.PlayerInside(p,half,rot))return false;
        if(Physics.Linecast(transform.position,p,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore))return false;
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1}){
            var corner=p+rot*new Vector3(x*half.x,0,z*half.z);
            if(!Physics.Raycast(new Vector3(corner.x,.15f,corner.z),Vector3.down,out var hit,.22f,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore) || hit.collider.name!="Floor")return false;
        }
        foreach(var hit in Physics.OverlapBox(p,half,rot,~0,QueryTriggerInteraction.Collide)){
            if(hit.isTrigger && !hit.GetComponentInParent<DirtSpot>())continue;
            if(hit.name!="Floor")return false;
        }
        return true;
    }
    void RemovePrompt(){
        if(!Owner || visit!=Visit.Idle){Notify("Демонтаж доступен владельцу вне показа");return;}
        float nearest=1.6f;
        var cam=Camera.main;
        var facing=cam?Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized:transform.forward;
        for(int i=0;i<Objects.Count;i++){
            var rb=Objects[i];var box=rb.GetComponent<BoxCollider>();
            if(!box.enabled)continue;
            var to=box.ClosestPoint(transform.position);
            var delta=to-transform.position;
            var dot=Vector3.Dot(delta.normalized,facing);
            if(dot<-.1f || delta.magnitude>1.45f || Physics.Linecast(transform.position,to,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore))continue;
            float score=delta.magnitude-dot*.65f;
            if(score<nearest){nearest=score;removing=i;}
        }
        if(removing<0)Notify("Подойдите к предмету и поверните камеру к нему");
    }
    void Notify(string text){info=text;until=Time.time+3;}
    void BuildTick(Keyboard k){
        job=last=-1;progress=0;chip.enabled=false;meter.fillAmount=0;
        var mouse=Mouse.current;
        if(!Owner || PauseMenu.IsPaused || LobbyChat.Typing || k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame || mouse?.rightButton.wasPressedThisFrame==true){
            EndBuild();return;
        }
        if(removing>=0){
            var rb=Objects[removing];
            int sku=System.Array.IndexOf(keys,rb.name.Replace("Furniture_",""));
            hint.text="Убрать навсегда: "+(sku>=0?goods[sku]:"Книжный шкаф")+"?    Y  Да    Esc  Отмена";
            if(!k.yKey.wasPressedThisFrame)return;
            int id=removing;EndBuild();
            if(Moving.Busy(rb) || Vector3.Distance(transform.position,rb.GetComponent<BoxCollider>().ClosestPoint(transform.position))>1.55f){Notify("Предмет занят или слишком далеко");return;}
            if(rb.GetComponentInChildren<DirtSpot>()){Notify("Сначала уберите грязь с предмета");return;}
            Discard(id);SaveSystem.MarkDirty();SaveSystem.SaveIfDirty();Notify("Предмет демонтирован");return;
        }
        if(k.gKey.wasPressedThisFrame)snap=!snap;
        angle+=((k.xKey.isPressed?1:0)-(k.zKey.isPressed?1:0))*Time.deltaTime*100;
        float wheel=mouse?.scroll.ReadValue().y??0;
        if(wheel!=0)distanceToItem=Mathf.Clamp(distanceToItem+Mathf.Sign(wheel)*.25f,1,3.6f);
        var forward=Camera.main?Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized:transform.forward;
        var at=transform.position+forward*distanceToItem;at.y=size.y*.5f+.006f;
        if(snap){at.x=Mathf.Round(at.x*4)/4;at.z=Mathf.Round(at.z*4)/4;}
        var rot=Quaternion.Euler(0,snap?Mathf.Round(angle/15)*15:angle,0);
        ghostRoot.SetPositionAndRotation(at,rot);
        bool valid=CanPlace(at,rot);
        guide.SetColor("_BaseColor",valid?new Color(.15f,1,.56f,.58f):new Color(1,.16f,.08f,.55f));
        hint.text=goods[placing]+" $"+prices[placing]+(valid?"   ЛКМ  Купить":"   Занято")+"   Z/X  Поворот   G  Сетка "+(snap?"вкл":"выкл")+"   Колесо  Дальность   Esc";
        if(!valid || started==Time.frameCount || !(mouse?.leftButton.wasPressedThisFrame==true || k.eKey.wasPressedThisFrame))return;
        int index=System.Array.IndexOf(stock,0);
        if(index<0 || Money<prices[placing])return;
        SetStock(index,placing+1);
        int dest=originalCount+index;
        Objects[dest].position=record.furnishing[dest]=at;
        Objects[dest].rotation=rot;record.furnitureYaw[dest]=rot.eulerAngles.y;
        record.furnishingCost+=prices[placing];
        PlayerWallet.Instance.Spend(prices[placing]);SaveSystem.SaveIfDirty();
        GameAudio.PlayPurchase();EndBuild();Notify("Мебель установлена");
    }
    float Comfort(){
        int count=0,matched=0;
        foreach(var room in rooms){
            bool Has(string key)=>Objects.Any(rb=>rb.name=="Furniture_"+key && rb.GetComponent<BoxCollider>().enabled && room.SurfaceAt(rb.position,7)==8);
            void Need(bool ok){count++;if(ok)matched++;}
            if(room.name.StartsWith("Bedroom")){Need(Has("Bed"));Need(Has("Wardrobe")||Has("Dresser"));}
            if(room.name.StartsWith("LivingRoom")){Need(Has("Sofa")||Has("Armchair"));Need(Has("TV")||Has("CoffeeTable"));}
            if(room.name.StartsWith("Bathroom")){Need(Has("Bathtub"));Need(Has("Toilet"));Need(Has("Vanity"));}
            if(room.name.StartsWith("Kitchen")){Need(Has("Fridge"));Need(Has("Stove"));Need(Has("KitchenSink"));Need(Has("Table")&&Has("Chair"));}
        }
        return count==0?1f:(float)matched/count;
    }

    bool[] restored;
    Mesh[] pristine;
    public GameObject sale;
    public TMP_Text offerText,saleTitle;
    public Button accept;
    int price;
    bool sold;
    void InitFurniture(){
        pristine=SteamHouse.Furniture.Select(FurnitureSpawner.Replacement).ToArray();
        restored=new bool[pristine.Length];
        if(record?.restored?.Length==restored.Length)
            for(int i=0;i<restored.Length;i++)if(record.restored[i])Restore(i);
        if(record!=null)record.restored=restored;
    }
    void Restore(int id){
        if(restored[id] || !pristine[id])return;
        var item=SteamHouse.Furniture[id];
        item.transform.Find("Proportions/Visual").GetComponent<MeshFilter>().sharedMesh=pristine[id];
        restored[id]=true;
        if(objective){CountRepairs();WorkFX.Burst(item.position+Vector3.up*.29f,false);}
    }
    bool ReachItem(int id,Vector3 pos){
        if(id<0 || id>=pristine.Length || !pristine[id] || restored[id])return false;
        var item=SteamHouse.Furniture[id];
        if(Moving.Busy(item))return false;
        var point=item.GetComponent<BoxCollider>().ClosestPoint(pos);
        return (point-pos).sqrMagnitude<=1.65f && !Physics.Linecast(pos,point,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore);
    }
    string ItemLabel(int id)=>SteamHouse.Furniture[id].name.Substring(10) switch{
        "Lamp"=>"торшер","CoffeeTable"=>"столик","Dresser"=>"комод","Bathtub"=>"ванну",
        "Sofa"=>"диван","Bed"=>"кровать","Chair"=>"стул","Armchair"=>"кресло",
        "Table"=>"стол","Wardrobe"=>"шкаф","Nightstand"=>"тумбу","TV"=>"телевизор",
        "KitchenSink"=>"мойку","Fridge"=>"холодильник","Mirror"=>"зеркало","Toilet"=>"унитаз",
        "Stove"=>"плиту","Cupboard"=>"шкафчик","Vanity"=>"раковину","ShoeRack"=>"обувницу",
        "CoatRack"=>"вешалку",_=>"предмет"
    };
    int Nearby(){
        int best=-1;float min=10;
        var cam=Camera.main;
        var forward=cam?Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized:transform.forward;
        for(int i=0;i<pristine.Length;i++){
            if(!ReachItem(i,transform.position))continue;
            var delta=SteamHouse.Furniture[i].GetComponent<BoxCollider>().ClosestPoint(transform.position)-transform.position;
            float score=delta.magnitude-.7f*Vector3.Dot(forward,delta.normalized);
            if(score<min){min=score;best=i;}
        }
        return best;
    }
    public Vector3 ItemPoint(int job,Vector3 pos){
        int i=job-1000;
        if(i<0||i>=pristine.Length)return pos;
        return SteamHouse.Furniture[i].GetComponent<BoxCollider>().ClosestPoint(pos+Vector3.up*.82f);
    }
    bool Owner=>!SteamHouse.Guest && record!=null && GameSession.SelectedHouse && GameSession.SelectedHouse.houseId==record.houseId && PlayerWallet.Instance;
    public void CloseSale(){
        sale.SetActive(false);bar.SetActive(true);closed=Time.frameCount;
        CursorLocker.SetSuspended(PauseMenu.IsPaused);
    }
    enum Visit:byte { Idle, Waiting, Walking, Looking, Bid, Leaving, Blocked }
    Visit visit;
    int profile,remark,examined,currentRoom,entry;
    float clock,stepSize;
    bool[] seen;
    Vector3 location,replica;
    float heading,replicaHeading;
    bool walking;
    Animator visitor;
    int dressed=-1;
    RectTransform badge;
    public TMP_Text visitStatus;
    static readonly string[] buyers={"Антон • семьянин","Майя • дизайнер","Борис • инвестор","Виола • медиум"};
    static readonly string[] remarks={
        "Ждём покупателя…","Сначала осмотрюсь.","Чисто, приятно зайти.","Здесь ещё надо прибраться.",
        "Отделка выглядит свежо.","На отделку придётся потратиться.","Мебель в хорошем состоянии.","Вижу царапины на мебели.",
        "Мне здесь не по себе…","Вот это энергетика!","Слишком много работы. Поищу другой дом.",
        "Спасибо за показ!","Проход закрыт. Передвиньте мебель.","Готов обсудить цену.","Осмотр окончен.",
        "Мне нужно больше спален.","Здесь слишком спокойно для меня.","С призраками я жить не хочу."};
    static readonly Color32[] outfits={new Color32(46,128,105,255),new Color32(194,85,49,255),new Color32(82,107,138,255),new Color32(96,57,122,255)};
    readonly System.Collections.Generic.Queue<Vector3> path=new System.Collections.Generic.Queue<Vector3>();
    readonly Collider[] overlaps=new Collider[32];
    Vector3 Centre(int index)=>rooms[index].transform.position;
    void InitVisit(){
        entry=Mathf.Max(0,System.Array.FindIndex(rooms,x=>x.name.StartsWith("Entrance")));
        stepSize=rooms[entry].transform.Find("Floor").localScale.x/20f;
        seen=new bool[rooms.Length];
    }
    void ListHouse(){
        if(!Owner){info="Показ запускает владелец";until=Time.time+3;return;}
        if(visit==Visit.Bid){ShowOffer();return;}
        if(visit!=Visit.Idle){StopListing();return;}
        WaitForBuyer();
    }
    void WaitForBuyer(){
        visit=Visit.Waiting;clock=Time.time+4;remark=0;price=0;examined=0;roomShown=-2;
    }
    void StopListing(){
        visit=Visit.Idle;price=0;roomShown=-2;path.Clear();
    }
    void Arrive(){
        int roll=Random.Range(0,100);
        profile=roll<10?3:roll<40?0:roll<70?1:2;
        currentRoom=entry;heading=0;remark=1;examined=0;
        System.Array.Clear(seen,0,seen.Length);
        location=Centre(entry);
        if(!Free(location)){
            bool found=false;
            for(int d=1;d<7&&!found;d++)for(int i=0;i<8;i++){
                var p=Centre(entry)+Quaternion.Euler(0,i*45,0)*Vector3.forward*d*stepSize;
                if(Free(p)){location=p;found=true;break;}
            }
            if(!found){visit=Visit.Blocked;remark=12;clock=Time.time+5;return;}
        }
        Inspect();
    }
    bool Free(Vector3 point){
        int n=Physics.OverlapCapsuleNonAlloc(point+Vector3.up*.32f,point+Vector3.up*1.48f,.278f,overlaps,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){
            var c=overlaps[i];
            if(c.transform.IsChildOf(transform) || c.bounds.max.y<=point.y+.055f)continue;
            return false;
        }
        return n<overlaps.Length;
    }
    static readonly Vector2Int[] steps={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
    bool Route(bool leaving){
        path.Clear();
        var origin=location;
        Vector3 World(Vector2Int v)=>origin+new Vector3(v.x*stepSize,0,v.y*stepSize);
        var queue=new System.Collections.Generic.Queue<Vector2Int>();
        var prev=new System.Collections.Generic.Dictionary<Vector2Int,Vector2Int>();
        var start=Vector2Int.zero;
        queue.Enqueue(start);prev[start]=start;
        while(queue.Count>0 && prev.Count<rooms.Length*540){
            var here=queue.Dequeue();var p=World(here);
            for(int i=0;i<rooms.Length;i++){
                if(leaving?i!=entry:seen[i])continue;
                if((p-Centre(i)).sqrMagnitude>1.65f)continue;
                currentRoom=i;
                var back=new System.Collections.Generic.Stack<Vector3>();
                for(var at=here;at!=start;at=prev[at])back.Push(World(at));
                foreach(var mark in back)path.Enqueue(mark);
                return true;
            }
            foreach(var delta in steps){
                var next=here+delta;if(prev.ContainsKey(next))continue;
                prev[next]=here;
                var at=World(next);
                bool inside=false;
                for(int i=0;i<rooms.Length;i++){
                    var diff=at-Centre(i);
                    if(Mathf.Max(Mathf.Abs(diff.x),Mathf.Abs(diff.z))<=stepSize*10.01f){inside=true;break;}
                }
                if(inside && Free(at))queue.Enqueue(next);
            }
        }
        return false;
    }
    void Inspect(){
        visit=Visit.Looking;clock=Time.time+2.6f;
        seen[currentRoom]=true;examined++;
        var room=rooms[currentRoom];
        bool dirty=room.GetComponentInChildren<DirtSpot>()!=null;
        bool damaged=false,worn=false;
        for(int j=currentRoom*9;j<currentRoom*9+9;j++)
            damaged|=defects[j] && (finish[j]==0 || finish[j]==100);
        for(int j=0;j<pristine.Length;j++)
            if(pristine[j]&&!restored[j]&&room.SurfaceAt(SteamHouse.Furniture[j].position,7)==8)worn=true;
        var t=HouseRuntimeState.CurrentHouseCondition;
        if(profile==3 && t.TotalGhosts>t.ExorcisedGhosts && examined%2==1)remark=9;
        else if(profile==0 && t.GhostClearPercent<100 && examined==2)remark=8;
        else if(dirty && profile!=1)remark=3;
        else if(damaged)remark=5;
        else if(worn)remark=7;
        else if(dirty)remark=3;
        else remark=2+2*((examined+profile)%3);
    }
    void Depart(int reason){
        remark=reason;visit=Visit.Leaving;clock=Time.time+2;price=0;
        if(!Route(true))path.Clear();
    }
    public void Decline(){
        if(!Owner || visit!=Visit.Bid)return;
        record.declinedOffers++;SaveSystem.MarkDirty();CloseSale();Depart(11);
    }
    void VisitTick(){
        if(!SteamHouse.Guest){
            walking=false;
            if(visit==Visit.Waiting && Time.time>=clock)Arrive();
            else if(visit==Visit.Blocked && Time.time>=clock)WaitForBuyer();
            else if(visit==Visit.Looking){
                heading=Mathf.Repeat(heading+Time.deltaTime*49,360);
                if(Time.time>=clock){
                    if(examined==rooms.Length)Evaluate();
                    else if(Route(false))visit=Visit.Walking;
                    else Depart(12);
                }
            }else if(visit==Visit.Walking || visit==Visit.Leaving){
                bool leaving=visit==Visit.Leaving;
                if(leaving && Time.time<clock)return;
                if(path.Count==0){if(leaving)WaitForBuyer();else Inspect();return;}
                var next=path.Peek();
                if(!Free(next)){
                    if(!Route(leaving)){if(leaving)WaitForBuyer();else Depart(12);}
                    return;
                }
                var diff=next-location;
                heading=Mathf.MoveTowardsAngle(heading,Mathf.Atan2(diff.x,diff.z)*Mathf.Rad2Deg,480*Time.deltaTime);
                location=Vector3.MoveTowards(location,next,2.15f*Time.deltaTime);walking=true;
                if((location-next).sqrMagnitude<.0001f)path.Dequeue();
            }else if(visit==Visit.Bid){
                var v=transform.position-location;
                heading=Mathf.MoveTowardsAngle(heading,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,240*Time.deltaTime);
            }
        }else{
            float f=1-Mathf.Exp(-16*Time.deltaTime);
            location=Vector3.Lerp(location,replica,f);heading=Mathf.LerpAngle(heading,replicaHeading,f);
        }
    }
    void Evaluate(){
        if(!Owner){StopListing();return;}
        var h=GameSession.SelectedHouse;var t=HouseRuntimeState.CurrentHouseCondition;
        float clean=t.CleanlinessPercent/100f,ghosts=t.GhostClearPercent/100f;
        int worn=pristine.Count(x=>x!=null),fixedCount=restored.Count(x=>x);
        float furniture=.35f*(worn==0?1f:(float)fixedCount/worn)+.65f*Comfort();
        int surfaces=t.RepairsRequired-worn,completed=t.RepairsDone-fixedCount;
        float repair=surfaces==0?1f:(float)completed/surfaces;
        int bedrooms=rooms.Count(x=>x.name.StartsWith("Bedroom"));
        if(profile==0 && bedrooms<2){Depart(15);return;}
        if(profile==0 && ghosts<1){Depart(17);return;}
        if(profile==3 && ghosts>=1){Depart(16);return;}
        float score=profile switch{
            0=>.45f*clean+.25f*repair+.15f*furniture+.15f*ghosts,
            1=>.15f*clean+.45f*repair+.3f*furniture+.1f*ghosts,
            2=>.25f*clean+.35f*repair+.2f*furniture+.2f*ghosts,
            _=>.2f*clean+.2f*repair+.1f*furniture+.5f*(1-ghosts)
        };
        if(profile==0 && score<.64f || profile==1 && score<.55f){Depart(10);return;}
        float low=h.baseSellValue>0?h.baseSellValue:h.purchasePrice*.65f;
        float high=h.maxPossibleValue>low?h.maxPossibleValue:h.purchasePrice*1.85f;
        float factor=profile==3?1.22f:profile==2?.91f:1f;
        float added=0;
        foreach(int code in stock)if(code>0)added+=prices[code-1];
        price=Mathf.Max(1,Mathf.RoundToInt((Mathf.Lerp(low,high,score)*factor+Mathf.Min(added,h.purchasePrice)*Comfort()*.65f)*Discount()));
        visit=Visit.Bid;remark=13;roomShown=-2;
        if(!Building&&!Shopping&&!PauseMenu.IsPaused&&!LobbyChat.Typing&&pose==0&&!Moving.Holding)ShowOffer();
    }
    float Discount()=>1-Mathf.Min(.25f,record.declinedOffers*.03f);
    void ShowOffer(){
        var h=GameSession.SelectedHouse;
        saleTitle.text=buyers[profile]+"   •   "+HomeUI.HouseName(h);
        string reason=profile switch{0=>"Для семьи важны чистота и безопасность.",1=>"Я оцениваю отделку и состояние мебели.",2=>"В цену заложены расходы на перепродажу.",_=>"За настоящих призраков я готова доплатить."};
        int penalty=Mathf.RoundToInt(100*(1-Discount()));
        offerText.text=$"{reason}\nПокупка   ${h.purchasePrice}     Предложение   ${price}\nМебель   ${record.furnishingCost}   •   Оснащение   {Comfort():P0}\nИтог без инструментов   {price-h.purchasePrice-record.furnishingCost:+0;-0;0} $\nСкидка за отказы   {penalty}%\n\nОтказ снизит следующие цены на 3 п. п. (до 25%).\nПосле сделки вы вернётесь в магазин.";
        accept.GetComponentInChildren<TMP_Text>(true).text="Продать за $"+price;
        job=last=-1;progress=0;sale.SetActive(true);bar.SetActive(false);CursorLocker.SetSuspended(true);
    }
    void WriteVisit(BinaryWriter w){
        w.Write((byte)visit);
        if(visit==Visit.Idle)return;
        w.Write((byte)profile);w.Write((byte)remark);w.Write((byte)examined);
        w.Write(location.x);w.Write(location.y);w.Write(location.z);
        w.Write(heading);w.Write(walking);w.Write(price);
    }
    void ReadVisit(BinaryReader r){
        var before=visit;visit=(Visit)r.ReadByte();
        if(visit==Visit.Idle)return;
        profile=r.ReadByte();remark=r.ReadByte();examined=r.ReadByte();
        replica=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        replicaHeading=r.ReadSingle();walking=r.ReadBoolean();price=r.ReadInt32();
        if(profile>=buyers.Length || remark>=remarks.Length || !(replica.sqrMagnitude<1000000) || !(Mathf.Abs(replicaHeading)<1000000)){
            visit=Visit.Idle;return;
        }
        if(before==Visit.Idle || before==Visit.Waiting || (replica-location).sqrMagnitude>16){
            location=replica;heading=replicaHeading;
        }
    }
    void RemoveVisitor(){
        if(visitor)Destroy(visitor.gameObject);
        if(badge)Destroy(badge.gameObject);
        visitor=null;badge=null;
    }
    void DressVisitor(){
        RemoveVisitor();dressed=profile;
        visitor=Instantiate(model,location,Quaternion.identity);
        visitor.name="Покупатель "+buyers[profile];visitor.applyRootMotion=false;
        visitor.transform.localScale=model.transform.lossyScale*(profile==0?1.06f:profile==1?.97f:profile==2?1.11f:1.02f);
        var block=new MaterialPropertyBlock();
        foreach(var mesh in visitor.GetComponentsInChildren<SkinnedMeshRenderer>()){
            var mats=mesh.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                if(!mats[i])continue;
                var key=mats[i].name.ToLowerInvariant();
                if(!key.Contains("suit")&&!key.Contains("pants")&&!key.Contains("lapel")&&!key.Contains("hair"))continue;
                Color color=outfits[profile];
                if(key.Contains("pants")||key.Contains("lapel"))color*=.65f;
                if(key.Contains("hair"))color=profile==2?new Color(.58f,.52f,.46f):profile==1?new Color(.49f,.18f,.075f):new Color(.15f,.09f,.12f);
                color.a=1;block.SetColor("_BaseColor",color);mesh.SetPropertyBlock(block,i);
            }
        }
        for(int i=1;i<visitor.layerCount;i++)visitor.SetLayerWeight(i,0);
        badge=HomeUI.PeerBadge(buyers[profile]);
    }
    void DisplayVisit(){
        Sign();
        var panel=visitStatus.transform.parent.gameObject;
        panel.SetActive(visit!=Visit.Idle && !Shopping && !PauseMenu.IsPaused);
        bool visible=visit==Visit.Looking || visit==Visit.Walking || visit==Visit.Bid || visit==Visit.Leaving;
        if(!visible && visitor)RemoveVisitor();
        if(visit==Visit.Idle)return;
        string controls=Owner?(visit==Visit.Bid?"    B  Предложение":"    B  Снять с продажи"):"";
        string title=visible?buyers[profile]+"    "+examined+" / "+rooms.Length:"Дом выставлен на продажу";
        string note=visit==Visit.Bid?"Предложение   $"+price:remarks[remark];
        visitStatus.text=title+controls+"\n"+note;
        if(!visible || !model || model.transform==transform)return;
        if(!visitor || dressed!=profile)DressVisitor();
        visitor.transform.SetPositionAndRotation(location+Vector3.up*.015f,Quaternion.Euler(0,heading,0));
        visitor.SetFloat("Speed",walking?2.15f:0,.1f,Time.deltaTime);
        var cam=Camera.main;
        if(badge && cam){
            var point=location+Vector3.up*1.85f;
            var screen=cam.WorldToScreenPoint(point);
            badge.gameObject.SetActive(!Shopping&&!PauseMenu.IsPaused&&screen.z>.2f&&
                !Physics.Linecast(cam.transform.position,point,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore));
            badge.position=new Vector3(screen.x,screen.y,0);
        }
    }
    GameObject sign;
    void Sign(){
        if(visit==Visit.Idle){
            if(sign)sign.SetActive(false);
            return;
        }
        if(sign){sign.SetActive(true);return;}
        var hall=rooms[entry].transform;
        float half=stepSize*10;
        // Put the sign next to a doorway on the entrance side, clear of the walking lane.
        int side=0;
        string[] sides={"South","West","North","East"};
        for(int j=0;j<4;j++){
            if(hall.Find("Wall_"+sides[j]+"_A")){side=j;break;}
        }
        sign=new GameObject("Продаётся");
        sign.transform.SetParent(hall,false);
        sign.transform.localRotation=Quaternion.Euler(0,side*90,0);
        sign.transform.localPosition=sign.transform.localRotation*new Vector3(1.62f,1.86f,-half+.46f);
        void Part(Vector3 pos,Vector3 size,Color color){
            var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.GetComponent<Collider>().enabled=false;
            piece.transform.SetParent(sign.transform,false);
            piece.transform.localPosition=pos;piece.transform.localScale=size;
            var renderer=piece.GetComponent<Renderer>();
            renderer.sharedMaterial=Resources.Load<Material>("Interiors/RoomShell");
            var properties=new MaterialPropertyBlock();properties.SetColor("_BaseColor",color);
            renderer.SetPropertyBlock(properties);
        }
        Part(Vector3.zero,new Vector3(1.22f,.39f,.042f),new Color32(237,182,81,255));
        Part(Vector3.forward*.024f,new Vector3(1.16f,.335f,.01f),new Color32(22,82,72,255));
        var letters=new GameObject("Sign lettering",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        letters.transform.SetParent(sign.transform,false);
        letters.transform.localPosition=Vector3.forward*.033f;
        letters.transform.localRotation=Quaternion.Euler(0,180,0);
        letters.rectTransform.sizeDelta=new Vector2(1.11f,.3f);
        letters.text="ПРОДАЁТСЯ";letters.alignment=TextAlignmentOptions.Center;
        letters.fontStyle=FontStyles.Bold;letters.fontSize=1.53f;letters.color=new Color32(255,246,218,255);
    }

    public void Sell(){
        if(visit!=Visit.Bid || sold || !Owner || !sale.activeSelf || price<=0)return;
        int index=SaveSystem.Data.houses.IndexOf(record);
        if(index<0 || !Application.CanStreamedLevelBeLoaded("Shop"))return;
        sold=true;SaveSystem.Data.houses.RemoveAt(index);
        PlayerWallet.Instance.Earn(price);
        SaveSystem.Save();
        if(SaveSystem.IsDirty){
            PlayerWallet.Instance.Spend(price);SaveSystem.Data.houses.Insert(index,record);SaveSystem.MarkDirty();
            sold=false;offerText.text="Не удалось сохранить сделку. Дом остаётся у вас.";return;
        }
        GameAudio.PlayPurchase();GameSession.SelectedHouse=null;
        GameFlow.ResetPause();UnityEngine.SceneManagement.SceneManager.LoadScene("Shop");
    }

    bool[] defects;
    GameObject[] damage;
    public GameObject picker;
    public Button[] colors=new Button[36];
    public TMP_Text previewTitle,objective;
    public Image preview;
    int chosen;
    public float jump;
    Rigidbody body;
    PlayerController controller;
    bool wasAir;
    float land;
    AudioSource actionSound,feet;
    AudioClip[] actions=new AudioClip[8];
    public AudioClip ToolClip(int index)=>index>=0 && index<actions.Length?actions[index]:null;
    AudioClip impact;
    float stepTime;
    void Setup(){
        body=GetComponent<Rigidbody>();controller=GetComponent<PlayerController>();
        actionSound=gameObject.AddComponent<AudioSource>();feet=gameObject.AddComponent<AudioSource>();
        actionSound.loop=true;actionSound.playOnAwake=false;
        for(int i=0;i<8;i++)actions[i]=Resources.Load<AudioClip>("Foley/Tool"+i);
        impact=Resources.Load<AudioClip>("Foley/Landing");
        defects=new bool[finish.Length];damage=new GameObject[finish.Length];
        var rng=new System.Random(unchecked(SteamHouse.HouseSeed*397+715));
        for(int i=0;i<rooms.Length;i++){
            int wall=rng.Next(4);
            defects[i*9+wall]=true;
            if(rng.Next(3)==0)defects[i*9+(wall+2)%4]=true;
            if(i==0||rng.Next(2)==0)defects[i*9+4+rng.Next(4)]=true;
            if(i==0||rng.Next(3)==0)defects[i*9+8]=true;
        }
        for(int i=0;i<defects.Length;i++)if(defects[i])damage[i]=rooms[i/9].Damage(i%9,unchecked(i*7919+SteamHouse.HouseSeed));
    }
    void CountRepairs(){
        int total=0,done=0;
        for(int i=0;i<finish.Length;i++)if(defects[i]){
            total++;if(finish[i]>0 && finish[i]!=100)done++;
        }
        total+=pristine.Count(x=>x!=null);done+=restored.Count(x=>x);
        HouseRuntimeState.CurrentHouseCondition.SetRepairs(done,total);
        roomShown=-2;tally=done==total?"Ремонт завершён":$"Ремонт    {done} / {total}";
    }
    public void Preview(int n){
        chosen=n;
        preview.gameObject.SetActive(n!=36);preview.color=InteriorStyle.FinishColor(slot-5,n);
        previewTitle.text=Shade(n);
    }
    string Shade(int n)=>n==36?"Исходная отделка":n>=18?new[]{"Кухня","Спальня","Ванная","Гостиная","Прихожая","Плитка","Хвоя","Слива","Море","Терракота","Графит","Аквамарин","Мята","Лаванда","Небо","Персик","Полынь","Дуб"}[n-18]:n<6?(slot==7?woods:paints)[n]:new[]{"Мак","Мандарин","Лимон","Лайм","Листва","Мята","Бирюза","Небо","Индиго","Лаванда","Фуксия","Роза"}[n-6];
    public void Palette(bool open,bool accept=false){
        if(accept)variant=chosen;
        picker.SetActive(open);bar.SetActive(!open);
        CursorLocker.SetSuspended(open||PauseMenu.IsPaused);
        progress=0;last=job=-1;
        if(!open){closed=Time.frameCount;return;}
        for(int i=0;i<36;i++)colors[i].image.color=InteriorStyle.FinishColor(slot-5,i);
        Preview(variant);
    }
    void SoundAndJump(){
        ShowTasks();
        var rect=(RectTransform)bar.transform.parent;
        ((RectTransform)objective.transform.parent).anchoredPosition=new Vector2(rect.rect.width*.5f-196,rect.rect.height-136);
        if(!controller || !body)return;
        bool air=!controller.IsGrounded();
        float vy=body.linearVelocity.y;
        float gain=GameAudio.Instance?GameAudio.Instance.sfxVolume:.7f;
        if(!air && wasAir){land=.16f;Impact(.35f,.92f);}
        if(air && !wasAir && vy>1)Impact(.13f,1.36f);
        wasAir=air;
        land=Mathf.Max(0,land-Time.deltaTime);
        jump=pose!=0?0:air?Mathf.MoveTowards(Mathf.Max(0,jump),.6f+.4f*Mathf.Clamp01(vy/4),Time.deltaTime*9):-land/.16f;
        float speed=Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude;
        if(!air && speed>.5f && Time.time>stepTime && pose==0){
            Impact(.07f+speed*.012f,1.2f);stepTime=Time.time+Mathf.Clamp(.82f/speed,.245f,.46f);
        }
        int id=job>=1000?4:job>=0?slot:interactor && interactor.HeldTarget is DirtSpot spot?spot.Tool:-1;
        if(id<0 || Shopping || PauseMenu.IsPaused){
            if(actionSound.isPlaying)actionSound.Stop();
        }else if(actions[id] && (!actionSound.isPlaying || actionSound.clip!=actions[id])){
            actionSound.clip=actions[id];actionSound.volume=gain*.44f;
            actionSound.pitch=Random.Range(.93f,1.07f)*Mathf.Pow(Rate,.18f);
            actionSound.Play();
        }
        void Impact(float volume,float pitch){
            if(!impact)return;
            feet.pitch=pitch*Random.Range(.91f,1.09f);feet.PlayOneShot(impact,volume*gain);
        }
    }
    public static void JumpPose(Animator a,float phase){
        if(!a || Mathf.Abs(phase)<.001f)return;
        var hip=a.transform.Find("Realtor/Hips");if(!hip)return;
        float lift=Mathf.Max(0,phase),bend=Mathf.Max(0,-phase);
        hip.position-=Vector3.up*(.115f*bend);
        void Turn(string path,float pitch,float roll=0){
            var t=hip.Find(path);if(!t)return;
            t.rotation=Quaternion.AngleAxis(roll,a.transform.forward)*Quaternion.AngleAxis(pitch,a.transform.right)*t.rotation;
        }
        Turn("Spine",10*lift+21*bend);
        Turn("ThighL",-58*lift-39*bend);Turn("ThighL/ShinL",79*lift+68*bend);
        Turn("ThighR",-22*lift-39*bend);Turn("ThighR/ShinR",55*lift+68*bend);
        Turn("Spine/ArmR",-71*lift-24*bend,31*lift);
        Turn("Spine/ArmL",31*lift-24*bend,-49*lift);
        Turn("Spine/ArmR/ElbowR",-36*lift);
    }
    int roomShown=-2;
    string tally;
    void ShowTasks(){
        int room=-1;
        for(int i=0;i<rooms.Length;i++)
            if(rooms[i].SurfaceAt(transform.position,7)==8){room=i;break;}
        if(room==roomShown && !Moving.Holding && Time.frameCount%60!=0)return;
        roomShown=room;
        string tasks="";
        if(room>=0){
            int[] remaining=new int[3];
            for(int i=0;i<9;i++){
                int id=room*9+i;
                if(defects[id] && (finish[id]==0 || finish[id]==100))remaining[i/4]++;
            }
            if(remaining[0]>0)tasks+="   Валик ×"+remaining[0];
            if(remaining[1]>0)tasks+="   Кисть ×"+remaining[1];
            if(remaining[2]>0)tasks+="   Пол ×1";
            int worn=0;
            for(int i=0;i<pristine.Length;i++)if(pristine[i] && !restored[i] && rooms[room].SurfaceAt(SteamHouse.Furniture[i].position,7)==8)worn++;
            if(worn>0)tasks+="   Мебель ×"+worn;
            if(tasks=="")tasks="Комната готова";
        }
        objective.text=tally+(Owner && visit==Visit.Idle?"   •   B  Продать":"")+"\n"+tasks.Trim();
    }

    void Awake(){
        Local=this;interactor=GetComponent<PlayerInteractor>();
        model=GetComponentInChildren<Animator>();
        var data=SaveSystem.Data;
        if(data.equipment==null || data.equipment.Length!=8)data.equipment=new[]{1,1,0,0,0,0,0,0};
        levels=data.equipment;
        for(int i=0;i<8;i++)levels[i]=Mathf.Clamp(levels[i],0,3);
        rooms=FindObjectsByType<InteriorStyle>(FindObjectsSortMode.None).OrderBy(x=>x.name,System.StringComparer.Ordinal).ToArray();

        record=HouseRuntimeState.CurrentHouseCondition?.Record;
        finish=new int[rooms.Length*9];
        Setup();InitFurniture();InitStore();
        if(record?.finishes!=null && record.finishes.Length==finish.Length)
            for(int i=0;i<finish.Length;i++)Apply(i,record.finishes[i]);
        if(record!=null)record.finishes=finish;
        moving=new Moving(record);
        HomeUI.Tools(this);InitVisit();CountRepairs();
        Refresh();
    }
    void OnDestroy(){EndBuild();RemoveVisitor();WorkFX.Dispose();prop.Clear();if(Local==this){Local=null;if(bar)Destroy(bar.transform.parent.gameObject);}}
    void Apply(int id,int color,bool completed=false){
        if(color<1 || color>37 && color!=100 || finish[id]==color)return;
        bool reward=completed && (finish[id]==0 || finish[id]==100) && color!=100 && defects[id] && !SteamHouse.Guest && record!=null;
        if(damage[id])damage[id].SetActive(false);
        if(objective && color!=100 && job==id)
            WorkFX.Burst(Contact(id,transform.position)+(id%9==8?Vector3.up:SurfaceNormal(id))*.04f,false);
        finish[id]=color;
        rooms[id/9].Refinish(id%9,color==100?36:color-1);
        CountRepairs();
        if(reward && PlayerWallet.Instance){PlayerWallet.Instance.Earn(12);info="Ремонт завершён   +$12";until=Time.time+2;}
    }
    public void Write(BinaryWriter w){
        w.Write((byte)slot);w.Write((byte)levels[slot]);w.Write((byte)pose);w.Write((short)seat);
        w.Write((short)job);w.Write((byte)variant);
        if(!SteamHouse.Guest){
            WriteVisit(w);WriteStock(w);
            foreach(int n in finish)w.Write((byte)n);
            foreach(bool repaired in restored)w.Write(repaired);
        }
    }
    public void Read(BinaryReader r){
        ReadVisit(r);ReadStock(r);
        for(int i=0;i<finish.Length;i++)Apply(i,r.ReadByte());
        for(int i=0;i<restored.Length;i++)if(r.ReadBoolean())Restore(i);
    }
    public bool ValidSeat(int id,int mode,Vector3 pos){
        if(id<0 || id>=seats.Length || !Seat(seats[id]) || (seats[id].position-pos).sqrMagnitude>6.25f)return false;
        return mode==1?seats[id].name!="Furniture_Bed":mode==2 && seats[id].name is "Furniture_Sofa" or "Furniture_Bed";
    }
    public void Work(int id,int tool,int color,Vector3 pos,float amount,ref float done){
        if(id>=1000){
            int index=id-1000;
            if(!ReachItem(index,pos)){done=0;return;}
            done+=amount/2.2f;
            if(done>=1){done=0;Restore(index);if(record!=null)SaveSystem.MarkDirty();}
            return;
        }
        if(id<0 || id>=finish.Length || tool!=5+id%9/4 || color<0 || color>36 ||
            finish[id]==color+1 || rooms[id/9].SurfaceAt(pos,tool)!=id%9){done=0;return;}
        done+=amount/(tool==7?3.5f:2.4f);
        if(done<1)return;
        done=0;
        bool sand=tool==7 && defects[id] && finish[id]==0;
        Apply(id,sand?100:color+1,true);
        if(record!=null)SaveSystem.MarkDirty();
    }
    public void Select(int i){
        selected=i;
        if(levels[i]>0 || loan[i])slot=i;
        progress=0;last=-1;Refresh();
    }
    public void Purchase(){
        int i=selected;
        if(levels[i]>=3)return;
        if(Money<Price || !PlayerWallet.Instance){
            if(levels[i]==0){loan[i]=true;Select(i);}
            return;
        }
        PlayerWallet.Instance.Spend(Price);
        levels[i]++;loan[i]=false;SaveSystem.MarkDirty();SaveSystem.SaveIfDirty();
        Select(i);GameAudio.PlayUiClick();
    }
    public void Toggle(){
        last=job=-1;progress=0;
        bool open=!Shopping;
        shop.SetActive(open);bar.SetActive(!open);
        CursorLocker.SetSuspended(open || PauseMenu.IsPaused);
        if(!open)closed=Time.frameCount;
        if(!open && UnityEngine.EventSystems.EventSystem.current)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        Refresh();
    }
    public void Refresh(){
        for(int i=0;i<8;i++){
            string status=levels[i]>0?"Ур. "+levels[i]:loan[i]?"Прокат":"$"+costs[i];
            badges[i].text=(i+1)+"   "+status;
            slots[i].color=slot==i?new Color32(205,142,49,255):new Color32(24,65,62,235);
            entries[i].text=(selected==i?"•  ":"")+Names[i]+"   /   "+status;
        }
        balance.text="Баланс   $"+Money;
        int lv=levels[selected];
        detail.text=Names[selected]+"\n"+Uses[selected]+"\n"+(lv==0?"Покупка   $"+Price:"Уровень "+lv+" из 3")+"\n"+
            (lv==3?"Максимальная скорость":lv==0 && Money<Price?"Прокат на визит • 45%":"Скорость  ×"+Mult(lv+1).ToString("0.0"));
        buy.interactable=lv<3 && (Money>=Price || lv==0 && !loan[selected]);
        buttonLabel.text=lv==3?"Максимум":Money<Price?(lv==0?"Взять напрокат":"Не хватает денег"):(lv==0?"Купить":"Улучшить")+"   $"+Price;
    }
    int Nearest(){
        int best=-1;float range=3.25f;
        for(int i=0;i<seats.Length;i++){
            var t=seats[i];if(!Seat(t))continue;
            float d=(transform.position-t.position).sqrMagnitude;
            if(d>=range || Physics.Linecast(transform.position,t.position,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore))continue;
            best=i;range=d;
        }
        return best;
    }
    void Update(){
        VisitTick();
        var k=Keyboard.current;
        if(k==null)return;
        if(Building){moving.Tick(this,false);BuildTick(k);return;}
        if(store.activeSelf){
            if(k.escapeKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame || PauseMenu.IsPaused){Catalogue(false);Toggle();}
            return;
        }
        if(sale.activeSelf){
            if(k.escapeKey.wasPressedThisFrame || PauseMenu.IsPaused)CloseSale();
            return;
        }
        if(picker.activeSelf){
            job=-1;
            if(PauseMenu.IsPaused || k.escapeKey.wasPressedThisFrame || k.rKey.wasPressedThisFrame)Palette(false);
            return;
        }
        if(PauseMenu.IsPaused && Shopping)Toggle();
        bar.SetActive(!Shopping && !PauseMenu.IsPaused && !LobbyChat.Typing);
        job=-1;
        string carry=moving.Tick(this,!PauseMenu.IsPaused && !LobbyChat.Typing && !Shopping && pose==0 && !k.tabKey.wasPressedThisFrame);
        if(Moving.Holding){hint.text=carry;progress=0;meter.fillAmount=0;chip.enabled=false;return;}
        if(PauseMenu.IsPaused || LobbyChat.Typing){last=-1;progress=0;return;}
        if(k.tabKey.wasPressedThisFrame || Shopping && k.escapeKey.wasPressedThisFrame){Toggle();return;}
        if(Shopping)return;
        if(k.bKey.wasPressedThisFrame && pose==0){ListHouse();return;}
        if(k.deleteKey.wasPressedThisFrame && pose==0){RemovePrompt();return;}
        near=Nearest();
        if(pose!=0){
            if(k.fKey.wasPressedThisFrame || k.gKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || !ValidSeat(seat,pose,transform.position)){pose=0;seat=-1;}
            hint.text="F   Встать";meter.fillAmount=0;chip.enabled=false;return;
        }
        string rest="";
        if(near>=0){
            bool sit=ValidSeat(near,1,transform.position),lie=ValidSeat(near,2,transform.position);
            rest=(sit?"    F  Сесть":"")+(lie?"    G  Лечь":"");
            if(sit && k.fKey.wasPressedThisFrame)pose=1;
            if(lie && k.gKey.wasPressedThisFrame)pose=2;
            if(pose!=0){seat=near;progress=0;return;}
        }
        float wheel=Mouse.current?.scroll.ReadValue().y ?? 0f;
        if(wheel!=0 && !MenuKey){
            int direction=wheel>0?-1:1;
            for(int step=1;step<8;step++){
                int next=(slot+direction*step+8)%8;
                if(levels[next]==0 && !loan[next])continue;
                Select(next);until=0;GameAudio.PlayUiClick();break;
            }
        }
        for(int i=0;i<8;i++)if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){
            Select(i);
            if(slot!=i){info=Names[i]+"   /   Открой магазин на Tab";until=Time.time+2;}
        }
        string text=Uses[slot]+"    /    Tab  Магазин";
        chip.enabled=Finishing;
        if(Finishing){
            if(k.rKey.wasPressedThisFrame){Palette(true);return;}
            chip.color=InteriorStyle.FinishColor(slot-5,variant);
            int target=-1;
            for(int i=0;i<rooms.Length;i++){
                int part=rooms[i].SurfaceAt(transform.position,slot);
                if(part>=0){target=i*9+part;break;}
            }
            bool same=target>=0 && finish[target]==variant+1;
            string task=target<0?"Подойди к стене":same?"Готово":defects[target] && finish[target]==0?
                (slot==7?"E  Снять износ":"E  Починить и покрасить"):finish[target]==100?"E  Нанести покрытие":"E  "+Uses[slot];
            text="R  Палитра  •  "+Shade(variant)+"    /    "+task;
            if(target>=0 && !same && k.eKey.isPressed)job=target;
        }
        int worn=Nearby();
        if(worn>=0){
            rest="   T  Починить "+ItemLabel(worn)+rest;
            if(k.tKey.isPressed && !k.eKey.isPressed){job=1000+worn;text="Чиним "+ItemLabel(worn);rest="";carry="";}
        }
        if(job!=last || job<0)progress=0;
        last=job;
        if(job>=0 && !SteamHouse.Guest)Work(job,slot,variant,transform.position,Time.deltaTime*(job>=1000?1:Rate),ref progress);
        meter.fillAmount=Mathf.Clamp01(progress);
        hint.text=Time.time<until?info:text+rest+carry;
    }
    void LateUpdate(){
        DisplayVisit();SoundAndJump();JumpPose(model,jump);
        if(model && job>=0 && job<1000 && slot!=7){
            int side=job%9%4;
            var normal=rooms[job/9].transform.rotation*Quaternion.Euler(0,180+90*side,0);
            model.transform.rotation=Quaternion.RotateTowards(model.transform.rotation,normal,Time.deltaTime*500);
        }
        Pose(model,seat,pose,job>=0);
        if(model)prop.Show(model,job>=1000?4:job>=0 || interactor && interactor.HeldTarget is DirtSpot?slot:-1,interactor?interactor.HeldTarget as DirtSpot:null,job,Moving.Grip,variant);
    }
    public void Pose(Animator a,int id,int mode,bool working){
        if(!a)return;
        var hip=a.transform.Find("Realtor/Hips");if(!hip)return;
        if(working){
            var arm=hip.Find("Spine/ArmR");
            if(arm)arm.rotation=Quaternion.AngleAxis(-70+30*Mathf.Sin(Time.time*8),a.transform.right)*arm.rotation;
        }
        if(mode==0 || id<0 || id>=seats.Length || !seats[id])return;
        var t=seats[id];
        bool bed=t.name=="Furniture_Bed";
        var size=t.GetComponent<BoxCollider>().size;
        Vector3 up=t.up,front=t.forward;
        Vector3 surface=t.position+up*size.y*(bed?.10f:.02f);
        if(mode==2){
            Vector3 axis=bed?-front:t.right;
            hip.rotation=Quaternion.FromToRotation(a.transform.forward,up)*hip.rotation;
            hip.rotation=Quaternion.FromToRotation(Quaternion.FromToRotation(a.transform.forward,up)*Vector3.up,axis)*hip.rotation;
            hip.position=surface+up*.165f-axis*.11f+front*(bed?0:.065f);
            hip.Find("Spine").rotation=Quaternion.AngleAxis(8,Vector3.Cross(axis,up))*hip.Find("Spine").rotation;
            hip.Find("ThighR").rotation=Quaternion.AngleAxis(-17,Vector3.Cross(axis,up))*hip.Find("ThighR").rotation;
            hip.Find("ThighR/ShinR").rotation=Quaternion.AngleAxis(29,Vector3.Cross(axis,up))*hip.Find("ThighR/ShinR").rotation;
        }else{
            hip.rotation=t.rotation*Quaternion.Inverse(a.transform.rotation)*hip.rotation;
            hip.position=surface+up*.095f+front*size.z*.13f;
            var spine=hip.Find("Spine");
            spine.rotation=Quaternion.AngleAxis(9,t.right)*spine.rotation;
            foreach(var arm in new[]{"ArmL","ArmR"}){
                var bone=spine.Find(arm);
                bone.rotation=Quaternion.AngleAxis(-32,t.right)*bone.rotation;
                bone.GetChild(0).rotation=Quaternion.AngleAxis(-43,t.right)*bone.GetChild(0).rotation;
            }
            foreach(string side in new[]{"L","R"}){
                var leg=hip.Find("Thigh"+side);if(!leg)continue;
                var shin=leg.Find("Shin"+side);if(!shin)continue;
                var saved=shin.rotation;
                leg.rotation=Quaternion.FromToRotation(shin.position-leg.position,front)*leg.rotation;
                shin.rotation=saved;
            }
        }
    }
}
public static partial class HomeUI
{
    static void ToolIcon(Transform parent,int tool){
        var root=R(parent,"Icon",0,2,42,42);
        void P(float x,float y,float w,float h,Color c,float angle=0){
            Box(root,"Part",x,y,w,h,c,Mathf.Min(w,h)*.35f).transform.localRotation=Quaternion.Euler(0,0,angle);
        }
        Color orange=new Color32(255,149,78,255),aqua=new Color32(113,221,213,255);
        if(tool==0){
            P(0,-4,20,20,Mint);P(-11,0,7,15,Mint,33);
            for(int i=0;i<4;i++)P(-8+i*5,9,4,15-Mathf.Abs(i-1)*3,Mint);
            P(0,-14,21,6,Gold);
        }
        if(tool==1 || tool==3){
            P(3,5,5,32,Paper,-23);
            if(tool==1){P(-3,-10,24,6,aqua);for(int i=0;i<5;i++)P(-13+i*5,-15,4,9,Paper);}
            else{for(int i=0;i<5;i++)P(-15+i*5,-10,7,17,i%2==0?aqua:Mint,(i-2)*15);}
        }
        if(tool==2){P(-6,-6,23,21,orange);P(-6,5,13,9,Paper);P(8,12,21,4,Paper);P(15,1,4,25,Paper);P(14,-13,13,5,Mint);P(-9,-15,9,8,Ink);}
        if(tool==4){P(0,-3,33,18,Mint,16);P(0,2,34,16,Gold,16);P(-7,1,4,4,orange);P(6,4,5,5,orange);P(14,14,6,6,Paper);}
        if(tool==5){P(0,-10,7,18,orange);P(8,0,17,4,Paper);P(16,6,4,14,Paper);P(-2,12,31,12,aqua);}
        if(tool==6){P(0,-10,8,20,Gold);P(0,9,23,16,Paper);P(0,15,23,6,aqua);P(0,1,24,6,Ink);}
        if(tool==7){P(-4,9,14,10,Paper);P(1,3,30,13,orange);P(0,-7,23,9,Ink);P(0,-13,37,6,Paper);}
    }
    public static void Tools(Workshop w){
        var canvas=new GameObject("Workshop HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var c=canvas.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=24;
        var scaler=canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1440,810);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var bar=R(canvas.transform,"Tools",0,0,840,132);
        bar.anchorMin=bar.anchorMax=new Vector2(.5f,0);bar.anchoredPosition=new Vector2(0,76);
        w.bar=bar.gameObject;
        Box(bar,"Hint",0,47,780,35,Ink,15);
        w.hint=Label(bar,"",0,47,708,18,Paper);
        w.chip=Box(bar,"Colour",-365,47,19,19,Mint,8);
        w.meter=Box(bar,"Progress",0,29,740,4,Mint,0);
        w.meter.sprite=Round;w.meter.type=Image.Type.Filled;w.meter.fillMethod=Image.FillMethod.Horizontal;
        for(int i=0;i<8;i++){
            var tile=Box(bar,"Tool "+i,(i-3.5f)*98,-21,92,90,Ink,14);
            w.slots[i]=tile;ToolIcon(tile.transform,i);
            w.badges[i]=Label(tile.transform,"",0,31,83,13,Paper);
            Label(tile.transform,Workshop.Names[i],0,-29,86,14,Paper);
        }
        var modal=Modal(canvas.transform);w.shop=modal.gameObject;
        var panel=Panel(modal,"Мастерская",0,0,922,658);
        Label(panel,"Мастерская", -208,266,384,36,Paper);
        w.balance=Label(panel,"",279,266,253,24,Mint);
        for(int i=0;i<8;i++){
            int id=i;
            var entry=Action(panel,"", -211,188-57*i,392,()=>w.Select(id),false,49);
            w.entries[i]=entry.GetComponentInChildren<TMP_Text>();
        }
        Box(panel,"Details",208,39,377,348,Ink,22);
        w.detail=Label(panel,"",208,46,350,26,Paper);
        w.detail.rectTransform.sizeDelta=new Vector2(350,294);
        w.buy=Action(panel,"",208,-180,376,w.Purchase,true);
        w.buttonLabel=w.buy.GetComponentInChildren<TMP_Text>();
        Action(panel,"Закрыть   Tab",208,-257,376,w.Toggle);
        Label(panel,"1–8  Выбор    /    E  Работа    /    R  Цвет",-210,-272,412,18,Mint);
        Action(panel,"Мебель",37,266,188,()=>w.Catalogue(true),true,50);
        w.shop.SetActive(false);
        var storeRoot=Modal(canvas.transform);
        w.store=storeRoot.gameObject;
        var showroom=Panel(storeRoot,"Каталог",0,0,1080,674);
        Label(showroom,"Мебель для дома",-270,268,458,36,Paper);
        Action(showroom,"Инструменты",346,268,284,()=>w.Catalogue(false),false,51);
        w.storeNote=Label(showroom,"",0,198,955,22,Mint);
        string[] groups={"Гостиная","Спальня","Кухня","Ванная и холл"};
        for(int col=0;col<4;col++){
            float x=(col-1.5f)*250;
            Label(showroom,groups[col],x,136,240,22,Gold);
            for(int row=0;row<5;row++){
                int index=col*5+row;
                var b=Action(showroom,Workshop.goods[index]+"   $"+Workshop.prices[index],x,76-row*62,234,()=>w.BeginPlace(index),false,50);
                b.GetComponentInChildren<TMP_Text>().fontSize=18;
            }
        }
        Label(showroom,"Выберите предмет для примерки. Деньги спишутся при установке.",0,-235,968,19,Paper);
        Label(showroom,"Tab   Закрыть     •     В доме   Delete   Демонтаж",0,-280,928,18,Mint);
        w.store.SetActive(false);

        var task=Box(bar,"Renovation",0,90,350,73,Ink,14);
        task.rectTransform.anchorMin=task.rectTransform.anchorMax=new Vector2(.5f,.5f);
        task.rectTransform.anchoredPosition=new Vector2(0,90);
        w.objective=Label(task.transform,"Ремонт",0,0,330,19,Mint);
        w.objective.rectTransform.sizeDelta=new Vector2(330,63);
        var pick=Modal(canvas.transform);w.picker=pick.gameObject;
        var card=Panel(pick,"Палитра",0,0,756,672);
        Label(card,"Палитра отделки",0,286,650,32,Paper);
        w.preview=Box(card,"Образец",-246,222,120,48,Paper,12);
        w.previewTitle=Label(card,"",-66,222,223,21,Paper);
        Action(card,"Вернуть исходный",184,222,280,()=>w.Preview(36),false,48);
        Label(card,"Цвета интерьера",0,-23,650,21,Mint);
        for(int n=0;n<36;n++){
            int id=n;
            var patch=Box(card,"Цвет "+n,(n%9-4)*72,(n<18?139:-88)-68*((n%18)/9),61,55,Paper,12);
            patch.raycastTarget=true;
            var button=patch.gameObject.AddComponent<Button>();
            button.targetGraphic=patch;w.colors[n]=button;
            button.onClick.AddListener(()=>w.Preview(id));
        }
        Action(card,"Отмена",-140,-256,255,()=>w.Palette(false));
        Action(card,"Выбрать",140,-256,255,()=>w.Palette(false,true),true);
        w.picker.SetActive(false);
        var banner=Box(canvas.transform,"Показ",0,0,600,84,Ink,18);
        banner.rectTransform.anchorMin=banner.rectTransform.anchorMax=new Vector2(.5f,1);
        banner.rectTransform.anchoredPosition=new Vector2(0,-65);
        w.visitStatus=Label(banner.transform,"",0,0,570,19,Paper);
        w.visitStatus.rectTransform.sizeDelta=new Vector2(570,72);
        banner.gameObject.SetActive(false);
        var saleRoot=Modal(canvas.transform);w.sale=saleRoot.gameObject;
        var sheet=Panel(saleRoot,"Продажа",0,0,708,534);
        Label(sheet,"Предложение покупателя",0,207,630,32,Paper);
        w.saleTitle=Label(sheet,"",0,156,634,24,Mint);
        w.offerText=Label(sheet,"",0,7,646,22,Paper);
        w.offerText.rectTransform.sizeDelta=new Vector2(646,258);
        Action(sheet,"Отклонить",-158,-201,290,w.Decline);
        w.accept=Action(sheet,"Продать",158,-201,290,w.Sell,true);
        w.sale.SetActive(false);
    }
}

public sealed class ToolProp
{
    int index=-1;
    GameObject root;
    Transform elbow;
    static Material material;
    void Part(int rgb,Vector3 position,Vector3 size,PrimitiveType type=PrimitiveType.Cube){
        var part=GameObject.CreatePrimitive(type);
        part.GetComponent<Collider>().enabled=false;
        part.transform.SetParent(root.transform,false);
        part.transform.localPosition=position;
        part.transform.localScale=size;
        if(!material)material=Resources.Load<Material>("Interiors/RoomShell");
        var renderer=part.GetComponent<Renderer>();
        renderer.sharedMaterial=material;
        var props=new MaterialPropertyBlock();
        props.SetColor("_BaseColor",new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
        renderer.SetPropertyBlock(props);
    }
    void Make(int tool){
        const int blue=0x328b8c,white=0xffedd0,gold=0xffaa35,navy=0x2a454a;
        root=new GameObject("Equipment "+tool);
        void stick(float h)=>Part(white,new Vector3(0,h*.37f,0),new Vector3(.033f,h,.033f));
        switch(tool){
        case 0:
            Part(gold,Vector3.zero,new Vector3(.15f,.19f,.15f),PrimitiveType.Sphere);break;
        case 1:
            stick(.71f);Part(blue,Vector3.up*.61f,new Vector3(.38f,.06f,.16f));
            Part(white,Vector3.up*.65f,new Vector3(.41f,.045f,.18f));break;
        case 2:
            stick(.64f);Part(blue,Vector3.up*.105f,new Vector3(.17f,.27f,.19f),PrimitiveType.Capsule);
            Part(gold,Vector3.up*.17f,new Vector3(.18f,.05f,.20f));
            Part(navy,Vector3.up*.56f,new Vector3(.34f,.065f,.17f));break;
        case 3:
            stick(.55f);
            for(int i=0;i<4;i++)Part(i%2==0?gold:white,Vector3.up*(.42f+i*.063f),new Vector3(.16f,.15f,.16f),PrimitiveType.Sphere);
            break;
        case 4:
            Part(gold,Vector3.up*.07f,new Vector3(.21f,.09f,.14f));
            Part(blue,Vector3.up*.125f,new Vector3(.21f,.025f,.14f));break;
        case 5:
            stick(.37f);Part(navy,new Vector3(.067f,.308f,0),new Vector3(.16f,.024f,.025f));
            Part(navy,new Vector3(.14f,.369f,0),new Vector3(.021f,.14f,.021f));
            Part(white,Vector3.up*.43f,new Vector3(.111f,.134f,.111f),PrimitiveType.Cylinder);
            root.transform.GetChild(3).localRotation=Quaternion.Euler(0,0,90);break;
        case 6:
            stick(.24f);Part(navy,Vector3.up*.186f,new Vector3(.165f,.064f,.06f));
            Part(gold,Vector3.up*.26f,new Vector3(.16f,.1f,.055f));break;
        case 7:
            Part(blue,Vector3.up*.085f,new Vector3(.185f,.18f,.24f));
            Part(navy,Vector3.up*.202f,new Vector3(.27f,.027f,.27f),PrimitiveType.Cylinder);break;
        }
    }
    public void Clear(){if(root)Object.Destroy(root);}
    static void Arm(Transform hip,string side,Vector3 goal,Vector3 front){
        var arm=hip.Find("Spine/Arm"+side);
        if(!arm)return;
        var joint=arm.Find("Elbow"+side);
        if(!joint)return;
        Vector3 delta=goal-arm.position;
        float u=Vector3.Distance(joint.position,arm.position),v=u*.92f;
        float d=Mathf.Clamp(delta.magnitude,.04f,u+v-.001f);
        var axis=delta.normalized;
        var pole=Vector3.ProjectOnPlane(Vector3.down-front*.42f+Vector3.Cross(Vector3.up,front)*(side=="R"?.53f:-.53f),axis).normalized;
        float x=(d*d+u*u-v*v)/(2*d);
        Vector3 bend=axis*x+pole*Mathf.Sqrt(Mathf.Max(0,u*u-x*x));
        arm.rotation=Quaternion.FromToRotation(joint.position-arm.position,bend)*arm.rotation;
        joint.rotation=Quaternion.FromToRotation(-joint.up,goal-joint.position)*joint.rotation;
    }
    float nextEmission;
    int painted=-1;
    public void Show(Animator a,int tool,DirtSpot dirt,int job,int grip,int variant){
        if(root)root.SetActive(false);
        var hip=a.transform.Find("Realtor/Hips");
        if(!hip)return;
        var shoulder=hip.Find("Spine/ArmR");if(!shoulder)return;
        if(grip>=0 && grip<SteamHouse.Furniture.Count){
            var box=SteamHouse.Furniture[grip].GetComponent<BoxCollider>();
            var dir=Vector3.ProjectOnPlane(box.transform.position-a.transform.position,Vector3.up).normalized;
            if(dir.sqrMagnitude<.01f)return;
            var side=Vector3.Cross(Vector3.up,dir);
            a.transform.rotation=Quaternion.LookRotation(dir);
            hip.position-=Vector3.up*.09f;
            var mid=hip.position+Vector3.up*.22f;
            Arm(hip,"R",box.ClosestPoint(mid+side*.31f),dir);
            Arm(hip,"L",box.ClosestPoint(mid-side*.31f),dir);
            return;
        }
        if(tool<0 || !dirt && job<0)return;
        if(index!=tool || !root){painted=-1;Clear();index=tool;Make(tool);}
        root.SetActive(true);
        if(job>=1000)dirt=null;
        var point=dirt?dirt.transform.position:Workshop.Local.Contact(job,a.transform.position);
        var normal=dirt?dirt.transform.up:tool==7?Vector3.up:Workshop.Local.SurfaceNormal(job);
        var front=Vector3.ProjectOnPlane(point-a.transform.position,Vector3.up).normalized;
        if(front.sqrMagnitude<.01f)front=a.transform.forward;
        a.transform.rotation=Quaternion.LookRotation(front);
        var across=Vector3.Cross(Vector3.up,front).normalized;
        var along=Vector3.Cross(across,normal).normalized;
        float t=Time.time;
        float size=dirt?1-dirt.ActionProgress*.78f:1;
        float length=0;
        switch(tool){
            case 0:point+=normal*(.06f+.15f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*7)),2));break;
            case 1:point+=across*(.21f*Mathf.Sin(t*6)*size);length=.67f;break;
            case 2:point+=along*(.2f*Mathf.Sin(t*4)*size);length=.59f;break;
            case 3:point+=(across*.13f*Mathf.Sin(t*10)+along*.09f*Mathf.Cos(t*5))*size;length=.69f;break;
            case 4:point+=(across*Mathf.Cos(t*9)+along*Mathf.Sin(t*9))*.105f*size;length=.14f;break;
            case 5:point+=Vector3.up*.32f*Mathf.Sin(t*4)+across*.19f*Mathf.Sin(t*1.9f);length=.48f;break;
            case 6:point+=across*.24f*Mathf.Sin(t*5)+Vector3.up*.07f*Mathf.Sin(t*10);length=.31f;break;
            case 7:point+=across*.15f*Mathf.Cos(t*5)+along*.08f*Mathf.Sin(t*10);length=.23f;break;
        }
        if(Time.time>=nextEmission && Time.timeScale>0){
            nextEmission=Time.time+.052f;
            WorkFX.Stroke(point,normal,tool,variant,job>=1000);
        }
        if((tool==5 || tool==6) && painted!=variant){
            var pad=root.transform.GetChild(tool==5?3:2).GetComponent<Renderer>();
            var block=new MaterialPropertyBlock();
            block.SetColor("_BaseColor",InteriorStyle.FinishColor(tool-5,variant));
            pad.SetPropertyBlock(block);painted=variant;
        }
        var spine=hip.Find("Spine");
        float crouch=Mathf.Clamp01((shoulder.position.y-point.y-length-.37f)*1.8f);
        hip.position-=Vector3.up*(crouch*.23f);
        spine.rotation=Quaternion.AngleAxis(crouch*32,across)*spine.rotation;
        Vector3 shaft=(point-shoulder.position).normalized;
        var hand=point-shaft*length;
        float reach=Vector3.Distance(hand,shoulder.position);
        if(reach>.46f)hip.position+=Vector3.ClampMagnitude(hand-shoulder.position,reach-.46f)*.64f;
        Arm(hip,"R",hand,front);
        if(tool is 1 or 2 or 3 or 5 or 7)Arm(hip,"L",hand+shaft*.13f,front);
        var z=Vector3.Cross(across,shaft);
        root.transform.SetPositionAndRotation(hand,z.sqrMagnitude>.001f?Quaternion.LookRotation(z,shaft):Quaternion.identity);
        if(tool==5)root.transform.GetChild(3).Rotate(Vector3.up,Mathf.Cos(t*4)*Time.deltaTime*680,Space.Self);
    }
}
public sealed class Moving
{
    static Moving live;
    static System.Collections.Generic.List<Rigidbody> Items=>SteamHouse.Furniture;
    public static int Grip=>Workshop.Local && live!=null?live.grip:-1;
    public static bool Holding=>Grip>=0;
    public static int Turn=>Holding?live.turn:0;
    int grip=-1,turn;
    readonly HousePurchaseRecord record;
    sealed class Load{
        public Vector3 offset,velocity;
        public float baseY;
        public int hands,previous,turn;
        public Vector3 sum;
        public bool up,occupied;
        public BoxCollider box;
    }
    readonly Load[] loads;
    public Moving(HousePurchaseRecord save){
        live=this;record=save;
        loads=new Load[Items.Count];
        bool restore=save?.furnishing?.Length==Items.Count;
        bool restoreAngles=restore && save.furnitureYaw?.Length==Items.Count;
        if(save!=null && !restoreAngles)save.furnitureYaw=Items.Select(rb=>rb.rotation.eulerAngles.y).ToArray();
        if(save!=null && !restore)save.furnishing=Items.Select(rb=>rb.position).ToArray();
        for(int i=0;i<loads.Length;i++){
            var rb=Items[i];
            loads[i]=new Load{box=rb.GetComponent<BoxCollider>(),baseY=rb.position.y};
            if(restore)rb.position=save.furnishing[i];
            if(restoreAngles)rb.rotation=Quaternion.Euler(0,save.furnitureYaw[i],0);
        }
    }
    public void ResetSlot(int i,Rigidbody rb){
        loads[i]=new Load{baseY=rb.position.y,box=rb.GetComponent<BoxCollider>()};
    }
    public static bool Busy(Rigidbody rb){
        int i=Items.IndexOf(rb);
        return live==null || i<0 || i>=live.loads.Length || live.loads[i].hands>0 || live.loads[i].up || live.loads[i].occupied;
    }
    public static void Toss(Rigidbody rb,Vector3 velocity){
        if(!Busy(rb))live.loads[Items.IndexOf(rb)].velocity=Vector3.ClampMagnitude(velocity,4);
    }
    bool Reach(int i,Vector3 pos,float distance){
        if(!loads[i].box.enabled)return false;
        var point=loads[i].box.ClosestPoint(pos);
        return (pos-point).sqrMagnitude<distance*distance &&
            !Physics.Linecast(pos,point,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore);
    }
    public void Register(Vector3 pos,int id,int seat,int direction){
        if(seat>=0){
            int index=Workshop.Local.SeatBody(seat);
            if(index>=0)loads[index].occupied=true;
            return;
        }
        if(id<0 || id>=loads.Length || !Reach(id,pos,1.55f))return;
        loads[id].turn+=direction;loads[id].hands++;loads[id].sum+=pos;
    }
    public string Tick(Workshop w,bool allowed){
        Vector3 pos=w.transform.position;
        if(!allowed || Keyboard.current?.qKey.isPressed!=true || grip>=0 && !Reach(grip,pos,1.55f))grip=-1;
        int focus=grip;
        if(focus<0 && allowed){
            float best=10;
            var cam=Camera.main;
            var dir=cam?Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up).normalized:w.transform.forward;
            for(int i=0;i<loads.Length;i++){
                if(!Reach(i,pos,1.12f))continue;
                var delta=loads[i].box.ClosestPoint(pos)-pos;
                float dot=Vector3.Dot(dir,delta.normalized);
                if(dot<-.15f)continue;
                float score=delta.magnitude-dot*.62f;
                if(score<best){focus=i;best=score;}
            }
            if(Keyboard.current?.qKey.isPressed==true)grip=focus;
        }
        var keys=Keyboard.current;
        turn=grip>=0 && keys!=null?(keys.xKey.isPressed?1:0)-(keys.zKey.isPressed?1:0):0;
        foreach(var l in loads){l.turn=0;l.hands=0;l.sum=Vector3.zero;l.occupied=false;}
        Register(pos,grip,w.pose==0?-1:w.seat,turn);
        SteamHouse.Participants(this);
        if(!SteamHouse.Guest)for(int i=0;i<loads.Length;i++)Step(i);
        if(focus<0)return "";
        var item=loads[focus];var rb=Items[focus];
        string weight=rb.mass+" кг";
        if(grip<0)return "    Q  "+weight+(rb.mass>20?" ×2":"")+(SteamHouse.Guest?"":"   Del  Убрать");
        return weight+"   /   "+(item.occupied?"Занято":item.hands*20<rb.mass?"Нужен второй игрок • оба держите Q":"Z / X  Поворот   •   отпусти Q, чтобы поставить");
    }
    void Step(int i){
        var l=loads[i];if(!l.box.enabled)return;var rb=Items[i];var p=rb.position;
        bool lift=!l.occupied && l.hands*20>=rb.mass;
        if(!lift && !l.up && l.velocity.sqrMagnitude<.005f && Mathf.Abs(p.y-l.baseY)<.001f)return;
        Vector3 to=p;
        float dt=Mathf.Min(Time.deltaTime,.05f);
        if(lift){
            var avg=l.sum/l.hands;
            if(!l.up || l.previous!=l.hands)l.offset=p-avg;
            to=avg+l.offset;l.velocity=Vector3.zero;
        }else{
            to+=l.velocity*dt;l.velocity*=Mathf.Exp(-3*dt);
        }
        to.y=l.baseY+(lift?.19f:0);
        l.up=lift;l.previous=l.hands;
        var next=Vector3.MoveTowards(p,to,dt*2.6f);
        var half=Vector3.Scale(l.box.size,rb.transform.lossyScale)*.5f;
        bool Blocked(Vector3 center,Quaternion rotation){
            foreach(var hit in Physics.OverlapBox(center,half*.98f,rotation,~0,QueryTriggerInteraction.Ignore)){
                if(hit.attachedRigidbody==rb || hit.transform.IsChildOf(rb.transform))continue;
                if(hit.attachedRigidbody && hit.attachedRigidbody.GetComponent<PlayerController>())continue;
                if(hit.bounds.max.y<=l.baseY-half.y+.018f)continue;
                return true;
            }
            return false;
        }
        if(Blocked(next,rb.rotation)){
            next=p;next.y=Mathf.MoveTowards(p.y,l.baseY,dt);l.velocity=Vector3.zero;
        }
        if(lift && l.turn!=0 && dt>0){
            // Both carriers can steer. Opposite inputs cancel and equal inputs keep the same speed.
            float angle=System.Math.Sign(l.turn)*90f*dt;
            int steps=Mathf.CeilToInt(Mathf.Abs(angle));
            for(int j=0;j<steps;j++){
                var candidate=Quaternion.AngleAxis(angle/steps,Vector3.up)*rb.rotation;
                var floor=next;floor.y=l.baseY;
                if(Blocked(next,candidate) || Blocked(floor,candidate))break;
                rb.rotation=candidate;
                if(record!=null){
                    record.furnitureYaw[i]=candidate.eulerAngles.y;
                    if(!SaveSystem.IsDirty)SaveSystem.MarkDirty();
                }
            }
        }
        rb.position=next;
        if(record!=null){
            next.y=l.baseY;
            if(record.furnishing[i]!=next){record.furnishing[i]=next;if(!SaveSystem.IsDirty)SaveSystem.MarkDirty();}
        }
    }
}

public static class WorkFX
{
    // One bounded emitter per shape, shared by local and remote work.
    static readonly ParticleSystem[] emitters=new ParticleSystem[3];
    static readonly Material[] materials=new Material[3];
    static readonly Texture2D[] masks=new Texture2D[3];
    static readonly System.Random rng=new System.Random();
    static float Rand()=> (float)rng.NextDouble();
    static ParticleSystem Emitter(int shape){
        if(emitters[shape])return emitters[shape];
        var source=Resources.Load<Material>("WorkParticles");
        if(!source)return null;
        var go=new GameObject("Work particles "+shape);
        var ps=go.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.maxParticles=192;main.playOnAwake=false;main.loop=true;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        main.gravityModifier=shape==0?.49f:0;
        var emission=ps.emission;emission.enabled=false;
        var form=ps.shape;form.enabled=false;
        var scale=ps.sizeOverLifetime;scale.enabled=true;
        scale.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0,.4f),new Keyframe(.13f,1),new Keyframe(.61f,.72f),new Keyframe(1,0)));
        var tex=masks[shape]=new Texture2D(64,64,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<64;i++)for(int j=0;j<64;j++){
            float x=Mathf.Abs((i-31.5f)/32),y=Mathf.Abs((j-31.5f)/32);
            float d=Mathf.Sqrt(x*x+y*y);
            float alpha=shape==2?Mathf.Clamp01((.88f-Mathf.Sqrt(x)-Mathf.Sqrt(y))*14):
                shape==1?Mathf.Clamp01((1-d)*1.45f):Mathf.Clamp01((.94f-d)*13);
            tex.SetPixel(i,j,new Color(1,1,1,alpha));
        }
        tex.Apply(true,true);
        var mat=materials[shape]=new Material(source);
        mat.SetTexture("_BaseMap",tex);
        var renderer=go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=mat;renderer.maxParticleSize=.055f;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();emitters[shape]=ps;return ps;
    }
    static void Emit(int shape,Vector3 p,Vector3 v,Color c,float size,float life){
        var ps=Emitter(shape);if(!ps)return;
        var e=new ParticleSystem.EmitParams{position=p,velocity=v,startLifetime=life,
            startColor=c,startSize=size,rotation=Rand()*90};
        ps.Emit(e,1);
    }
    public static void Stroke(Vector3 at,Vector3 n,int tool,int variant,bool repair){
        Vector3 jitter=new Vector3(Rand()-.5f,Rand()-.5f,Rand()-.5f);
        Vector3 p=at+n*.045f;
        if(tool==5 || tool==6){
            Color c=InteriorStyle.FinishColor(tool-5,variant);
            Emit(0,p,n*(.17f+Rand()*.34f)+jitter*.68f+Vector3.up*.29f,c,.018f+Rand()*.034f,.25f+Rand()*.14f);
        }else if(tool==2){
            var dir=Vector3.ProjectOnPlane(jitter,n).normalized;
            Emit(1,p+dir*.24f,-dir*.85f,new Color(.79f,.63f,.4f,.77f),.084f,.28f);
        }else if(repair || tool==7 || tool==0 || tool==3){
            Emit(1,p,jitter*.46f+Vector3.up*.28f,new Color(.92f,.77f,.54f,.47f),.1f+Rand()*.11f,.47f);
            if(tool==7 || repair)Emit(0,p,n*.58f+jitter,new Color(1,.72f,.37f),.034f,.28f);
        }else{
            Emit(0,p,n*.56f+jitter*.7f+Vector3.up*.23f,new Color(.53f,.93f,1,.82f),.038f,.29f);
            if(Rand()<.38f)Emit(2,p,jitter*.32f+Vector3.up*.19f,Color.white,.116f,.38f);
        }
    }
    public static void Burst(Vector3 p,bool ghost){
        for(int i=0;i<(ghost?27:10);i++){
            float a=Rand()*Mathf.PI*2;
            var v=new Vector3(Mathf.Cos(a),Rand()*1.4f+.35f,Mathf.Sin(a))*(ghost?.88f:.45f);
            Color c=ghost?Color.Lerp(new Color(.68f,.44f,1),Color.cyan,Rand()):
                Color.Lerp(new Color(1,.76f,.24f),Color.white,Rand());
            Emit(2,p,v,c,.12f+Rand()*.14f,.42f+Rand()*.34f);
        }
    }
    public static void Dispose(){
        for(int i=0;i<3;i++){
            if(emitters[i])Object.Destroy(emitters[i].gameObject);
            if(materials[i])Object.Destroy(materials[i]);
            if(masks[i])Object.Destroy(masks[i]);
            emitters[i]=null;
        }
    }
}
