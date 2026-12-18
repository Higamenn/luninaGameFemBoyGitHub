using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class RunnerInterface : MonoBehaviour
{
    static readonly Color Paper=new Color(.09f,.075f,.12f),Ink=new Color(.16f,.125f,.21f),Muted=new Color(.73f,.69f,.79f);
    static readonly Color White=new Color(.97f,.94f,.99f),Line=new Color(.28f,.23f,.34f),Accent=new Color(.94f,.65f,.82f);
    static readonly Color ActionText=new Color(.15f,.08f,.13f);
    GameManager gm;
    Canvas canvas;
    RectTransform page,frame;
    Font font;
    Sprite rounded;
    Texture2D roundTexture;
    readonly Dictionary<string,Button> buttons=new Dictionary<string,Button>();
    Text scoreLabel,pickupLabel,countdownLabel,toastText;
    GameObject toast;
    float toastUntil;
    GridLayoutGroup grid;
    Camera portraitCamera;
    RenderTexture portraitTexture;
    Transform portraitRoot;
    RawImage portrait;
    public RunnerScreen VisibleScreen { get; private set; }
    public int ActiveButtonCount=>buttons.Count;
    public IEnumerable<Text> VisibleTexts=>page.GetComponentsInChildren<Text>();
    public Button FindButton(string id)=>buttons.TryGetValue(id,out var button) ? button : null;

    public void Initialize(GameManager manager)
    {
        gm=manager; font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded=MakeRounded();
        var root=new GameObject("RunnerCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.layer=5; root.transform.SetParent(transform,false);
        canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=100;
        var scaler=root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1440,900); scaler.matchWidthOrHeight=1;
        if(EventSystem.current==null) new GameObject("RunnerEventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        Show(RunnerScreen.Home);
        StartCoroutine(CreatePortrait());
    }
    Sprite MakeRounded()
    {
        const int size=48; const float radius=12;
        roundTexture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        for(int y=0;y<size;y++) for(int x=0;x<size;x++)
        {
            float dx=Mathf.Max(radius-x,x-(size-1-radius));
            float dy=Mathf.Max(radius-y,y-(size-1-radius));
            float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude;
            roundTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(radius-distance+.5f)));
        }
        roundTexture.Apply();
        return Sprite.Create(roundTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(13,13,13,13));
    }
    RectTransform Node(Transform parent,string name)
    {
        var go=new GameObject(name,typeof(RectTransform)); go.layer=5;
        var rect=go.GetComponent<RectTransform>(); rect.SetParent(parent,false); return rect;
    }
    static void Fill(RectTransform r,float left=0,float top=0,float right=0,float bottom=0)
    {
        r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one; r.offsetMin=new Vector2(left,bottom); r.offsetMax=new Vector2(-right,-top);
    }
    static void At(RectTransform r,float x,float y,float width,float height)
    {
        r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1);
        r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(width,height);
    }
    static void Row(RectTransform r,float y,float height,float left=0,float right=0)
    {
        r.anchorMin=new Vector2(0,1); r.anchorMax=new Vector2(1,1); r.pivot=new Vector2(.5f,1);
        r.offsetMin=new Vector2(left,-y-height); r.offsetMax=new Vector2(-right,-y);
    }
    Image Paint(RectTransform rect,Color color,bool soft=true)
    {
        var image=rect.gameObject.AddComponent<Image>(); image.color=color==White ? Ink : color;
        if(soft) { image.sprite=rounded; image.type=Image.Type.Sliced; }
        return image;
    }
    Text Label(Transform parent,string name,string text,int size,Color color,TextAnchor alignment=TextAnchor.UpperLeft,bool bold=false)
    {
        var rect=Node(parent,name);
        var label=rect.gameObject.AddComponent<Text>();
        label.font=font; label.text=text; label.fontSize=size;
        label.color=color==Ink ? White : new Color(color.r,color.g,color.b,1);
        label.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment=alignment; label.horizontalOverflow=HorizontalWrapMode.Wrap; label.verticalOverflow=VerticalWrapMode.Truncate;
        label.raycastTarget=false; return label;
    }
    Text TextAt(Transform parent,string text,int size,Color color,float x,float y,float w,float h,bool bold=false,TextAnchor align=TextAnchor.UpperLeft)
    {
        var label=Label(parent,"Label",text,size,color,align,bold); At(label.rectTransform,x,y,w,h); return label;
    }
    Text TextRow(Transform parent,string text,int size,Color color,float y,float height,bool bold=false,TextAnchor align=TextAnchor.UpperLeft,float inset=0)
    {
        var label=Label(parent,"Label",text,size,color,align,bold); Row(label.rectTransform,y,height,inset,inset); return label;
    }
    Button Button(Transform parent,string id,string title,Action action,bool primary=false)
    {
        var rect=Node(parent,id);
        var image=Paint(rect,primary ? Accent : Line);
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors;
        colors.normalColor=Color.white; colors.highlightedColor=new Color(.9f,.95f,.86f);
        colors.pressedColor=new Color(.75f,.85f,.73f); colors.selectedColor=new Color(.88f,.94f,.82f);
        colors.disabledColor=new Color(.83f,.85f,.8f); colors.fadeDuration=.08f;
        button.colors=colors;
        var label=Label(rect,"ButtonText",title,22,primary ? ActionText : White,TextAnchor.MiddleCenter,true);
        Fill(label.rectTransform,12,4,12,4);
        button.onClick.AddListener(()=>{gm.Audio.Click(); action();});
        buttons[id]=button; return button;
    }
    void RowButton(Transform parent,string id,string title,Action action,float y,float height,bool primary=false,float inset=0)
    {
        var button=Button(parent,id,title,action,primary); Row(button.GetComponent<RectTransform>(),y,height,inset,inset);
    }
    public void Show(RunnerScreen screen)
    {
        VisibleScreen=screen;
        if(page!=null) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
        buttons.Clear(); grid=null; portrait=null; scoreLabel=null; pickupLabel=null; countdownLabel=null;
        page=Node(canvas.transform,"Screen_"+screen); Fill(page);
        if(screen==RunnerScreen.Running || screen==RunnerScreen.Countdown) DrawHud(screen);
        else
        {
            Paint(page,Paper,false);
            frame=Node(page,"Frame"); Fill(frame,48,34,48,34);
            if(screen==RunnerScreen.Home) Home();
            else if(screen==RunnerScreen.Shop) Shop();
            else if(screen==RunnerScreen.Heroes) Heroes();
            else if(screen==RunnerScreen.Settings) Settings();
            else if(screen==RunnerScreen.Help) Help();
            else if(screen==RunnerScreen.Stats) Stats();
            else if(screen==RunnerScreen.Paused) Pause();
            else if(screen==RunnerScreen.Results) Results();
            else if(screen==RunnerScreen.Confirm) Confirmation();
        }
        toast=Node(page,"Notification").gameObject;
        var toastRect=toast.GetComponent<RectTransform>();
        toastRect.anchorMin=toastRect.anchorMax=new Vector2(.5f,0); toastRect.pivot=new Vector2(.5f,0);
        toastRect.anchoredPosition=new Vector2(0,20); toastRect.sizeDelta=new Vector2(640,54);
        Paint(toastRect,Ink);
        toastText=Label(toastRect,"NotificationText","",20,White,TextAnchor.MiddleCenter);
        Fill(toastText.rectTransform,18,4,18,4); toast.SetActive(false);
        if(portraitCamera!=null) portraitCamera.enabled=screen==RunnerScreen.Home;
        Canvas.ForceUpdateCanvases();
        FitGrid();
        Canvas.ForceUpdateCanvases();
        string focus=screen==RunnerScreen.Home ? "PlayButton" : screen==RunnerScreen.Confirm ? "CancelButton" :
            screen==RunnerScreen.Paused ? "ResumeButton" : screen==RunnerScreen.Results ? (gm.CanContinue ? "ContinueRun" : "RetryButton") : "BackButton";
        if(buttons.TryGetValue(focus,out var selected) && EventSystem.current!=null)
            EventSystem.current.SetSelectedGameObject(selected.gameObject);
    }
    RectTransform Header(string title,bool back=true)
    {
        var header=Node(frame,"Header"); Row(header,0,70);
        if(back)
        {
            var button=Button(header,"BackButton","×",gm.Back); At(button.GetComponent<RectTransform>(),0,6,56,54);
            TextAt(header,title,30,Ink,80,6,650,54,true,TextAnchor.MiddleLeft);
        }
        else TextAt(header,title,26,Ink,0,10,650,50,true);
        var wallet=Node(header,"Wallet"); wallet.anchorMin=wallet.anchorMax=new Vector2(1,1);
        wallet.pivot=new Vector2(1,1); wallet.anchoredPosition=Vector2.zero; wallet.sizeDelta=new Vector2(210,64);
        Paint(wallet,White);
        var icon=Node(wallet,"CrystalIcon"); At(icon,20,24,15,15); Paint(icon,RunnerProfile.StyleColors[0],false); icon.localRotation=Quaternion.Euler(0,0,45);
        TextAt(wallet,RunnerProfile.Wallet.ToString(),27,Ink,52,12,140,40,true,TextAnchor.MiddleLeft);
        var body=Node(frame,"Content"); Fill(body,0,98,0,12); return body;
    }
    RectTransform Fraction(Transform parent,string name,float minX,float maxX,float top=0,float bottom=0)
    {
        var rect=Node(parent,name); rect.anchorMin=new Vector2(minX,0); rect.anchorMax=new Vector2(maxX,1);
        rect.offsetMin=new Vector2(0,bottom); rect.offsetMax=new Vector2(0,-top); return rect;
    }
    void Home()
    {
        var body=Header("BOYKISSER RUN",false);
        var left=Fraction(body,"Welcome",0,.53f);
        TextRow(left,"ЛЕС ЖДЁТ.\nТВОЙ НОВЫЙ\nРЕКОРД.",58,Ink,18,220,true);
        TextRow(left,"Беги, собирай монеты и открывай героев и следы.",22,Muted,258,68);
        RowButton(left,"PlayButton","Начать забег",()=>gm.StartRun(),350,76,true);
        var row=Node(left,"Navigation"); Row(row,444,62);
        var shop=Button(row,"ShopButton","Магазин",()=>gm.Open(RunnerScreen.Shop)); var settings=Button(row,"SettingsButton","Настройки",()=>gm.Open(RunnerScreen.Settings));
        var sr=shop.GetComponent<RectTransform>(); sr.anchorMin=new Vector2(0,0); sr.anchorMax=new Vector2(.48f,1); sr.offsetMin=sr.offsetMax=Vector2.zero;
        var tr=settings.GetComponent<RectTransform>(); tr.anchorMin=new Vector2(.52f,0); tr.anchorMax=new Vector2(1,1); tr.offsetMin=tr.offsetMax=Vector2.zero;
        var help=Button(left,"HelpButton","Как играть",()=>gm.Open(RunnerScreen.Help)); Row(help.GetComponent<RectTransform>(),526,52,0,0);
        var stats=Button(left,"StatsButton","Мои результаты",()=>gm.Open(RunnerScreen.Stats)); Row(stats.GetComponent<RectTransform>(),592,52);
        RowButton(left,"HeroesButton","Герои",()=>gm.Open(RunnerScreen.Heroes),650,52);
        var right=Fraction(body,"CharacterCard",.59f,1,8,82); Paint(right,Ink);
        TextRow(right,"ТВОЙ ПЕРСОНАЖ",16,White,30,32,true,TextAnchor.MiddleCenter,20);
        var portraitArea=Node(right,"PortraitArea"); Fill(portraitArea,14,78,14,138);
        var portraitRect=Node(portraitArea,"CharacterPreview"); Fill(portraitRect);
        portrait=portraitRect.gameObject.AddComponent<RawImage>(); portrait.texture=portraitTexture; portrait.raycastTarget=false; portrait.color=portraitTexture!=null ? Color.white : Ink;
        var aspect=portraitRect.gameObject.AddComponent<AspectRatioFitter>(); aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio=.8f;
        var styleName=Label(right,"SelectedHero",RunnerProfile.Hero==0 ? "Бойкиссер" : "Темми",24,White,TextAnchor.MiddleCenter,true);
        styleName.rectTransform.anchorMin=Vector2.zero; styleName.rectTransform.anchorMax=Vector2.right;
        styleName.rectTransform.offsetMin=new Vector2(20,64); styleName.rectTransform.offsetMax=new Vector2(-20,110);
        var record=Label(right,"PersonalBest","Рекорд  "+RunnerProfile.Best,20,White,TextAnchor.MiddleCenter);
        record.rectTransform.anchorMin=Vector2.zero; record.rectTransform.anchorMax=Vector2.right;
        record.rectTransform.offsetMin=new Vector2(20,24); record.rectTransform.offsetMax=new Vector2(-20,58);
        var version=Label(frame,"Version","v"+RunnerProfile.Version,14,Muted);
        version.rectTransform.anchorMin=version.rectTransform.anchorMax=Vector2.zero;
        version.rectTransform.pivot=Vector2.zero; version.rectTransform.anchoredPosition=Vector2.zero; version.rectTransform.sizeDelta=new Vector2(150,24);
        var quit=Button(frame,"QuitButton","Выход",()=>gm.Ask(1));
        var q=quit.GetComponent<RectTransform>(); q.anchorMin=q.anchorMax=new Vector2(1,0); q.pivot=new Vector2(1,0); q.anchoredPosition=Vector2.zero; q.sizeDelta=new Vector2(130,42);
    }
    void Shop()
    {
        var body=Header("Магазин");
        TextRow(body,"Выбери свой след",36,Ink,0,52,true);
        TextRow(body,"Покупки за монеты из забегов. Купленные следы остаются навсегда.",20,Muted,60,45);
        var area=Node(body,"StyleGrid"); Fill(area,0,122,0,80);
        grid=area.gameObject.AddComponent<GridLayoutGroup>(); grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount=2; grid.spacing=new Vector2(20,20);
        for(int i=0;i<4;i++)
        {
            int id=i;
            var card=Node(area,"StyleCard"+i); Paint(card,White);
            TextRow(card,RunnerProfile.StyleNames[i],25,Ink,22,42,true,TextAnchor.UpperLeft,24);
            bool owns=RunnerProfile.Owns(i),equipped=RunnerProfile.Equipped==i;
            TextRow(card,owns ? equipped ? "Сейчас выбран" : "Уже в коллекции" : RunnerProfile.Prices[i]+" монет",19,Muted,70,36,false,TextAnchor.UpperLeft,24);
            var art=Node(card,"TrailSample"); art.anchorMin=new Vector2(.6f,.39f); art.anchorMax=new Vector2(.93f,.83f); art.offsetMin=art.offsetMax=Vector2.zero;
            for(int stripe=0;stripe<4;stripe++)
            {
                var piece=Node(art,"TrailLine"); piece.anchorMin=new Vector2(.1f,stripe*.23f); piece.anchorMax=new Vector2(.95f,stripe*.23f+.09f); piece.offsetMin=piece.offsetMax=Vector2.zero;
                Paint(piece,Color.Lerp(RunnerProfile.StyleColors[i],White,stripe*.16f)); piece.localRotation=Quaternion.Euler(0,0,-13);
            }
            bool canBuy=owns || RunnerProfile.Wallet>=RunnerProfile.Prices[i];
            string label=equipped ? "Выбрано" : owns ? "Выбрать" : canBuy ? "Купить за "+RunnerProfile.Prices[i] : "Не хватает "+(RunnerProfile.Prices[i]-RunnerProfile.Wallet);
            var button=Button(card,"BuyStyle"+i,label,()=>gm.SelectStyle(id),!owns && canBuy);
            var r=button.GetComponent<RectTransform>(); r.anchorMin=new Vector2(0,0); r.anchorMax=new Vector2(1,0); r.pivot=new Vector2(.5f,0); r.offsetMin=new Vector2(24,22); r.offsetMax=new Vector2(-24,76);
            button.interactable=!equipped && canBuy;
        }
    }
    void Heroes()
    {
        var body=Header("Герои");
        TextRow(body,"Выбери бегуна",36,Ink,12,56,true);
        for(int i=0;i<2;i++)
        {
            int hero=i;
            var card=Fraction(body,"Hero"+i,i==0 ? 0 : .52f,i==0 ? .48f : 1,100,80);
            Paint(card,White);
            TextRow(card,i==0 ? "Бойкиссер" : "Темми",36,Ink,32,55,true,TextAnchor.UpperLeft,28);
            TextRow(card,i==0 ? "Первый герой" : "Второй герой",22,Muted,110,85,false,TextAnchor.UpperLeft,28);
            bool selected=RunnerProfile.Hero==i;
            bool owned=i==0 || RunnerProfile.OwnsFox;
            bool available=owned || RunnerProfile.Wallet>=RunnerProfile.FoxPrice;
            RowButton(card,"SelectHero"+i,selected ? "Выбран" : owned ? "Выбрать" : "Открыть за "+RunnerProfile.FoxPrice+" монет",
                ()=>gm.ChooseHero(hero),240,64,!selected && available,28);
            FindButton("SelectHero"+i).interactable=!selected && (owned || RunnerProfile.Wallet>=RunnerProfile.FoxPrice);
            if(!owned && RunnerProfile.Wallet<RunnerProfile.FoxPrice)
                TextRow(card,"Не хватает "+(RunnerProfile.FoxPrice-RunnerProfile.Wallet)+" монет",18,Muted,330,50,false,TextAnchor.UpperLeft,28);
        }
    }
    void SliderRow(Transform parent,string key,string title,float y,float min,float max,float value,Action<float> action,bool percent=true)
    {
        TextRow(parent,title,23,Ink,y,38,true,TextAnchor.UpperLeft,28);
        var valueLabel=TextRow(parent,percent ? Mathf.RoundToInt(value*100)+"%" : value.ToString("0.0")+"x",19,Muted,y+42,30,false,TextAnchor.UpperLeft,28);
        var rect=Node(parent,key+"Slider"); Row(rect,y+88,36,28,28);
        var slider=rect.gameObject.AddComponent<Slider>(); slider.minValue=min; slider.maxValue=max;
        var bg=Node(rect,"Track"); Fill(bg,0,12,0,12); Paint(bg,Line);
        var fillArea=Node(rect,"FillArea"); Fill(fillArea,8,12,8,12);
        var fill=Node(fillArea,"Fill"); Fill(fill); Paint(fill,Accent);
        var handleArea=Node(rect,"HandleArea"); Fill(handleArea,12,0,12,0);
        var handle=Node(handleArea,"Handle"); handle.sizeDelta=new Vector2(28,36); Paint(handle,Accent);
        slider.fillRect=fill; slider.handleRect=handle; slider.targetGraphic=handle.GetComponent<Image>(); slider.direction=Slider.Direction.LeftToRight;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v=>{action(v); valueLabel.text=percent ? Mathf.RoundToInt(v*100)+"%" : v.ToString("0.0")+"x"; gm.ApplySettings();});
    }
    void Settings()
    {
        var body=Header("Настройки");
        var left=Fraction(body,"AudioSettings",0,.48f,0,94); Paint(left,White);
        var right=Fraction(body,"DisplaySettings",.51f,1,0,94); Paint(right,White);
        TextRow(left,"ЗВУК И УПРАВЛЕНИЕ",16,Muted,24,30,true,TextAnchor.UpperLeft,28);
        SliderRow(left,"Sfx","Звуки игры",74,0,1,RunnerProfile.Sfx,v=>RunnerProfile.SetFloat("Sfx",v));
        SliderRow(left,"Ambience","Музыка и атмосфера",242,0,1,RunnerProfile.Ambience,v=>RunnerProfile.SetFloat("Ambience",v));
        SliderRow(left,"Sensitivity","Скорость смены дорожки",410,.7f,1.5f,RunnerProfile.Sensitivity,v=>RunnerProfile.SetFloat("Sensitivity",v),false);
        TextRow(right,"ЭКРАН И ЭФФЕКТЫ",16,Muted,24,30,true,TextAnchor.UpperLeft,28);
        TextRow(right,"Графика",23,Ink,74,36,true,TextAnchor.UpperLeft,28);
        RowButton(right,"QualityButton",RunnerProfile.Quality==1 ? "Красиво" : "Экономно",()=>{RunnerProfile.SetInt("Quality",1-RunnerProfile.Quality);gm.ApplySettings();Show(RunnerScreen.Settings);},122,54,false,28);
        TextRow(right,RunnerProfile.Quality==1 ? "Полные тени и постобработка" : "Меньше теней и деталей вдали",17,Muted,188,50,false,TextAnchor.UpperLeft,28);
        TextRow(right,"Режим экрана",23,Ink,260,36,true,TextAnchor.UpperLeft,28);
        RowButton(right,"FullscreenButton",RunnerProfile.Fullscreen ? "Полный экран" : "В окне",()=>{RunnerProfile.SetInt("Fullscreen",RunnerProfile.Fullscreen ? 0 : 1);gm.ApplySettings(true);Show(RunnerScreen.Settings);},306,54,false,28);
        TextRow(right,"Эффект при проигрыше",23,Ink,412,36,true,TextAnchor.UpperLeft,28);
        RowButton(right,"SplashButton",RunnerProfile.Splash ? "Включён" : "Выключен",()=>{RunnerProfile.SetInt("Splash",RunnerProfile.Splash ? 0 : 1);Show(RunnerScreen.Settings);},458,54,false,28);
        var done=Button(body,"FinishSettings","Готово",gm.Back,true); var reset=Button(body,"ResetSettings","Сбросить настройки",()=>gm.Ask(2));
        var d=done.GetComponent<RectTransform>(); d.anchorMin=new Vector2(.52f,0); d.anchorMax=new Vector2(1,0); d.offsetMin=Vector2.zero; d.offsetMax=new Vector2(0,64);
        var r=reset.GetComponent<RectTransform>(); r.anchorMin=new Vector2(0,0); r.anchorMax=new Vector2(.48f,0); r.offsetMin=Vector2.zero; r.offsetMax=new Vector2(0,64);
    }
    void Help()
    {
        var body=Header("Как играть");
        TextRow(body,"Три действия. Один лесной забег.",36,Ink,0,60,true);
        string[] names={"Меняй дорожки","Перепрыгивай","Скользи под ветками"};
        string[] keys={"A / D     ← / →","SPACE / W / ↑","S / ↓ / CTRL / C"};
        string[] descriptions={"Обходи препятствия и собирай монеты.","Перепрыгивай брёвна и бегущих стражей.","Нажми заранее, чтобы пройти под низкой веткой."};
        for(int i=0;i<3;i++)
        {
            var card=Node(body,"Instruction"+i); Row(card,96+i*158,138); Paint(card,White);
            TextAt(card,(i+1).ToString("00"),31,Muted,24,25,62,64,true);
            TextAt(card,names[i],25,Ink,104,22,510,40,true);
            TextAt(card,descriptions[i],19,Muted,104,72,640,48);
            var key=Label(card,"KeyBinding",keys[i],21,Ink,TextAnchor.MiddleRight,true);
            key.rectTransform.anchorMin=new Vector2(.6f,0); key.rectTransform.anchorMax=Vector2.one; key.rectTransform.offsetMin=new Vector2(0,20); key.rectTransform.offsetMax=new Vector2(-28,-20);
        }
        TextRow(body,"На сенсорном экране — свайпы влево, вправо, вверх и вниз.  Esc — пауза.",19,Muted,590,50);
        RowButton(body,"HelpDone","Понятно",gm.Back,650,60,true);
    }
    void Stats()
    {
        var body=Header("Мои результаты");
        TextRow(body,"Каждый забег считается",36,Ink,0,60,true);
        var area=Node(body,"StatsGrid"); Fill(area,0,104,0,0);
        grid=area.gameObject.AddComponent<GridLayoutGroup>(); grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount=2; grid.spacing=new Vector2(20,20);
        string[] titles={"Личный рекорд","Забегов начато","Пройдено метров","Собрано монет"};
        int[] values={RunnerProfile.Best,RunnerProfile.Runs,RunnerProfile.Distance,RunnerProfile.Collected};
        for(int i=0;i<4;i++)
        {
            var card=Node(area,"Statistic"+i); Paint(card,White);
            TextRow(card,titles[i],23,Muted,30,42,false,TextAnchor.UpperLeft,30);
            TextRow(card,values[i].ToString(),64,Ink,104,100,true,TextAnchor.UpperLeft,30);
        }
    }
    RectTransform CenterCard(string title,float height=620)
    {
        var card=Node(frame,"Dialog"); card.anchorMin=card.anchorMax=new Vector2(.5f,.5f); card.pivot=new Vector2(.5f,.5f);
        card.sizeDelta=new Vector2(680,height); card.anchoredPosition=Vector2.zero; Paint(card,White);
        TextRow(card,title,42,Ink,40,68,true,TextAnchor.MiddleCenter,28); return card;
    }
    void Pause()
    {
        var card=CenterCard("Пауза");
        TextRow(card,"Монеты этого забега: "+gm.Pickups,20,Muted,116,40,false,TextAnchor.MiddleCenter);
        RowButton(card,"ResumeButton","Продолжить",gm.TogglePause,192,68,true,42);
        RowButton(card,"PauseSettings","Настройки",()=>gm.Open(RunnerScreen.Settings),282,58,false,42);
        RowButton(card,"PauseHelp","Управление",()=>gm.Open(RunnerScreen.Help),362,58,false,42);
        RowButton(card,"LeaveRun","Завершить забег",()=>gm.Ask(3),466,58,false,42);
    }
    void Results()
    {
        var body=Header("Результаты",false);
        var left=Fraction(body,"RunSummary",0,.55f,16,20); Paint(left,White);
        TextRow(left,"ЗАБЕГ ЗАВЕРШЁН",17,Muted,32,38,true,TextAnchor.UpperLeft,36);
        TextRow(left,Mathf.FloorToInt(gm.score).ToString(),86,Ink,94,120,true,TextAnchor.UpperLeft,36);
        TextRow(left,"очков",23,Muted,226,36,false,TextAnchor.UpperLeft,36);
        TextRow(left,"Пройдено: "+gm.Distance+" м",25,Ink,330,44,true,TextAnchor.UpperLeft,36);
        TextRow(left,"Заработано: +"+gm.Pickups+" монет",25,Ink,396,60,true,TextAnchor.UpperLeft,36);
        TextRow(left,"Личный рекорд: "+gm.Best,22,Muted,500,44,false,TextAnchor.UpperLeft,36);
        var right=Fraction(body,"NextRun",.61f,1,24,20);
        TextRow(right,"Ещё один забег?",36,Ink,36,100,true);
        if(gm.CanContinue)
        {
            RowButton(right,"ContinueRun","Продолжить за "+RunnerProfile.ContinuePrice+" монет",()=>gm.Ask(4),166,72,true);
        }
        else if(!gm.Continued) TextRow(right,"Для продолжения нужно "+RunnerProfile.ContinuePrice+" монет",19,Muted,166,60);
        RowButton(right,"RetryButton","Бежать снова",gm.RestartGame,266,64,!gm.CanContinue);
        RowButton(right,"ResultsShop","Открыть магазин",()=>gm.Open(RunnerScreen.Shop),350,62);
        RowButton(right,"HomeButton","Главное меню",gm.GoHome,432,62);
    }
    void Confirmation()
    {
        string title="Подтверждение",description="",confirm="Подтвердить";
        switch(gm.Confirmation)
        {
            case 0: title="Купить след?"; description=RunnerProfile.StyleNames[gm.PendingStyle]+"\nЦена: "+RunnerProfile.Prices[gm.PendingStyle]+" монет\nОстанется: "+(RunnerProfile.Wallet-RunnerProfile.Prices[gm.PendingStyle]);confirm="Купить";break;
            case 1: title="Выйти из игры?";description="Покупки, монеты и рекорды сохранены.";confirm="Выйти";break;
            case 2: title="Сбросить настройки?";description="Вернутся исходные настройки звука,\nграфики и управления. Покупки сохранятся.";confirm="Сбросить";break;
            case 3: title="Завершить забег?";description="Собранные монеты и результат сохранятся.\nТы вернёшься в главное меню.";confirm="В меню";break;
            case 4: title="Продолжить забег?"; description="Цена: "+RunnerProfile.ContinuePrice+" монет.\nСчёт сохранится. Продолжение доступно один раз."; confirm="Продолжить"; break;
            case 5: title="Открыть Темми?"; description="Цена: "+RunnerProfile.FoxPrice+" монет."; confirm="Открыть"; break;
        }
        var card=CenterCard(title,440);
        TextRow(card,description,23,Ink,148,144,false,TextAnchor.MiddleCenter,30);
        var yes=Button(card,"ConfirmButton",confirm,gm.Confirm,true); At(yes.GetComponent<RectTransform>(),354,334,284,64);
        var no=Button(card,"CancelButton","Отмена",gm.Back); At(no.GetComponent<RectTransform>(),42,334,284,64);
    }
    void DrawHud(RunnerScreen screen)
    {
        var score=Node(page,"ScoreCard"); At(score,30,26,208,80); Paint(score,Ink);
        TextAt(score,"СЧЁТ",13,White,18,10,160,22,true);
        scoreLabel=TextAt(score,"0",30,White,18,32,170,42,true);
        var crystals=Node(page,"PickupCard"); At(crystals,252,26,160,80); Paint(crystals,Ink);
        TextAt(crystals,"МОНЕТЫ",13,White,18,10,128,22,true);
        pickupLabel=TextAt(crystals,"0",30,White,18,32,128,42,true);
        var pause=Button(page,"PauseButton","Пауза",gm.TogglePause);
        var pr=pause.GetComponent<RectTransform>(); pr.anchorMin=pr.anchorMax=Vector2.one; pr.pivot=Vector2.one; pr.anchoredPosition=new Vector2(-30,-26); pr.sizeDelta=new Vector2(140,80);
        if(screen==RunnerScreen.Countdown)
        {
            var circle=Node(page,"CountdownCard"); circle.anchorMin=circle.anchorMax=new Vector2(.5f,.5f);
            circle.sizeDelta=new Vector2(154,154); Paint(circle,Ink);
            countdownLabel=Label(circle,"Countdown","3",72,White,TextAnchor.MiddleCenter,true); Fill(countdownLabel.rectTransform);
            if(gm.InIntro)
            {
                var skip=Button(page,"SkipIntro","Пропустить вступление",gm.SkipIntro);
                var skipRect=skip.GetComponent<RectTransform>();
                skipRect.anchorMin=skipRect.anchorMax=new Vector2(.5f,0);
                skipRect.anchoredPosition=new Vector2(0,55);
                skipRect.sizeDelta=new Vector2(330,56);
            }
        }
    }
    public void Notify(string text)
    {
        toastText.text=text; toastUntil=Time.unscaledTime+2.7f; toast.SetActive(true);
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Tab)) CycleFocus(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        if(scoreLabel!=null) scoreLabel.text=Mathf.FloorToInt(gm.score).ToString("00000");
        if(pickupLabel!=null) pickupLabel.text=gm.Pickups.ToString();
        if(countdownLabel!=null) countdownLabel.text=gm.InIntro ? "" : Mathf.Max(1,Mathf.CeilToInt(gm.Countdown)).ToString();
        if(countdownLabel!=null && countdownLabel.transform.parent.gameObject.activeSelf==gm.InIntro)
            countdownLabel.transform.parent.gameObject.SetActive(!gm.InIntro);
        if(FindButton("SkipIntro") is Button skip && skip.gameObject.activeSelf!=gm.InIntro) skip.gameObject.SetActive(gm.InIntro);
        if(toast!=null && toast.activeSelf && Time.unscaledTime>toastUntil) toast.SetActive(false);
        FitGrid();
        if(portrait!=null && portrait.texture==null && portraitTexture!=null) { portrait.texture=portraitTexture; portrait.color=Color.white; }
        if(portraitRoot!=null) portraitRoot.localRotation=Quaternion.Euler(0,-12+Mathf.Sin(Time.unscaledTime*.35f)*6,0);
    }
    public void CycleFocus(bool backwards)
    {
        if(EventSystem.current==null || page==null) return;
        var controls=page.GetComponentsInChildren<Selectable>();
        int current=-1;
        for(int i=0;i<controls.Length;i++) if(controls[i].gameObject==EventSystem.current.currentSelectedGameObject) current=i;
        for(int step=1;step<=controls.Length;step++)
        {
            int index=(current+(backwards ? -step : step)+controls.Length*2)%controls.Length;
            if(controls[index].IsActive() && controls[index].IsInteractable())
            { EventSystem.current.SetSelectedGameObject(controls[index].gameObject); return; }
        }
    }
    void FitGrid()
    {
        if(grid==null) return;
        var r=grid.GetComponent<RectTransform>();
        grid.cellSize=new Vector2(Mathf.Max(200,(r.rect.width-20)/2),Mathf.Max(220,(r.rect.height-20)/2));
    }
    IEnumerator CreatePortrait()
    {
        yield return null;
        yield return null;
        var source=gm.Player.GetComponent<RunnerVisual>().VisualRoot;
        if(source==null) yield break;
        portraitRoot=new GameObject("MenuCharacter").transform;
        portraitRoot.SetParent(transform,false); portraitRoot.position=new Vector3(-10000,0,0);
        var clone=Instantiate(source.gameObject,portraitRoot,false);
        clone.transform.localPosition=Vector3.zero; clone.transform.localRotation=Quaternion.identity;
        foreach(var t in clone.GetComponentsInChildren<Transform>()) t.gameObject.layer=30;
        foreach(var collider in clone.GetComponentsInChildren<Collider>()) Destroy(collider);
        var cameraObject=new GameObject("PortraitCamera"); cameraObject.transform.SetParent(transform,false);
        portraitCamera=cameraObject.AddComponent<Camera>();
        portraitCamera.cullingMask=1<<30; portraitCamera.orthographic=true; portraitCamera.orthographicSize=1.28f;
        portraitCamera.clearFlags=CameraClearFlags.SolidColor; portraitCamera.backgroundColor=Ink;
        portraitCamera.transform.position=portraitRoot.position+new Vector3(0,1.05f,4);
        portraitCamera.transform.LookAt(portraitRoot.position+Vector3.up*1.02f);
        portraitCamera.nearClipPlane=.1f; portraitCamera.farClipPlane=12; portraitCamera.depth=-5;
        portraitCamera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        portraitTexture=new RenderTexture(512,640,24,RenderTextureFormat.ARGB32); portraitTexture.Create();
        portraitCamera.targetTexture=portraitTexture; portraitCamera.enabled=VisibleScreen==RunnerScreen.Home;
        if(portrait!=null) { portrait.texture=portraitTexture; portrait.color=Color.white; }
    }
    public void Capture(string path,int width=1440,int height=900)
    {
        Canvas.ForceUpdateCanvases();
        FitGrid();
        Canvas.ForceUpdateCanvases();
        if(portraitCamera!=null && VisibleScreen==RunnerScreen.Home)
            RenderPipeline.SubmitRenderRequest(portraitCamera,new UniversalRenderPipeline.SingleCameraRequest {destination=portraitTexture});
        var cameraObject=new GameObject("InterfaceCaptureCamera");
        var camera=cameraObject.AddComponent<Camera>(); camera.cullingMask=1<<5; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Paper; camera.nearClipPlane=.01f;
        if(VisibleScreen==RunnerScreen.Running || VisibleScreen==RunnerScreen.Countdown)
        {
            var worldCamera=gm.cameraTransform.GetComponent<Camera>();
            camera.CopyFrom(worldCamera);
            camera.transform.SetPositionAndRotation(worldCamera.transform.position,worldCamera.transform.rotation);
            camera.cullingMask|=1<<5;
        }
        var texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32); texture.Create(); camera.targetTexture=texture;
        var oldMode=canvas.renderMode; var oldCamera=canvas.worldCamera;
        canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=camera.nearClipPlane+.025f;
        Canvas.ForceUpdateCanvases();
        FitGrid();
        Canvas.ForceUpdateCanvases();
        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=texture});
        var previous=RenderTexture.active; RenderTexture.active=texture;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,width,height),0,0); image.Apply();
        File.WriteAllBytes(path,image.EncodeToPNG()); RenderTexture.active=previous;
        canvas.renderMode=oldMode; canvas.worldCamera=oldCamera;
        Destroy(image); texture.Release(); Destroy(texture); Destroy(cameraObject);
        Canvas.ForceUpdateCanvases();
    }
    void OnDestroy()
    {
        if(portraitTexture!=null) { portraitTexture.Release(); Destroy(portraitTexture); }
        if(roundTexture!=null) Destroy(roundTexture); if(rounded!=null) Destroy(rounded);
    }
}
