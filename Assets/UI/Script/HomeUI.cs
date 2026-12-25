using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

// Bind a shared runtime layout to the existing scene controllers before Start.
public static partial class HomeUI
{
    static readonly Color32 Ink=new Color32(29,64,62,255), Paper=new Color32(255,246,221,255),
        Gold=new Color32(255,185,71,255), Mint=new Color32(151,230,190,255),
        Slate=new Color32(42,104,94,255), Muted=new Color32(255,239,207,255),
        Border=new Color32(249,208,141,255), Shade=new Color32(21,39,41,167);
    static Texture2D fade;
    static Sprite rounded;
    static Sprite Round
    {
        get
        {
            if(rounded)return rounded;
            var tex=new Texture2D(80,80,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int x=0;x<80;x++)
            for(int y=0;y<80;y++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-39.5f)-3);
                float dy=Mathf.Max(0,Mathf.Abs(y-39.5f)-3);
                tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(36.5f-Mathf.Sqrt(dx*dx+dy*dy))));
            }
            tex.Apply(false,true);
            rounded=Sprite.Create(tex,new Rect(0,0,80,80),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*38);
            return rounded;
        }
    }

    static RectTransform R(Transform parent,string name,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }
    static void Stretch(RectTransform r)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=r.offsetMax=Vector2.zero;
    }
    static Image Box(Transform parent,string name,float x,float y,float w,float h,Color c,float radius=16)
    {
        var im=R(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
        im.raycastTarget=false;im.color=c;
        if(radius>0){im.sprite=Round;im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=36/radius;}
        return im;
    }
    static TextMeshProUGUI Label(Transform parent,string str,float x,float y,float width,int size,Color c,
        TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=true)
    {
        var t=R(parent,"Text",x,y,width,size*1.56f).gameObject.AddComponent<TextMeshProUGUI>();
        t.text=str;t.fontSize=size;t.color=c;t.raycastTarget=false;t.alignment=align;
        t.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.enableAutoSizing=true;t.fontSizeMin=size*.67f;t.fontSizeMax=size;
        t.overflowMode=TextOverflowModes.Ellipsis;
        return t;
    }
    static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h)
    {
        var root=R(parent,name,x,y,w,h);
        Box(root,"Shadow",0,-8,w+4,h+4,new Color32(9,10,25,82),28);
        Box(root,"Edge",0,0,w,h,Border,26);
        Box(root,"Surface",0,0,w-7,h-7,new Color32(25,69,66,255),25).raycastTarget=true;
        return root;
    }
    static RectTransform Modal(Transform parent)
    {
        var blocker=Box(parent,"Backdrop",0,0,0,0,Shade,0);
        Stretch(blocker.rectTransform);blocker.raycastTarget=true;
        return blocker.rectTransform;
    }
    static Button Action(Transform p,string title,float x,float y,float width,UnityAction click,bool primary=false,float h=58)
    {
        Box(p,"Button shadow",x,y-5,width,h,new Color32(27,39,34,134),h*.48f);
        var face=Box(p,title,x,y,width,h,Color.white,h*.48f);
        Box(face.transform,"Glint",0,h*.38f,width*.74f,2,new Color32(255,249,218,81),1);
        face.raycastTarget=true;
        var b=face.gameObject.AddComponent<Button>();
        b.targetGraphic=face;
        var colors=b.colors;
        colors.normalColor=primary?Gold:Slate;
        colors.highlightedColor=primary?new Color32(255,216,135,255):new Color32(55,135,117,255);
        colors.selectedColor=colors.highlightedColor;
        colors.pressedColor=primary?new Color32(241,153,51,255):new Color32(23,73,64,255);
        colors.disabledColor=primary?new Color32(147,148,157,255):new Color32(76,90,81,255);
        colors.fadeDuration=.105f;b.colors=colors;
        if(click!=null)b.onClick.AddListener(click);
        Label(face.transform,title,0,0,width-20,22,primary?Ink:Paper);
        return b;
    }
    static void Brand(Transform p,float x,float y)
    {
        var icon=R(p,"House mark",x,y,52,52);
        Box(icon,"House",0,-6,34,27,Gold,4);
        Box(icon,"Door",0,-12,10,16,Ink,2);
        for(int s=-1;s<=1;s+=2)
            Box(icon,"Roof",s*10,11,31,7,Gold,3).transform.localRotation=Quaternion.Euler(0,0,-s*39);
    }
    static void SliderRow(Transform p,string name,float y,float val,float min,float max,UnityAction<float> apply)
    {
        Label(p,name,-67,y+22,326,22,Paper,TextAlignmentOptions.Left);
        var number=Label(p,"",166,y+22,128,21,Mint,TextAlignmentOptions.Right);
        var area=R(p,name,0,y-12,460,32);
        var track=Box(area,"Track",0,0,460,9,Slate,4);
        Box(area,"Hit area",0,0,460,34,Color.clear,0).raycastTarget=true;
        var fill=Box(track.transform,"Amount",0,0,0,0,Mint,4);
        Stretch(fill.rectTransform);
        var handleArea=R(area,"Handle area",0,0,460,23);
        var knob=Box(handleArea,"Knob",0,0,23,0,Gold,12);
        var slider=area.gameObject.AddComponent<Slider>();
        slider.targetGraphic=knob;slider.minValue=min;slider.maxValue=max;
        slider.fillRect=fill.rectTransform;slider.handleRect=knob.rectTransform;
        slider.SetValueWithoutNotify(val);
        void Show(float v)=>number.text=max==1?Mathf.RoundToInt(100*v)+"%":v.ToString("0.0")+"x";
        Show(val);
        slider.onValueChanged.AddListener(v=>{Show(v);apply(v);});
    }
    static GameObject Settings(Transform canvas,UnityAction back)
    {
        var root=Modal(canvas);
        var panel=Panel(root,"Settings",0,0,570,592);
        Label(panel,"Настройки",0,234,460,37,Paper);
        SliderRow(panel,"Общая громкость",139,GameSettings.MasterVolume,0,1,GameSettings.SetMasterVolume);
        SliderRow(panel,"Музыка",54,SunnyRadio.Volume,0,1,SunnyRadio.SetVolume);
        SliderRow(panel,"Чувствительность камеры",-31,GameSettings.CameraSensitivity,.2f,3,GameSettings.SetCameraSensitivity);
        Label(panel,"Полный экран",-71,-123,318,22,Paper,TextAlignmentOptions.Left);
        var mode=Action(panel,GameSettings.Fullscreen?"Вкл.":"Выкл.",168,-123,124,null,false,47);
        mode.onClick.AddListener(()=>{
            GameSettings.SetFullscreen(!GameSettings.Fullscreen);
            mode.GetComponentInChildren<TMP_Text>().text=GameSettings.Fullscreen?"Вкл.":"Выкл.";
            GameAudio.PlayUiClick();
        });
        Action(panel,"Готово",0,-222,460,back,true);
        root.gameObject.SetActive(false);return root.gameObject;
    }
    static RectTransform Dialog(Transform parent,string title,out TextMeshProUGUI text)
    {
        var shade=Modal(parent);
        var panel=Panel(shade,"Question",0,0,604,310);
        Label(panel,title,0,91,540,32,Gold);
        text=Label(panel,"",0,9,518,23,Paper,TextAlignmentOptions.Center,false);
        text.rectTransform.sizeDelta=new Vector2(518,92);
        text.textWrappingMode=TextWrappingModes.Normal;
        return panel;
    }
    static void Hide(GameObject o){if(o)o.SetActive(false);}

    public static void Build(Canvas canvas,HouseSelectionMenu shop)
    {
        var main=canvas.GetComponent<MainMenu>();
        var pause=canvas.GetComponent<PauseMenu>();
        var hud=canvas.GetComponent<GameHUD>();
        if(!main&&!pause&&!shop)return;
        var parent=canvas.transform;
        if(!hud)
        {
            var scaler=canvas.GetComponent<CanvasScaler>();
            if(scaler){
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(1440,810);
                scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            }
            var bg=parent.Find("background");
            if(bg && bg.TryGetComponent(out Image art) && art.sprite)
            {
                var tex=Resources.Load<Texture2D>("Riviera");
                if(tex){
                    art.enabled=false;
                    var r=R(parent,"Riviera",0,0,0,0);
                    r.SetAsFirstSibling();Stretch(r);
                    var raw=r.gameObject.AddComponent<RawImage>();
                    raw.texture=tex;raw.raycastTarget=false;
                    r.gameObject.AddComponent<CoastCover>().Fit();
                }
                art.raycastTarget=false;
            }
        }
        var layer=R(parent,"Rieltor UI",0,0,0,0);Stretch(layer);
        if(main)
        {
            Hide(main.mainPanel);Hide(main.settingsPanel);Hide(main.confirmNewGamePanel);
            var page=R(layer,"Home",0,0,0,0);Stretch(page);
            main.mainPanel=page.gameObject;
            var wash=R(page,"Leaf shade",0,0,0,0);Stretch(wash);
            if(!fade){
                fade=new Texture2D(128,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                for(int i=0;i<128;i++)fade.SetPixel(i,0,new Color(.034f,.118f,.114f,.74f*(1-Mathf.SmoothStep(0,1,i/74f))));
                fade.Apply(false,true);
            }
            var veil=wash.gameObject.AddComponent<RawImage>();veil.texture=fade;veil.raycastTarget=false;
            var panel=R(page,"Menu",-421,0,446,535);
            var sign=R(panel,"Sign",0,157,450,155);
            sign.localRotation=Quaternion.Euler(0,0,3.5f);
            for(int j=-1;j<=1;j+=2)
            {
                Box(sign,"Roof",j*40,81,95,9,Gold,4).transform.localRotation=Quaternion.Euler(0,0,-j*29);
                Box(sign,"Line",j*141,58,100,4,Gold,2);
            }
            Box(sign,"Chimney",51,84,12,27,Gold,2);
            for(int j=0;j<2;j++)
                Label(sign,"РИЕЛТОР",0,j*6-6,490,90,j==0?Ink:Paper).characterSpacing=1;
            Box(sign,"Underscore",0,-57,344,5,Gold,2);
            bool existing=Application.isPlaying ? MainMenu.HasSave() : true;
            main.continueButton=Action(panel,"Продолжить",0,existing?24:-44,339,main.Continue,existing);
            main.firstSelected=Action(panel,"Новая игра",0,existing?-44:24,339,main.NewGame,!existing).gameObject;
            Action(panel,"Подключиться",0,-112,339,()=>ShowJoin(layer,page));
            Action(panel,"Настройки",0,-180,339,main.OpenSettings);
            Action(panel,"Выход",0,-248,339,main.QuitGame);
            main.settingsPanel=Settings(layer,main.CloseSettings);
            var confirm=Dialog(layer,"Начать заново?",out var explain);
            explain.text="Текущий прогресс будет удалён.\nНачать новую игру?";
            Action(confirm,"Отмена",-133,-88,245,main.CancelNewGame);
            Action(confirm,"Начать",133,-88,245,main.ConfirmNewGame,true);
            main.confirmNewGamePanel=confirm.parent.gameObject;Hide(main.confirmNewGamePanel);
        }
        if(shop) { Shop(layer,shop,pause); if(pause) pause.purchaseDialog=shop; }
        if(hud && hud.promptText)
        {
            var prompt=hud.promptText;
            prompt.rectTransform.sizeDelta=new Vector2(544,60);
            prompt.rectTransform.anchoredPosition=new Vector2(0,175);
            prompt.alignment=TextAlignmentOptions.Center;prompt.fontSize=21;prompt.color=Paper;
            prompt.textWrappingMode=TextWrappingModes.NoWrap;
            prompt.enableAutoSizing=true;prompt.fontSizeMin=14;prompt.fontSizeMax=21;
            prompt.fontStyle=FontStyles.Bold;prompt.raycastTarget=false;
            var backing=Box(prompt.transform.parent,"Action bar",0,175,550,60,Ink);
            backing.rectTransform.anchorMin=backing.rectTransform.anchorMax=new Vector2(.5f,0);
            backing.transform.SetSiblingIndex(prompt.transform.GetSiblingIndex());
            backing.gameObject.AddComponent<PromptBackdrop>().label=prompt;
        }
        if(pause && !shop)BuildChat(layer);
        if(pause)
        {
            Hide(pause.pausePanel);Hide(pause.settingsPanel);
            var modal=Modal(layer);
            if(hud) modal.gameObject.AddComponent<FitOverlay>();
            var panel=Panel(modal,"Pause",0,0,456,shop?460:666);
            float top=shop?165:270;
            Label(panel,"Пауза",0,top,380,39,Paper);
            pause.firstSelected=Action(panel,"Продолжить",0,top-89,360,pause.Resume,true).gameObject;
            Action(panel,"Настройки",0,top-160,360,pause.OpenSettings);
            if(!shop)Action(panel,"К выбору дома",0,top-231,360,pause.LeaveHouse);
            Action(panel,"Главное меню",0,top-(shop?231:302),360,pause.GoToMainMenu);
            Action(panel,"Выйти из игры",0,top-(shop?302:373),360,pause.QuitGame);
            if(!shop){
                Box(panel,"Divider",0,-157,352,2,Slate,0);
                var title=Label(panel,"",0,-185,380,19,Mint);
                var number=Label(panel,"",0,-222,388,27,Paper);
                var copy=Action(panel,"Создать лобби",0,-279,360,SteamLobbyPanel.CopyOrCreate,false,52);
                var view=panel.gameObject.AddComponent<SteamLobbyPanel>();
                view.title=title;view.number=number;view.button=copy;
            }
            pause.pausePanel=modal.gameObject;Hide(pause.pausePanel);
            pause.settingsPanel=Settings(layer,pause.CloseSettings);
            if(hud)pause.settingsPanel.AddComponent<FitOverlay>();
        }
    }

    static RectTransform nameLayer;
    public static RectTransform PeerBadge(string nick)
    {
        if(!nameLayer)return null;
        string clean=string.IsNullOrWhiteSpace(nick)?"Игрок":nick.Replace("\n"," ").Replace("\r"," ").Replace("\t"," ");
        var badge=Box(nameLayer,"Steam name",0,0,210,32,new Color32(18,53,50,222),14);
        var label=Label(badge.transform,"",0,0,190,18,Paper);
        label.richText=false;
        label.text=clean;
        float width=Mathf.Clamp(label.preferredWidth+26,72,218);
        badge.rectTransform.sizeDelta=new Vector2(width,32);
        label.rectTransform.sizeDelta=new Vector2(width-18,29);
        return badge.rectTransform;
    }
    static void BuildChat(Transform layer)
    {
        nameLayer=R(layer,"Player names",0,0,0,0);
        Stretch(nameLayer);
        nameLayer.SetAsFirstSibling();
        var root=R(layer,"Steam chat",0,0,474,238);
        root.anchorMin=root.anchorMax=root.pivot=new Vector2(0,.5f);
        root.anchoredPosition=Vector2.zero;
        void AlignLeft(RectTransform element,float y){
            element.anchorMin=element.anchorMax=element.pivot=new Vector2(0,.5f);
            element.anchoredPosition=new Vector2(0,y);
        }
        var chat=root.gameObject.AddComponent<LobbyChat>();
        chat.history=Box(root,"Messages",0,0,474,178,new Color32(16,50,50,224),18);
        AlignLeft(chat.history.rectTransform,0);
        chat.lines=Label(chat.history.transform,"",0,0,440,19,Paper,TextAlignmentOptions.BottomLeft);
        chat.lines.rectTransform.sizeDelta=new Vector2(440,152);
        chat.lines.richText=false;chat.lines.enableAutoSizing=false;
        chat.lines.textWrappingMode=TextWrappingModes.Normal;
        chat.lines.overflowMode=TextOverflowModes.Truncate;
        chat.hint=Label(root,"Enter   /   Чат лобби",0,-123,230,18,Paper);
        AlignLeft(chat.hint.rectTransform,-123);
        chat.hint.outlineColor=Ink;
        chat.hint.outlineWidth=.28f;
        var bar=Box(root,"Chat input",0,-122,474,46,Paper);
        AlignLeft(bar.rectTransform,-122);
        bar.gameObject.SetActive(false);
        var viewport=R(bar.transform,"Viewport",0,0,440,40);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value=Label(viewport,"",0,0,440,20,Ink,TextAlignmentOptions.Left);
        value.richText=false;value.enableAutoSizing=false;
        var input=bar.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic=bar;input.textViewport=viewport;input.textComponent=value;
        input.placeholder=Label(viewport,"Сообщение   /   Enter отправить",0,0,440,18,Slate,TextAlignmentOptions.Left);
        input.characterLimit=160;input.richText=false;
        input.lineType=TMP_InputField.LineType.SingleLine;
        chat.input=input;
        chat.history.gameObject.SetActive(false);
        chat.hint.gameObject.SetActive(false);
    }

    static void ShowJoin(Transform layer,RectTransform page)
    {
        SteamHouse.CancelJoin();
        page.gameObject.SetActive(false);
        var root=Modal(layer);
        var panel=Panel(root,"Steam",0,0,610,404);
        Label(panel,"Подключиться",0,146,544,36,Paper);
        Label(panel,"Введи код из меню паузы друга в Steam",0,89,552,21,Mint);
        var box=Box(panel,"Lobby ID",-65,24,390,64,Paper);
        box.raycastTarget=true;
        var viewport=R(box.transform,"Viewport",0,0,360,54);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value=Label(viewport,"",0,0,360,26,Ink);
        value.enableAutoSizing=false;value.richText=false;
        var hint=Label(viewport,"Код лобби",0,0,360,24,Slate);
        box.gameObject.SetActive(false);
        var input=box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic=box;input.textViewport=viewport;input.textComponent=value;
        input.placeholder=hint;input.characterLimit=20;
        input.characterValidation=TMP_InputField.CharacterValidation.Digit;
        input.lineType=TMP_InputField.LineType.SingleLine;
        Action(panel,"Вставить",202,24,128,()=>{input.text=GUIUtility.systemCopyBuffer.Trim();input.ActivateInputField();});
        var status=Label(panel,"",0,-44,566,20,Mint);
        void Back(){
            SteamHouse.CancelJoin();
            page.gameObject.SetActive(true);
            Object.Destroy(root.gameObject);
        }
        Action(panel,"Назад",-138,-125,250,Back);
        var go=Action(panel,"Подключиться",138,-125,250,()=>SteamHouse.Connect(input.text),true);
        input.onSubmit.AddListener(SteamHouse.Connect);
        var view=panel.gameObject.AddComponent<SteamLobbyPanel>();
        view.back=Back;view.title=status;view.button=go;
        box.gameObject.SetActive(true);
        input.Select();input.ActivateInputField();
    }

    static void Shop(Transform layer,HouseSelectionMenu shop,PauseMenu pause)
    {
        var old=shop.listContent.GetComponentInParent<ScrollRect>(true);
        if(old) Hide(old.gameObject);
        if(shop.playerMoneyText)Hide(shop.playerMoneyText.gameObject);
        Hide(shop.confirmPopup);
        var bg=Box(layer,"Shade",0,0,0,0,new Color32(19,48,46,127),0);
        Stretch(bg.rectTransform);
        var tablet=Panel(layer,"Listings",0,0,1050,592);
        Brand(tablet,-452,229);
        Label(tablet,"Выбор дома",-198,229,410,35,Paper,TextAlignmentOptions.Left);
        Box(tablet,"Wallet",356,229,257,56,Slate,20);
        Label(tablet,"Баланс",308,229,111,19,Muted,TextAlignmentOptions.Left);
        shop.playerMoneyText=Label(tablet,"",419,229,104,25,Mint,TextAlignmentOptions.Right);
        var viewport=R(tablet,"Viewport",0,-9,974,384);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll=viewport.gameObject.AddComponent<ScrollRect>();
        var content=R(viewport,"Listings",0,0,974,384);
        content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
        content.sizeDelta=new Vector2(974,Mathf.CeilToInt(shop.allHouses.Count/3f)*400-16);
        var grid=content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize=new Vector2(310,384);grid.spacing=new Vector2(22,16);
        grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=3;
        scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;
        scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=64;
        shop.listContent=content;
        if(pause) Action(tablet,"Меню",-405,-245,162,pause.Pause,false,46);
        Label(tablet,"Выберите дом для работы",260,-245,445,18,Muted,TextAlignmentOptions.Right,false);
        var confirm=Dialog(layer,"Покупка дома",out shop.confirmPopupText);
        shop.confirmYesButton=Action(confirm,"Купить",133,-88,245,null,true);
        shop.confirmNoButton=Action(confirm,"Отмена",-133,-88,245,null);
        shop.confirmPopup=confirm.parent.gameObject;Hide(shop.confirmPopup);
    }

    public static string HouseName(HouseData house)
    {
        switch(house.displayName)
        {
            case "House 1":return "Уютный домик";
            case "House 2":return "Семейный дом";
            case "House 3":return "Загородная вилла";
            default:return house.displayName;
        }
    }

    public static void Card(HouseListItemUI item,HouseData house,bool owned,bool afford)
    {
        var root=(RectTransform)item.transform;
        foreach(Transform t in root)t.gameObject.SetActive(false);
        foreach(var g in root.GetComponents<Graphic>())g.enabled=false;
        foreach(var layout in root.GetComponents<LayoutGroup>())layout.enabled=false;
        var fitter=root.GetComponent<ContentSizeFitter>();if(fitter)fitter.enabled=false;
        root.localScale=Vector3.one;
        var p=Box(root,"Property",0,0,310,384,new Color32(255,244,216,255),18);
        p.raycastTarget=true;
        var picture=Box(p.transform,"Photo",0,93,286,172,Color.white,0);
        picture.sprite=house.thumbnail;picture.preserveAspect=true;picture.enabled=house.thumbnail;
        if(int.TryParse(house.houseId,out int slot) && slot>=0 && slot<3)
        {
            var atlas=Resources.Load<Texture2D>("Coast");
            if(atlas)
            {
                picture.enabled=false;
                var photo=R(p.transform,"Villa",0,87,288,188).gameObject.AddComponent<RawImage>();
                photo.texture=atlas;photo.raycastTarget=false;
                photo.uvRect=new Rect(slot==1?.505f:.005f,slot==2?.006f:.506f,.49f,.488f);
            }
        }
        Label(p.transform,HouseName(house),0,-34,282,25,Ink);
        string status=owned?"В собственности":!house.isUnlocked?"Недоступно":!afford?"Недостаточно средств":"$"+house.purchasePrice;
        Label(p.transform,status,0,-79,275,23,owned?Slate:new Color32(145,71,29,255));
        item.buyButton=Action(p.transform,owned?"Войти":!house.isUnlocked?"Закрыто":afford?"Купить":"$"+house.purchasePrice,0,-142,262,null,true);
        item.buyButtonLabel=item.buyButton.GetComponentInChildren<TextMeshProUGUI>();
        item.buyButton.interactable=owned || (house.isUnlocked && afford);
    }
}

