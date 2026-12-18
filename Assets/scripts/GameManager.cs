using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunnerScreen { Home,Running,Countdown,Paused,Results,Shop,Settings,Help,Stats,Confirm,Heroes }

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public GameObject playerPrefab;
    public Transform playerSpawnPoint,cameraTransform;
    public bool isGameOver;
    public float score,scoreMultiplier=1;
    public Vector3 cameraOffset=new Vector3(0,4.2f,-7);
    public float cameraSmooth=8;
    public PlayerController Player { get; private set; }
    public RunnerScreen Screen { get; private set; }=RunnerScreen.Home;
    public RunnerScreen Context { get; private set; }=RunnerScreen.Home;
    public bool IsRunning=>Screen==RunnerScreen.Running && !isGameOver;
    public int Pickups { get; private set; }
    public int Best=>RunnerProfile.Best;
    public int Distance=>Mathf.Max(0,Mathf.FloorToInt(Player.transform.position.z));
    public float Countdown { get; private set; }
    public int PendingStyle { get; private set; }
    public int Confirmation { get; private set; }
    public RunnerInterface UI { get; private set; }
    public RunnerAudio Audio { get; private set; }
    ForestLighting lighting;
    RunnerScreen pauseOrigin,modalOrigin;
    static bool autoStart;
    bool runStarted,runFinished;
    bool continued;
    int recordedDistance;
    public bool CanContinue=>isGameOver && !continued && RunnerProfile.Wallet>=RunnerProfile.ContinuePrice;
    public bool Continued=>continued;
    public bool InIntro=>Screen==RunnerScreen.Countdown && Countdown>3;

    void Awake()
    {
        Instance=this; Time.timeScale=1;
        var floor=GameObject.Find("Floor"); if(floor!=null) floor.SetActive(false);
        var actor=playerPrefab!=null ? Instantiate(playerPrefab) : new GameObject("Player");
        actor.transform.position=playerSpawnPoint!=null ? playerSpawnPoint.position : new Vector3(0,.05f,0);
        Player=actor.GetComponent<PlayerController>(); if(Player==null) Player=actor.AddComponent<PlayerController>();
        if(actor.GetComponent<RunnerVisual>()==null) actor.AddComponent<RunnerVisual>();
        actor.AddComponent<RunnerStyle>();
        if(cameraTransform==null) cameraTransform=Camera.main.transform;
        cameraOffset=new Vector3(0,4.2f,-7);
        var camera=cameraTransform.GetComponent<Camera>();
        camera.fieldOfView=62; camera.cullingMask&=~(1<<30);
        lighting=gameObject.AddComponent<ForestLighting>(); lighting.Initialize(camera);
        Audio=gameObject.AddComponent<RunnerAudio>(); Audio.Initialize();
        UI=gameObject.AddComponent<RunnerInterface>(); UI.Initialize(this);
        ApplySettings(true); UpdateCamera(true);
    }
    void Start() { if(autoStart) { autoStart=false; StartRun(); } }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) Back();
        else if(Screen==RunnerScreen.Home && Input.GetKeyDown(KeyCode.Space)) StartRun();
        else if(Screen==RunnerScreen.Results && Input.GetKeyDown(KeyCode.R)) RestartGame();
        if(Screen==RunnerScreen.Countdown)
        {
            Countdown-=Time.unscaledDeltaTime;
            if(Countdown<=0) BeginRunning();
        }
        if(IsRunning) UpdateScore();
    }
    void UpdateScore() { score=Distance*scoreMultiplier+Pickups*10; }
    void LateUpdate() { UpdateCamera(false); }
    void UpdateCamera(bool snap)
    {
        var p=Player.transform.position;
        if(InIntro)
        {
            float angle=Mathf.Lerp(48,0,Mathf.SmoothStep(0,1,(7-Countdown)/4))*Mathf.Deg2Rad;
            cameraTransform.position=p+new Vector3(Mathf.Sin(angle)*7,4.2f,-Mathf.Cos(angle)*7);
            cameraTransform.LookAt(p+Vector3.up*1.1f);
            return;
        }
        var target=new Vector3(p.x*.25f,Mathf.Max(0,p.y)*.2f,p.z)+cameraOffset;
        cameraTransform.position=snap ? target : Vector3.Lerp(cameraTransform.position,target,1-Mathf.Exp(-cameraSmooth*Time.unscaledDeltaTime));
        cameraTransform.LookAt(new Vector3(p.x*.3f,1.3f,p.z+7));
    }
    void SetScreen(RunnerScreen screen)
    {
        Screen=screen;
        bool frozen=screen==RunnerScreen.Paused || (Context==RunnerScreen.Paused &&
            (screen==RunnerScreen.Settings || screen==RunnerScreen.Help || screen==RunnerScreen.Confirm));
        Time.timeScale=frozen ? 0 : 1;
        UI?.Show(screen);
    }
    public void StartRun(bool skipCountdown=false)
    {
        if(IsRunning) return;
        if(!Player.Alive) { RestartGame(); return; }
        if(Screen!=RunnerScreen.Home && Screen!=RunnerScreen.Countdown) return;
        if(skipCountdown) BeginRunning();
        else
        {
            Countdown=RunnerProfile.IntroSeen ? 3 : 7;
            RunnerProfile.SetInt("IntroSeen",1);
            RunnerProfile.Save();
            SetScreen(RunnerScreen.Countdown);
        }
    }
    public void SkipIntro() { if(InIntro) { Countdown=3; UpdateCamera(true); } }
    void BeginRunning()
    {
        if(!runStarted) { runStarted=true; RunnerProfile.BeginRun(); }
        Context=RunnerScreen.Home; SetScreen(RunnerScreen.Running);
    }
    public void TogglePause()
    {
        if(Screen==RunnerScreen.Paused) { SetScreen(pauseOrigin); return; }
        if(Screen!=RunnerScreen.Running && Screen!=RunnerScreen.Countdown) return;
        pauseOrigin=Screen; Context=RunnerScreen.Paused; SetScreen(RunnerScreen.Paused);
    }
    public void Open(RunnerScreen target)
    {
        if(target!=RunnerScreen.Shop && target!=RunnerScreen.Settings && target!=RunnerScreen.Help && target!=RunnerScreen.Stats && target!=RunnerScreen.Heroes) return;
        if(Screen==RunnerScreen.Running || Screen==RunnerScreen.Countdown) return;
        Context=Screen==RunnerScreen.Paused ? RunnerScreen.Paused : Screen==RunnerScreen.Results ? RunnerScreen.Results : RunnerScreen.Home;
        SetScreen(target);
    }
    public void Back()
    {
        switch(Screen)
        {
            case RunnerScreen.Running: case RunnerScreen.Countdown: case RunnerScreen.Paused: TogglePause(); break;
            case RunnerScreen.Confirm: SetScreen(modalOrigin); break;
            case RunnerScreen.Settings: RunnerProfile.Save(); SetScreen(Context); break;
            case RunnerScreen.Shop: case RunnerScreen.Help: case RunnerScreen.Stats: case RunnerScreen.Heroes: SetScreen(Context); break;
            case RunnerScreen.Results: GoHome(); break;
            case RunnerScreen.Home: Ask(1); break;
        }
    }
    public void Ask(int action)
    {
        Confirmation=action; modalOrigin=Screen; SetScreen(RunnerScreen.Confirm);
    }
    public void SelectStyle(int id)
    {
        if(id<0 || id>=4) return;
        if(RunnerProfile.Owns(id))
        {
            RunnerProfile.Equip(id); Player.GetComponent<RunnerStyle>().Apply();
            UI.Show(Screen); UI.Notify("След выбран"); return;
        }
        if(RunnerProfile.Wallet<RunnerProfile.Prices[id]) { UI.Notify("Недостаточно кристаллов"); return; }
        PendingStyle=id; Ask(0);
    }
    public void Confirm()
    {
        switch(Confirmation)
        {
            case 0:
                bool bought=RunnerProfile.Purchase(PendingStyle);
                Player.GetComponent<RunnerStyle>().Apply();
                SetScreen(RunnerScreen.Shop); UI.Notify(bought ? "Покупка сохранена. След выбран" : "Недостаточно кристаллов"); break;
            case 1: RunnerProfile.Save(); Application.Quit(); break;
            case 2: RunnerProfile.ResetSettings(); ApplySettings(true); SetScreen(RunnerScreen.Settings); UI.Notify("Настройки сброшены"); break;
            case 3: GoHome(); break;
            case 4: ContinueRun(); break;
            case 5: if(RunnerProfile.SelectHero(1)) GoHome(); else SetScreen(RunnerScreen.Heroes); break;
        }
    }
    public void AddPickup()
    {
        if(!IsRunning) return;
        Pickups++; RunnerProfile.CreditPickup(); Audio.Pickup();
    }
    void FinishRun()
    {
        if(!runStarted || runFinished) return;
        runFinished=true; UpdateScore(); RunnerProfile.FinishRun(Mathf.FloorToInt(score),Distance-recordedDistance);
        recordedDistance=Distance;
    }
    public void ChooseHero(int hero)
    {
        if(hero==1 && !RunnerProfile.OwnsFox) { if(RunnerProfile.Wallet>=RunnerProfile.FoxPrice) Ask(5); return; }
        if(RunnerProfile.SelectHero(hero)) GoHome();
    }
    void ContinueRun()
    {
        if(!CanContinue || !RunnerProfile.Spend(RunnerProfile.ContinuePrice)) { SetScreen(RunnerScreen.Results); return; }
        continued=true;
        isGameOver=false;
        runFinished=false;
        Player.RespawnAfterObstacle();
        RunnerProfile.Save();
        Countdown=3;
        SetScreen(RunnerScreen.Countdown);
    }
    public void GameOver()
    {
        if(isGameOver) return;
        isGameOver=true; FinishRun(); Audio.End();
        if(RunnerProfile.Splash) DeathSplash.Emit(Player.transform.position);
        Context=RunnerScreen.Home; SetScreen(RunnerScreen.Results);
    }
    public void RestartGame()
    {
        FinishRun(); autoStart=true; Time.timeScale=1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void GoHome()
    {
        FinishRun(); RunnerProfile.Save(); autoStart=false; Time.timeScale=1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void ApplySettings(bool display=false)
    {
        Audio?.Apply(); lighting?.SetQuality(RunnerProfile.Quality==1);
        if(display && !RunnerProfile.Diagnostics && UnityEngine.Screen.fullScreen!=RunnerProfile.Fullscreen)
            UnityEngine.Screen.fullScreenMode=RunnerProfile.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }
    void OnApplicationFocus(bool focused)
    {
        if(!focused && !RunnerProfile.Diagnostics && (Screen==RunnerScreen.Running || Screen==RunnerScreen.Countdown)) TogglePause();
    }
    void OnApplicationQuit() { FinishRun(); RunnerProfile.Save(); }
    void OnDestroy() { Time.timeScale=1; if(Instance==this) Instance=null; }
}
