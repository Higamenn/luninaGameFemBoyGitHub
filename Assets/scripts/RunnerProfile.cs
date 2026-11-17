using UnityEngine;

public static class RunnerProfile
{
    public const string Version="1.0.0";
    public static bool Diagnostics { get; private set; }
    static string prefix="BR1_";
    public static readonly string[] StyleNames={"Розовый рассвет","Лесной свет","Золотой час","Лунная тропа"};
    public static readonly int[] Prices={0,25,60,100};
    public static readonly Color[] StyleColors={new Color(.92f,.39f,.62f),new Color(.28f,.81f,.59f),new Color(1,.73f,.26f),new Color(.52f,.57f,1)};
    public static int Wallet=>Get("Wallet",0);
    public static int Best=>Get("Best",Diagnostics ? 0 : PlayerPrefs.GetInt("RunnerBest",0));
    public static int Runs=>Get("Runs",0);
    public static int Collected=>Get("Collected",0);
    public static int Distance=>Get("Distance",0);
    public static int Equipped=>Mathf.Clamp(Get("Equipped",0),0,3);
    public static int Quality=>Get("Quality",1);
    public static bool Fullscreen=>Get("Fullscreen",0)==1;
    public static float Sfx=>GetFloat("Sfx",.7f);
    public static float Ambience=>GetFloat("Ambience",.35f);
    public static float Sensitivity=>GetFloat("Sensitivity",1);
    public static bool Splash=>Get("Splash",1)==1;
    static int Get(string key,int fallback)=>PlayerPrefs.GetInt(prefix+key,fallback);
    static float GetFloat(string key,float fallback)=>PlayerPrefs.GetFloat(prefix+key,fallback);
    public static bool Owns(int id)=>id>=0 && id<4 && (Get("Owned",1)&(1<<id))!=0;
    public static bool Purchase(int id)
    {
        if(id<0 || id>=4) return false;
        if(Owns(id)) { Equip(id); return true; }
        if(Wallet<Prices[id]) return false;
        PlayerPrefs.SetInt(prefix+"Wallet",Wallet-Prices[id]);
        PlayerPrefs.SetInt(prefix+"Owned",Get("Owned",1)|(1<<id));
        PlayerPrefs.SetInt(prefix+"Equipped",id); Save(); return true;
    }
    public static void Equip(int id) { if(Owns(id)) { PlayerPrefs.SetInt(prefix+"Equipped",id); Save(); } }
    public static void CreditPickup()
    {
        PlayerPrefs.SetInt(prefix+"Wallet",Wallet+1);
        PlayerPrefs.SetInt(prefix+"Collected",Collected+1);
    }
    public static void BeginRun() { PlayerPrefs.SetInt(prefix+"Runs",Runs+1); }
    public static void FinishRun(int score,int distance)
    {
        PlayerPrefs.SetInt(prefix+"Best",Mathf.Max(Best,score));
        PlayerPrefs.SetInt(prefix+"Distance",Distance+Mathf.Max(0,distance));
        Save();
    }
    public static void SetFloat(string key,float value)
    {
        if(key=="Sfx" || key=="Ambience") value=Mathf.Clamp01(value);
        if(key=="Sensitivity") value=Mathf.Clamp(value,.7f,1.5f);
        PlayerPrefs.SetFloat(prefix+key,value);
    }
    public static void SetInt(string key,int value) { PlayerPrefs.SetInt(prefix+key,value); }
    public static void ResetSettings()
    {
        foreach(var key in new[]{"Sfx","Ambience","Quality","Fullscreen","Sensitivity","Splash"}) PlayerPrefs.DeleteKey(prefix+key);
        Save();
    }
    public static void Save() { PlayerPrefs.Save(); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void DiagnosticStorage()
    {
        var args=System.Environment.GetCommandLineArgs();
        Diagnostics=System.Array.IndexOf(args,"--runner-smoke")>=0 || System.Array.IndexOf(args,"--usability-check")>=0;
        if(Diagnostics)
        {
            prefix="BR_TEST_";
            ClearDiagnostics();
        }
    }
    public static void ClearDiagnostics()
    {
        if(!Diagnostics) return;
        foreach(var key in new[]{"Wallet","Best","Runs","Collected","Distance","Equipped","Owned","Sfx","Ambience","Quality","Fullscreen","Sensitivity","Splash"}) PlayerPrefs.DeleteKey(prefix+key);
        Save();
    }
}