public sealed class CoastCover : MonoBehaviour
{
    public void Fit()
    {
        var image=GetComponent<RawImage>();
        if(!image || !image.texture)return;
        var rect=image.rectTransform.rect;
        if(rect.width<=0 || rect.height<=0)return;
        float ratio=rect.width*image.texture.height/(rect.height*image.texture.width);
        float w=Mathf.Min(1,ratio),h=Mathf.Min(1,1/ratio);
        image.uvRect=new Rect((1-w)*.5f,(1-h)*.5f,w,h);
    }
    void OnRectTransformDimensionsChange()=>Fit();
}

public sealed class FitOverlay : MonoBehaviour
{
    void LateUpdate()
    {
        var rect=((RectTransform)transform).rect;
        float s=Mathf.Clamp(Mathf.Min(rect.width/690,rect.height/720),.1f,1.35f);
        transform.GetChild(0).localScale=Vector3.one*s;
    }
}

public sealed class PromptBackdrop : MonoBehaviour
{
    public TMP_Text label;
    Image backing;
    void Awake()=>backing=GetComponent<Image>();
    void LateUpdate()=>backing.enabled=!PauseMenu.IsPaused && label && label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text);
}

public sealed class SteamLobbyPanel:MonoBehaviour
{
    public TMP_Text title,number;
    public Button button;
    public System.Action back;
    static float copiedUntil;
    public static void CopyOrCreate(){
        if(!SteamHouse.Online){SteamHouse.Invite();return;}
        GUIUtility.systemCopyBuffer=SteamHouse.Code;
        copiedUntil=Time.unscaledTime+2;
    }
    void Update(){
        button.interactable=!SteamHouse.Busy;
        if(back!=null){
            title.text=SteamHouse.Busy?"Подключение через Steam…":SteamHouse.Message;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true)back();
            return;
        }
        bool open=SteamHouse.Online;
        title.text=open?$"STEAM    /    КОД ЛОББИ    •    {SteamHouse.Players} из 4":"STEAM    /    ИГРА С ДРУЗЬЯМИ";
        number.text=open?SteamHouse.Code:SteamHouse.Busy?"Создание лобби…":
            string.IsNullOrEmpty(SteamHouse.Message)?"Создай лобби и передай код другу":SteamHouse.Message;
        button.GetComponentInChildren<TMP_Text>().text=open?
            (Time.unscaledTime<copiedUntil?"Код скопирован":"Копировать код"):"Создать лобби   F6";
    }
}

