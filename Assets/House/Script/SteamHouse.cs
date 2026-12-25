using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Steamworks;
using Steamworks.Data;
using Vector3=UnityEngine.Vector3;
using Object=UnityEngine.Object;

public class SteamHouse:MonoBehaviour
{
    const int Channel=27;
    const string Version="rieltor-test-13";
    static SteamHouse instance;
    Lobby? lobby;
    SteamId owner;
    static string house;
    static int seed;
    public static int HouseSeed=>seed;
    public static bool Guest {get;private set;}
    public static bool Online=>instance && instance.lobby.HasValue;
    public static int Layout(int local)=>Guest?seed:local;
    public static void Enter(string id,int layout){house=id;seed=layout;}
    public static List<Rigidbody> Furniture;
    PlayerInteractor player;
    DirtSpot[] dirt;
    Ghost[] ghosts;
    bool busy,ready;
    string notice;
    int operation;
    public static bool Busy=>instance && instance.busy;
    public static string Message=>instance && Time.unscaledTime<instance.until ? instance.notice : "";
    public static string Code=>Online ? ((ulong)instance.lobby.Value.Id).ToString() : "";
    public static int Players=>Online ? instance.lobby.Value.MemberCount : 0;
    public static void CancelJoin(){
        if(instance && !Online){
            instance.operation++;
            instance.busy=false;
            instance.until=0;
        }
    }
    public static void Connect(string input){
        if(!instance || Busy || Online)return;
        if(!instance.ready){instance.Say("Запусти Steam и перезапусти игру");return;}
        if(!ulong.TryParse(input.Trim(),System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture,out ulong id) ||
            (id>>56)!=1 || ((id>>52)&15)!=8 || (id & (1UL<<50))==0 || (uint)id==0){
            instance.Say("Проверь код лобби Steam");return;
        }
        instance.JoinById(id);
    }
    float next,until,lastWorld;
    readonly Dictionary<SteamId,Remote> avatars=new Dictionary<SteamId,Remote>();
    struct Sample
    {
        public float time,yaw,speed,progress,jump;
        public Vector3 pos;
        public int held,tool,job,level,grip,variant;
    }
    sealed class Remote
    {
        public Animator model;
        public int grip=-1,turn;
        public int pose,seat,job=-1,variant,tool; public readonly ToolProp prop=new ToolProp();
        public float done;
        public RectTransform badge;
        public Transform head;
        public bool Fresh=>frames.Count>0 && Time.unscaledTime-arrival<1;
        public Vector3 Latest=>frames[frames.Count-1].pos;
        public void PlaceName(Camera cam)
        {
            if(!badge || !model || !cam)return;
            var point=head?head.position+Vector3.up*.72f:model.transform.position+Vector3.up*2.15f;
            var screen=cam.WorldToScreenPoint(point);
            bool show=Fresh && !PauseMenu.IsPaused && screen.z>.2f && screen.z<22 &&
                !Physics.Linecast(cam.transform.position,point,LayerMask.GetMask("Walls"),QueryTriggerInteraction.Ignore);
            badge.gameObject.SetActive(show);
            if(show){
                badge.position=new Vector3(screen.x,screen.y,0);
                badge.localScale=Vector3.one*Mathf.Clamp(Screen.height/1000f,.7f,1.65f)/badge.parent.lossyScale.x;
            }
        }
        public Vector3 offset;
        readonly List<Sample> frames=new List<Sample>(10);
        float cursor,arrival;
        int action;
        public bool Push(Sample sample)
        {
            if(frames.Count>0){
                var last=frames[frames.Count-1];
                if(sample.time<=last.time)return false;
                if(sample.time-last.time>.55f || (last.pos-sample.pos).sqrMagnitude>16)frames.Clear();
            }
            if(frames.Count==0)cursor=sample.time-.125f;
            if(frames.Count==12)frames.RemoveAt(0);
            frames.Add(sample);
            arrival=Time.unscaledTime;
            return true;
        }
        AudioSource workSound;
        void PlayWork(Sample sample,bool stale,float dt)
        {
            var game=GameAudio.Instance;
            AudioClip wanted=null;
            if(!stale && pose==0 && sample.grip<0 && Workshop.Local){
                if(sample.held>0 && game)wanted=game.exorciseLoop;
                else if(sample.job>=0 || sample.held<0)
                    wanted=Workshop.Local.ToolClip(sample.job>=1000?4:sample.tool);
            }
            if(!wanted && !workSound)return;
            if(!workSound){
                var node=new GameObject("Steam player tools");
                node.transform.SetParent(model.transform,false);
                workSound=node.AddComponent<AudioSource>();
                workSound.playOnAwake=false;workSound.loop=true;workSound.volume=0;
                workSound.spatialBlend=1;workSound.dopplerLevel=0;
                workSound.rolloffMode=AudioRolloffMode.Linear;
                workSound.minDistance=3;workSound.maxDistance=15;
            }
            workSound.transform.position=model.transform.position+Vector3.up*.85f;
            if(wanted && workSound.clip!=wanted){
                workSound.Stop();workSound.clip=wanted;workSound.volume=0;
                workSound.pitch=sample.held>0?1f:Mathf.Pow(Workshop.Mult(sample.level),.18f);
                workSound.Play();
            }
            float gain=wanted?(game?game.sfxVolume:.7f)*.39f:0;
            workSound.volume=Mathf.MoveTowards(workSound.volume,gain,dt*5);
            if(!wanted && workSound.volume<=0 && workSound.clip){
                workSound.Stop();workSound.clip=null;
            }
        }
        public void Render()
        {
            if(!model || frames.Count==0)return;
            float dt=Time.unscaledDeltaTime;
            var newest=frames[frames.Count-1];
            // Run a little behind the sender. Adjust playback gradually as network delay changes.
            float ahead=newest.time-cursor;
            cursor=Mathf.Min(newest.time,cursor+dt*Mathf.Clamp(1+(ahead-.09f)*2,.9f,1.12f));
            while(frames.Count>1 && frames[1].time<=cursor)frames.RemoveAt(0);
            var a=frames[0];
            var b=frames.Count>1?frames[1]:a;
            float t=Mathf.InverseLerp(a.time,b.time,cursor);
            model.transform.SetPositionAndRotation(Vector3.Lerp(a.pos,b.pos,t)+offset,
                Quaternion.Euler(0,Mathf.LerpAngle(a.yaw,b.yaw,t),0));
            bool stale=Time.unscaledTime-arrival>.3f;
            float speed=stale?0:Mathf.Lerp(a.speed,b.speed,t);
            model.SetFloat("Speed",speed,.055f,dt);
            model.SetFloat("Progress",a.held==b.held?Mathf.Lerp(a.progress,b.progress,t):a.progress);
            PlayWork(a,stale,dt);
            int held=stale?0:a.held;
            int tool=a.tool,job=stale?-1:a.job,grip=stale?-1:a.grip,variant=a.variant;
            for(int j=1;j<=2;j++){
                float weight=held==0 || held<0 && tool!=0?0:j==2?1:1-Mathf.InverseLerp(.05f,.75f,speed);
                model.SetLayerWeight(j,Mathf.MoveTowards(model.GetLayerWeight(j),weight,dt*8));
                if(held!=0 && held!=action)
                    model.CrossFadeInFixedTime(model.GetLayerName(j)+(held>0?".Exorcise":".Clean"),.09f,j,0);
            }
            action=held;
            if(!stale && pose==0)Workshop.JumpPose(model,Mathf.Lerp(a.jump,b.jump,t));
            if(Workshop.Local)Workshop.Local.Pose(model,seat,pose,job>=0 && !stale);
            prop.Show(model,job>=1000?4:!stale && (job>=0 || held<0)?tool:-1,
                held<0?SteamHouse.Spot(-held-1):null,job,grip,variant);
        }
    }
    void LateUpdate(){
        if(avatars.Count==0)return;
        var cam=Camera.main;
        foreach(var remote in avatars.Values){remote.Render();remote.PlaceName(cam);}
    }
    public static void Participants(Moving m){
        if(!Online)return;
        foreach(var a in instance.avatars.Values)
            if(a.Fresh)m.Register(a.Latest,a.grip,a.pose==0?-1:a.seat,a.turn);
    }
    public static DirtSpot Spot(int index){
        if(!instance || instance.dirt==null)return null;
        return Array.Find(instance.dirt,x=>x && x.Index==index);
    }
    public static ulong ChooseTarget(){
        if(!Online || Guest)return 0;
        int count=1;
        ulong id=0;
        foreach(var entry in instance.avatars)
            if(entry.Value.Fresh && UnityEngine.Random.Range(0,++count)==0)id=entry.Key;
        return id;
    }
    public static bool PlayerInside(Vector3 pos,Vector3 half,Quaternion rot){
        if(!Online)return false;
        foreach(var remote in instance.avatars.Values){
            if(!remote.Fresh)continue;
            var d=Quaternion.Inverse(rot)*(remote.Latest-pos);
            if(Mathf.Abs(d.x)<half.x+.32f && Mathf.Abs(d.z)<half.z+.32f)return true;
        }
        return false;
    }
    public static bool FindTarget(ulong id,out Vector3 pos){
        pos=default;
        if(!Online || !instance.avatars.TryGetValue(id,out var remote) || !remote.Fresh)return false;
        pos=remote.Latest;return true;
    }
    public static void ScareTarget(ulong peer,float amount){
        if(peer==0){if(PlayerFear.Instance)PlayerFear.Instance.Scare(amount);return;}
        if(!Online || Guest || !instance.Member(peer))return;
        using var stream=new MemoryStream();
        using var writer=new BinaryWriter(stream);
        writer.Write(seed);writer.Write(false);writer.Write(-1f);writer.Write(amount);
        var bytes=stream.ToArray();
        SteamNetworking.SendP2PPacket(peer,bytes,bytes.Length,Channel,P2PSend.Reliable);
    }
    Dictionary<SteamId,float> previous=new Dictionary<SteamId,float>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        Guest=false;
        Application.runInBackground=true;
        if(instance)return;
        instance=new GameObject("Steam session").AddComponent<SteamHouse>();
        DontDestroyOnLoad(instance);
    }
    void Awake()
    {
        SceneManager.sceneLoaded+=Loaded;
        try
        {
            SteamClient.Init(480,false);
            ready=SteamClient.IsValid;
            SteamMatchmaking.OnChatMessage+=ReceiveChat;
            SteamFriends.OnGameLobbyJoinRequested+=Join;
            SteamNetworking.OnP2PSessionRequest+=Accept;
        }
        catch(Exception e){Debug.LogWarning("Steam offline: "+e.Message);}
    }
    void Loaded(Scene s,LoadSceneMode mode)
    {
        until=0;player=null;dirt=null;ghosts=null;avatars.Clear();previous.Clear();
        if(s.name=="Shop" && Guest && busy)
        {
            var menu=FindFirstObjectByType<HouseSelectionMenu>();
            GameSession.SelectedHouse=menu.allHouses.Find(h=>h.houseId==house);
            if(GameSession.SelectedHouse) {Invoke(nameof(Travel),.1f);return;}
            Say("Дом не найден");
        }
        if(s.name!="House") Leave();
        else {busy=false;lastWorld=Time.unscaledTime;}
    }
    void Travel(){if(Guest)SceneManager.LoadScene("House");}
    void Say(string message){notice=message;until=Time.unscaledTime+6;}
    public static void Invite(){
        if(instance && SceneManager.GetActiveScene().name=="House"){
            var pause=FindFirstObjectByType<PauseMenu>();
            if(pause && !PauseMenu.IsPaused)pause.Pause();
            if(!Guest && !Online)instance.Host();
        }
    }
    async void Host()
    {
        if(!ready){Say("Запусти Steam и перезапусти игру");return;}
        if(busy||Online||string.IsNullOrEmpty(house))return;
        busy=true;
        int token=++operation;
        Lobby? created=null;
        try{
            created=await SteamMatchmaking.CreateLobbyAsync(4);
            if(!this||token!=operation||SceneManager.GetActiveScene().name!="House"){created?.Leave();return;}
            if(!created.HasValue){Say("Не удалось создать лобби");return;}
            var room=created.Value;
            if(!room.SetFriendsOnly() || !room.SetData("project",Version) ||
               !room.SetData("layout",seed.ToString()) || !room.SetData("house",house) ||
               !room.SetJoinable(true)){
                room.Leave();Say("Steam не открыл лобби. Повтори попытку");return;
            }
            lobby=room;owner=SteamClient.SteamId;
            if(PauseMenu.IsPaused)GameFlow.ResetPause();
            Say("Доступ для друзей Steam");
        }catch(Exception e){created?.Leave();Debug.LogWarning(e.Message);Say("Ошибка создания лобби");}
        finally{if(token==operation)busy=false;}
    }
    void Join(Lobby request,SteamId sender)
    {
        if(new Friend(sender).IsFriend)JoinById(request.Id);
    }
    async void JoinById(SteamId id)
    {
        if(busy||Online)return;
        busy=true;
        int token=++operation;
        Lobby? joined=null;
        try{joined=await SteamMatchmaking.JoinLobbyAsync(id);}
        catch(Exception e){Debug.LogWarning(e.Message);}
        if(!this||token!=operation){if(joined.HasValue && (!Online || lobby.Value.Id!=joined.Value.Id))joined.Value.Leave();return;}
        if(!joined.HasValue){busy=false;Say("Лобби недоступно. Проверь код и дружбу в Steam");return;}
        var room=joined.Value;
        if(room.GetData("project")!=Version || !room.Owner.IsFriend ||
            string.IsNullOrEmpty(room.GetData("house")) ||
            !int.TryParse(room.GetData("layout"),out int layout))
        {room.Leave();busy=false;Say("Нужна та же версия игры и дружба с хозяином");return;}
        lobby=joined;owner=room.Owner.Id;
        house=room.GetData("house");seed=layout;Guest=true;
        SaveSystem.SaveIfDirty();GameFlow.ResetPause();SceneManager.LoadScene("Shop");
    }
    public static bool SendChat(string message)=>Online && instance.lobby.Value.SendChatString(message);
    void ReceiveChat(Lobby room,Friend sender,string message){
        if(Online && room.Id==lobby.Value.Id && Member(sender.Id))
            LobbyChat.Display(sender.Name,message);
    }
    bool Member(SteamId id)=>Online && lobby.Value.Members.Any(m=>m.Id==id);
    void Accept(SteamId id){if(Member(id))SteamNetworking.AcceptP2PSessionWithUser(id);}
    void Leave()
    {
        if(lobby.HasValue){
            foreach(var m in lobby.Value.Members)if(m.Id!=SteamClient.SteamId)SteamNetworking.CloseP2PSessionWithUser(m.Id);
            lobby.Value.Leave();
        }
        operation++;lobby=null;Guest=false;busy=false;
    }
    void OnDestroy()
    {
        SceneManager.sceneLoaded-=Loaded;
        if(!ready)return;
        SteamNetworking.OnP2PSessionRequest-=Accept;
        SteamMatchmaking.OnChatMessage-=ReceiveChat;
        SteamFriends.OnGameLobbyJoinRequested-=Join;
        Leave();SteamClient.Shutdown();
    }
    static void Write(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
    static Vector3 Read(BinaryReader r){
        var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        if(!(p.sqrMagnitude<1000000))throw new InvalidDataException();
        return p;
    }
    static float Number(BinaryReader r){
        float n=r.ReadSingle();if(!(Mathf.Abs(n)<10000))throw new InvalidDataException();return n;
    }
    void Update()
    {
        if(!Workshop.Shopping && !LobbyChat.Typing && Keyboard.current?.f6Key.wasPressedThisFrame==true)Invite();
        if(!ready)return;
        SteamClient.RunCallbacks();

        if(!Online||busy||SceneManager.GetActiveScene().name!="House")return;
        if(Guest && lobby.Value.Owner.Id!=owner){
            Leave();GameFlow.ResetPause();SceneManager.LoadScene("Shop");return;
        }
        if(!player || dirt==null){
            player=FindFirstObjectByType<PlayerInteractor>();
            if(!player||!HouseRuntimeState.CurrentHouseCondition)return;
            dirt=FindObjectsByType<DirtSpot>(FindObjectsSortMode.None);
            ghosts=FindObjectsByType<Ghost>(FindObjectsSortMode.None);
            if(Guest)foreach(var rb in Furniture)rb.isKinematic=true;
        }
        for(int i=0;i<64;i++){
            var packet=SteamNetworking.ReadP2PPacket(Channel);
            if(!packet.HasValue)break;
            var msg=packet.Value;
            if(!Member(msg.SteamId)||msg.Data.Length>8192)continue;
            try{Receive(msg.SteamId,new BinaryReader(new MemoryStream(msg.Data)));}
            catch(IOException){}catch(InvalidDataException){}
        }
        // Give queued snapshots a chance to refresh the timeout after a focus change.
        if(Guest && Time.unscaledTime-lastWorld>20 && !SteamNetworking.IsP2PPacketAvailable(Channel)){
            Leave();GameFlow.ResetPause();SceneManager.LoadScene("Shop");return;
        }
        if(Time.unscaledTime<next)return;
        next=Time.unscaledTime+.067f;
        foreach(var key in avatars.Keys.Where(k=>!Member(k)).ToArray()){
            if(avatars[key].model)Destroy(avatars[key].model.gameObject);
            avatars[key].prop.Clear();
            if(avatars[key].badge)Destroy(avatars[key].badge.gameObject);
            avatars.Remove(key);previous.Remove(key);
        }
        using var buffer=new MemoryStream();
        using var w=new BinaryWriter(buffer);
        w.Write(seed);w.Write(Guest);w.Write(Time.unscaledTime);
        Write(w,player.transform.position);
        var anim=player.GetComponentInChildren<Animator>();
        if(!anim)return;
        w.Write(anim.transform.eulerAngles.y);w.Write(anim.GetFloat("Speed"));
        var target=player.HeldTarget;
        w.Write(target && target is Ghost g ? g.Index+1:target && target is DirtSpot d ? -1-d.Index:0);
        w.Write(anim.GetFloat("Progress"));w.Write(Workshop.Local?Workshop.Local.jump:0f);
        if(!Workshop.Local)return;
        w.Write((short)Moving.Grip);w.Write((sbyte)Moving.Turn);
        Workshop.Local.Write(w);
        if(!Guest){
            w.Write((byte)avatars.Count);
            foreach(var entry in avatars){w.Write((ulong)entry.Key);w.Write(entry.Value.done);}
        }
        if(!Guest){
            var state=HouseRuntimeState.CurrentHouseCondition;
            for(int i=0;i<state.TotalDirtSpots;i++){
                var spot=Array.Find(dirt,x=>x && x.Index==i);
                w.Write(spot?spot.ActionProgress:1f);
            }
            for(int i=0;i<state.TotalGhosts;i++){
                var ghost=Array.Find(ghosts,x=>x && x.Index==i);
                w.Write(ghost?ghost.ActionProgress:1f);
                if(ghost && ghost.ActionProgress<1){w.Write(ghost.Present);Write(w,ghost.transform.position);w.Write(ghost.Heading);}
            }
            foreach(var rb in Furniture){
                bool active=rb.GetComponent<BoxCollider>().enabled;
                w.Write(active);
                if(active){Write(w,rb.position);w.Write(rb.rotation.eulerAngles.y);}
            }
        }
        var bytes=buffer.ToArray();
        foreach(var m in lobby.Value.Members)if(m.Id!=SteamClient.SteamId)
            SteamNetworking.SendP2PPacket(m.Id,bytes,bytes.Length,Channel,bytes.Length>1100?P2PSend.Reliable:P2PSend.Unreliable);
    }
    void Receive(SteamId peer,BinaryReader r)
    {
        if(r.ReadInt32()!=seed||r.ReadBoolean()!=(peer!=owner))return;
        float stamp=r.ReadSingle();
        if(stamp==-1 && Guest && peer==owner){
            float damage=Mathf.Clamp(Number(r),0,100);
            if(PlayerFear.Instance)PlayerFear.Instance.Scare(damage);
            return;
        }
        if(!(stamp>=0 && stamp<1e8f))return;
        Vector3 pos=Read(r);float yaw=Number(r),speed=Number(r);
        int held=r.ReadInt32();float progress=Number(r);float jumping=Number(r);
        if(!Workshop.Local)return;
        int grip=r.ReadInt16();int turn=r.ReadSByte();
        if(turn < -1 || turn > 1)return;
        int tool=r.ReadByte(),level=r.ReadByte(),pose=r.ReadByte(),seat=r.ReadInt16();
        int job=r.ReadInt16(),variant=r.ReadByte();
        if(tool>7 || level>3 || variant>36)return;
        if(!avatars.TryGetValue(peer,out var avatar)){
            var source=player.GetComponentInChildren<Animator>();
            if(!source || source.transform==player.transform)return;
            var model=Instantiate(source,pos,Quaternion.Euler(0,yaw,0));
            model.transform.localScale=source.transform.lossyScale;
            model.applyRootMotion=false;
            avatar=new Remote{model=model,offset=source.transform.position-player.transform.position};
            avatar.head=model.transform.Find("Realtor/Hips/Spine/Head");
            avatar.badge=HomeUI.PeerBadge(new Friend(peer).Name);
            avatars.Add(peer,avatar);
        }
        if(!avatar.Push(new Sample{time=stamp,jump=Mathf.Clamp(jumping,-1,1),pos=pos,yaw=yaw,speed=Mathf.Clamp(speed,0,8),
            held=held,tool=tool,job=job,level=level,grip=grip,variant=variant,progress=Mathf.Clamp01(progress)}))return;
        if(peer==owner){
            Workshop.Local.Read(r);
            int count=r.ReadByte();
            for(int j=0;j<count;j++){
                ulong id=r.ReadUInt64();float done=Number(r);
                if(id==(ulong)SteamClient.SteamId && Workshop.Local.job>=0)Workshop.Local.progress=Mathf.Clamp01(done);
            }
        }
        avatar.grip=grip;avatar.turn=turn;
        avatar.pose=Workshop.Local.ValidSeat(seat,pose,pos)?pose:0;avatar.seat=seat;
        if(avatar.job!=job || avatar.variant!=variant)avatar.done=0;
        avatar.job=job;avatar.variant=variant;avatar.tool=tool;
        if(!Guest){
            previous.TryGetValue(peer,out var last);
            float dt=Mathf.Clamp(Time.time-last,0,.11f);previous[peer]=Time.time;
            Component item=held>0?(Component)Array.Find(ghosts,x=>x&&x.Index==held-1&&x.Present):
                Array.Find(dirt,x=>x&&x.Index==-held-1);
            if(avatar.pose==0 && held==0 && job>=0)
                Workshop.Local.Work(job,tool,variant,pos,dt*(job>=1000?1:Workshop.Mult(level)),ref avatar.done);
            if(avatar.pose==0 && held!=0 && item && player.CanHold(item,pos)){
                if(item is DirtSpot spot && spot.Tool!=tool)return;
                ((IInteractable)item).OnInteractHeld(null,dt*(item is DirtSpot?Workshop.Mult(level):1));
            }
        }
        if(peer!=owner)return;
        lastWorld=Time.unscaledTime;
        var tracker=HouseRuntimeState.CurrentHouseCondition;
        for(int i=0;i<tracker.TotalDirtSpots;i++){
            float amount=Number(r);
            var spot=Array.Find(dirt,x=>x&&x.Index==i);
            if(spot)spot.Sync(amount);
        }
        for(int i=0;i<tracker.TotalGhosts;i++){
            float amount=Number(r);
            var g=Array.Find(ghosts,x=>x&&x.Index==i);
            bool visible=amount<1 && r.ReadBoolean();
            Vector3 at=amount<1?Read(r):Vector3.zero;
            float heading=amount<1?Number(r):0;
            if(g)g.Sync(amount,visible,at,heading);
        }
        foreach(var rb in Furniture){
            if(!r.ReadBoolean())continue;
            var at=Read(r);rb.position=at;rb.rotation=Quaternion.Euler(0,Number(r),0);
        }
    }
}
