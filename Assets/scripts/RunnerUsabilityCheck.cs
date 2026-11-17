using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class RunnerUsabilityCheck : MonoBehaviour
{
    readonly StringBuilder report=new StringBuilder();
    bool failed,finished;
    string output;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--usability-check")<0 || FindFirstObjectByType<RunnerUsabilityCheck>()!=null) return;
        var go=new GameObject("UsabilityChecks"); DontDestroyOnLoad(go); go.AddComponent<RunnerUsabilityCheck>();
    }
    void Check(bool condition,string name)
    {
        report.AppendLine((condition ? "PASS " : "FAIL ")+name);
        if(!condition) failed=true;
        Debug.Log((condition ? "PASS " : "FAIL ")+name);
    }
    void Press(string id)
    {
        var button=GameManager.Instance.UI.FindButton(id);
        Check(button!=null && button.interactable,"action available: "+id);
        if(button!=null && button.interactable) button.onClick.Invoke();
    }
    bool CleanText()
    {
        foreach(var text in GameManager.Instance.UI.VisibleTexts)
        {
            if(text.color.a<.999f) return false;
            string value=text.text.ToLowerInvariant();
            if(value.Contains("credits") || value.Contains("sketchfab") || value.Contains("attribution") || value.Contains("источник")) return false;
        }
        return true;
    }
    void Capture(string name,int width=1440,int height=900) { GameManager.Instance.UI.Capture(Path.Combine(output,name+".png"),width,height); }
    IEnumerator Start()
    {
        output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Logs")); Directory.CreateDirectory(output);
        yield return new WaitForSecondsRealtime(1);
        var gm=GameManager.Instance;
        Check(gm.Screen==RunnerScreen.Home && !gm.IsRunning,"main menu opens on launch");
        gm.UI.CycleFocus(false);
        Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name=="ShopButton","keyboard focus advances to shop");
        gm.UI.CycleFocus(true);
        Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name=="PlayButton","reverse keyboard focus returns to play");
        Check(CleanText(),"menu uses opaque text and contains no credits overlay");
        Capture("ui-home");
        Press("ShopButton");
        Check(gm.Screen==RunnerScreen.Shop && gm.UI.ActiveButtonCount==5,"shop has four real items and back action");
        Check(!gm.UI.FindButton("BuyStyle1").interactable,"unaffordable item is disabled");
        gm.SelectStyle(1);
        Check(RunnerProfile.Wallet==0 && !RunnerProfile.Owns(1),"insufficient balance cannot buy an item");
        for(int i=0;i<25;i++) RunnerProfile.CreditPickup();
        gm.UI.Show(RunnerScreen.Shop);
        Press("BuyStyle1");
        Check(gm.Screen==RunnerScreen.Confirm && RunnerProfile.Wallet==25,"purchase asks before spending");
        Capture("ui-purchase");
        Press("CancelButton");
        Check(RunnerProfile.Wallet==25 && !RunnerProfile.Owns(1),"cancelling purchase preserves wallet");
        Press("BuyStyle1"); Press("ConfirmButton");
        Check(RunnerProfile.Wallet==0 && RunnerProfile.Owns(1) && RunnerProfile.Equipped==1,"purchase deducts exact price and equips item");
        RunnerProfile.Purchase(1);
        Check(RunnerProfile.Wallet==0,"equipping owned item does not charge again");
        Capture("ui-shop");
        Press("BackButton");
        Press("SettingsButton");
        foreach(var slider in gm.UI.GetComponentsInChildren<Slider>())
        {
            if(slider.name=="SfxSlider") slider.value=.22f;
            if(slider.name=="AmbienceSlider") slider.value=.66f;
            if(slider.name=="SensitivitySlider") slider.value=1.4f;
        }
        Check(Mathf.Abs(RunnerProfile.Sfx-.22f)<.01f && Mathf.Abs(RunnerProfile.Ambience-.66f)<.01f,"audio sliders change saved sound levels");
        Check(Mathf.Abs(RunnerProfile.Sensitivity-1.4f)<.01f,"movement sensitivity is adjustable");
        Press("QualityButton");
        Check(RunnerProfile.Quality==0 && !gm.cameraTransform.GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing,"economy mode changes actual rendering");
        Press("FullscreenButton");
        Check(RunnerProfile.Fullscreen,"fullscreen preference toggles");
        Press("SplashButton");
        Check(!RunnerProfile.Splash,"death effect can be disabled");
        Capture("ui-settings");
        Capture("ui-settings-4x3",1024,768);
        Press("ResetSettings"); Press("CancelButton");
        Check(RunnerProfile.Quality==0,"cancelled reset preserves settings");
        Press("ResetSettings"); Press("ConfirmButton");
        Check(RunnerProfile.Quality==1 && RunnerProfile.Splash && Mathf.Abs(RunnerProfile.Sfx-.7f)<.01f,"confirmed reset restores defaults");
        Check(RunnerProfile.Owns(1) && RunnerProfile.Equipped==1,"reset settings keeps purchases");
        Press("FinishSettings");
        Press("HelpButton"); Check(gm.Screen==RunnerScreen.Help && CleanText(),"help is a separate opaque screen");
        Capture("ui-help"); Press("HelpDone");
        Press("StatsButton"); Check(gm.Screen==RunnerScreen.Stats,"statistics screen opens");
        Capture("ui-stats"); Press("BackButton");
        Press("PlayButton");
        Check(gm.Screen==RunnerScreen.Countdown && !gm.IsRunning,"play starts a countdown");
        yield return new WaitForSecondsRealtime(.3f);
        Check(gm.Player.transform.position.z==0,"countdown prevents unintended movement");
        gm.TogglePause();
        Check(gm.Screen==RunnerScreen.Paused && Time.timeScale==0,"pause freezes countdown");
        Press("PauseSettings"); Press("BackButton");
        Check(gm.Screen==RunnerScreen.Paused && Time.timeScale==0,"return from settings stays paused");
        Press("ResumeButton");
        gm.StartRun(true);
        yield return new WaitForSeconds(.65f);
        Check(gm.IsRunning && gm.Player.transform.position.z>3,"run begins after countdown");
        Check(gm.Pickups>0 && RunnerProfile.Wallet==gm.Pickups,"collected crystals reach persistent wallet");
        Check(gm.UI.ActiveButtonCount==1 && CleanText(),"running HUD contains only game data and pause");
        foreach(var text in gm.UI.VisibleTexts)
            Check(!text.text.Contains("Space") && !text.text.Contains("подкат") && !text.text.Contains("A/D"),"HUD has no tutorial text");
        gm.TogglePause(); var position=gm.Player.transform.position;
        yield return new WaitForSecondsRealtime(.3f);
        Check(gm.Player.transform.position==position,"player stays still while paused");
        Capture("ui-pause");
        Press("ResumeButton");
        gm.Player.Die();
        Check(gm.Screen==RunnerScreen.Results && RunnerProfile.Best>=Mathf.FloorToInt(gm.score),"death opens results and records best score");
        int distance=RunnerProfile.Distance,wallet=RunnerProfile.Wallet;
        gm.GameOver();
        Check(RunnerProfile.Distance==distance && RunnerProfile.Wallet==wallet,"result cannot be paid or recorded twice");
        Capture("ui-results");
        Press("ResultsShop"); Press("BackButton");
        Check(gm.Screen==RunnerScreen.Results,"shop returns to results when opened there");
        Press("RetryButton");
        yield return new WaitForSecondsRealtime(.65f);
        gm=GameManager.Instance;
        Check(gm.Player.Alive && gm.Pickups==0 && gm.Screen==RunnerScreen.Countdown,"retry starts a fresh countdown");
        Check(RunnerProfile.Owns(1) && RunnerProfile.Equipped==1 && RunnerProfile.Wallet==wallet,"purchases and wallet survive scene reload");
        gm.GoHome();
        yield return new WaitForSecondsRealtime(.6f);
        gm=GameManager.Instance;
        Check(gm.Screen==RunnerScreen.Home && CleanText(),"home navigation restores a clean menu");
        RunnerProfile.Save();
        Check(PlayerPrefs.GetInt("BR_TEST_Equipped",-1)==1,"equipped item is written to persistent storage");
        Capture("ui-final-home");
        Complete();
    }
    void Update()
    {
        if(!finished && Time.realtimeSinceStartup>120) { Check(false,"usability check timed out"); Complete(); }
    }
    void Complete()
    {
        if(finished) return; finished=true;
        File.WriteAllText(Path.Combine(output,"usability-result.txt"),report.ToString());
        RunnerProfile.ClearDiagnostics(); Application.Quit(failed ? 1 : 0);
    }
}