public sealed class LobbyChat:MonoBehaviour
{
    public Image history;
    public TMP_Text lines,hint;
    public TMP_InputField input;
    static LobbyChat current;
    static int closed=-1;
    public static bool Typing=>current && (current.open || closed==Time.frameCount);
    bool open;
    float visibleUntil;
    readonly System.Collections.Generic.List<string> log=new System.Collections.Generic.List<string>();
    void Awake(){current=this;}
    void OnDestroy(){if(current==this)current=null;}
    static string Clean(string text,int limit){
        if(string.IsNullOrEmpty(text))return "";
        var sb=new System.Text.StringBuilder(limit);
        foreach(char c in text){
            if(sb.Length==limit)break;
            if(!char.IsControl(c) && c!='\u2028' && c!='\u2029')sb.Append(c);
        }
        if(sb.Length>0 && char.IsHighSurrogate(sb[sb.Length-1]))sb.Length--;
        return sb.ToString().Trim();
    }
    public static void Display(string name,string message){
        if(!current)return;
        var body=Clean(message,160);
        if(body.Length==0)return;
        current.Append(Clean(name,24)+"  •  "+body);
    }
    void Append(string row){
        log.Add(row);
        if(log.Count>6)log.RemoveAt(0);
        string text=string.Join("\n",log);
        while(log.Count>1 && lines.GetPreferredValues(text,440,10000).y>152){
            log.RemoveAt(0);text=string.Join("\n",log);
        }
        lines.text=text;visibleUntil=Time.unscaledTime+9;
    }
    void Close(){
        open=false;closed=Time.frameCount;
        input.DeactivateInputField();
        input.gameObject.SetActive(false);
        if(UnityEngine.EventSystems.EventSystem.current)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }
    void Update(){
        var rect=((RectTransform)transform.parent).rect;
        transform.localScale=Vector3.one*Mathf.Clamp(Mathf.Min(rect.width/1150,rect.height/800),.25f,1.4f);
        bool show=!Workshop.Shopping && SteamHouse.Online && !PauseMenu.IsPaused;
        var k=UnityEngine.InputSystem.Keyboard.current;
        if(!show || k==null){
            if(open)Close();
        }else if(open && k.escapeKey.wasPressedThisFrame)Close();
        else if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame){
            if(!open){
                open=true;input.gameObject.SetActive(true);
                input.text="";input.Select();input.ActivateInputField();
            }else{
                string body=Clean(input.text,160);
                if(body.Length>0 && !SteamHouse.SendChat(body))Append("Не удалось отправить сообщение");
                Close();
            }
        }
        hint.gameObject.SetActive(show && !open);
        history.gameObject.SetActive(show && log.Count>0 && (open || Time.unscaledTime<visibleUntil));
    }
}
