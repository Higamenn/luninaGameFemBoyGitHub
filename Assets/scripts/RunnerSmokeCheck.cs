using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Optional end-to-end physics check, invoked only by the --runner-smoke argument.
public class RunnerSmokeCheck : MonoBehaviour
{
    string output;
    readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    bool failed;
    int previousBest;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--runner-smoke") < 0 ||
            FindFirstObjectByType<RunnerSmokeCheck>() != null) return;
        var runner = new GameObject("SmokeCheck");
        DontDestroyOnLoad(runner);
        runner.AddComponent<RunnerSmokeCheck>();
    }
    void Check(bool condition, string name)
    {
        report.AppendLine((condition ? "PASS " : "FAIL ") + name);
        if (!condition) failed = true;
        Debug.Log((condition ? "PASS " : "FAIL ") + name);
    }
    IEnumerator Start()
    {
        output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../..", "Logs"));
        Directory.CreateDirectory(output);
        Application.targetFrameRate = 60;
        yield return null;
        yield return new WaitForSecondsRealtime(2);
        var gm = GameManager.Instance;
        previousBest = gm.Best;
        var p = gm.Player;
        Check(!gm.IsRunning && p.transform.position.z == 0, "start menu keeps player still");
        Check(p.GetComponentsInChildren<SkinnedMeshRenderer>().Length > 0, "supplied skinned model instantiated");
        Check(p.GetComponent<RunnerVisual>().UprightDot>.98f,"imported character stands upright");
        Check(FindFirstObjectByType<NatureLibrary>()!=null && Resources.Load<GameObject>("Nature/Models/tree_small_02")!=null,"phototextured nature assets loaded");
        Capture(gm.cameraTransform.GetComponent<Camera>(),Path.Combine(output,"forest-start.png"));
        yield return new WaitForSecondsRealtime(.3f);
        gm.StartRun();
        yield return new WaitForSeconds(.5f);
        Check(p.Grounded && p.transform.position.z > 3, "forward motion and ground contact");
        Check(p.GetComponent<RunnerVisual>().UprightDot>.94f,"running pose remains upright");
        Check(gm.Pickups > 0, "crystal trigger collection");
        p.SetLane(0);
        yield return new WaitForSeconds(.25f);
        Check(Mathf.Abs(p.transform.position.x + 3) < .05f, "left lane change");
        p.SetLane(2);
        yield return new WaitForSeconds(.4f);
        Check(Mathf.Abs(p.transform.position.x - 3) < .05f, "right lane change");
        p.SetLane(1);
        yield return new WaitForSeconds(.25f);

        var barrier = Hazard(p, 3, .5f, 1);
        p.Jump();
        yield return new WaitForSeconds(.24f);
        Check(p.transform.position.y > 1.2f, "jump gains clearance");
        yield return new WaitForSeconds(.65f);
        Check(p.Alive && p.Grounded, "jump clears physical barrier and lands");
        Destroy(barrier);
        var gate = Hazard(p, 3, 2, 1.6f);
        p.Slide();
        yield return new WaitForSeconds(.45f);
        Check(p.Alive && p.IsSliding() && p.GetComponent<CharacterController>().height < .8f, "slide clears overhead gate");
        Check(p.GetComponent<RunnerVisual>().UprightDot<.55f,"slide uses a separate low pose");
        Capture(gm.cameraTransform.GetComponent<Camera>(),Path.Combine(output,"forest-slide.png"));
        Destroy(gate);
        yield return new WaitForSeconds(.45f);
        Check(!p.IsSliding() && p.GetComponent<CharacterController>().height > 1.8f, "slide restores standing collider");
        // Let the eased visual pose settle after collider restoration (LateUpdate runs after this coroutine).
        yield return new WaitForSeconds(.2f);
        Check(p.GetComponent<RunnerVisual>().UprightDot>.9f,"character stands back up after slide");
        gm.TogglePause();
        float z = p.transform.position.z;
        yield return new WaitForSecondsRealtime(.3f);
        Check(p.transform.position.z == z && !gm.IsRunning, "pause freezes movement");
        gm.enabled = false;
        gm.cameraTransform.position = p.transform.position + new Vector3(0, 1.5f, 4);
        gm.cameraTransform.LookAt(p.transform.position + Vector3.up);
        yield return null;
        Capture(gm.cameraTransform.GetComponent<Camera>(),Path.Combine(output,"forest-character.png"));
        yield return new WaitForSecondsRealtime(.2f);
        gm.enabled = true;
        gm.TogglePause();
        yield return new WaitForSeconds(.7f);
        Capture(gm.cameraTransform.GetComponent<Camera>(),Path.Combine(output,"forest-running.png"));
        yield return new WaitForSeconds(.2f);

        var actualLog=FindHazard(Obstacle.ObstacleType.Ground);
        Check(actualLog!=null,"real fallen-log obstacle generated");
        if(actualLog!=null)
        {
            var box=actualLog.GetComponent<BoxCollider>();
            Place(p,new Vector3(box.bounds.center.x,.04f,box.bounds.min.z-4));
            yield return new WaitForSeconds(.12f);
            p.Jump();
            yield return new WaitForSeconds(.9f);
            Check(p.Alive && p.transform.position.z>box.bounds.max.z,"jump clears downloaded log geometry");
        }
        var actualBranch=FindHazard(Obstacle.ObstacleType.Flying);
        if(actualBranch!=null)
        {
            var box=actualBranch.GetComponent<BoxCollider>();
            Place(p,new Vector3(box.bounds.center.x,.04f,box.bounds.min.z-3.5f));
            yield return new WaitForSeconds(.1f);
            p.Slide();
            yield return new WaitForSeconds(.7f);
            Check(p.Alive && p.transform.position.z>box.bounds.max.z,"slide clears real low branch");
        }
        var actualPit=FindHazard(Obstacle.ObstacleType.Gap);
        if(actualPit!=null)
        {
            var box=actualPit.GetComponent<BoxCollider>();
            Place(p,new Vector3(box.bounds.center.x,.04f,box.bounds.min.z-2.2f));
            yield return new WaitForSeconds(.1f);
            p.Jump();
            yield return new WaitForSeconds(.9f);
            Check(p.Alive && p.Grounded && p.transform.position.z>box.bounds.max.z,"jump crosses actual forest gap");
        }

        // Teleport ahead with controller temporarily disabled to exercise catch-up generation.
        var cc = p.GetComponent<CharacterController>();
        cc.enabled = false;
        p.transform.position = new Vector3(0, 3, 2000);
        cc.enabled = true;
        yield return null;
        yield return null;
        var generator = FindFirstObjectByType<LevelGenerator>();
        Check(generator.transform.childCount < 16, "old track segments and obstacles cleaned up after 2km");
        Check(generator.transform.childCount >= 5, "track generated ahead after 2km");
        // Restart provides a clean, deterministic floor for the final collision check.
        gm.RestartGame();
        yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        gm = GameManager.Instance; p = gm.Player;
        Check(!gm.IsRunning && !gm.isGameOver && gm.Pickups == 0 && p.Alive, "restart resets run state");
        gm.StartRun();
        yield return new WaitForSeconds(.3f);
        Hazard(p, 3, .5f, 1);
        yield return new WaitForSeconds(.5f);
        Check(gm.isGameOver && !p.Alive && !gm.IsRunning, "physical collision ends run");
        var splash=FindFirstObjectByType<DeathSplash>();
        Check(splash!=null && splash.GetComponent<ParticleSystem>().particleCount>20,"white sweat droplets emitted on death");
        Capture(gm.cameraTransform.GetComponent<Camera>(),Path.Combine(output,"forest-death.png"));
        z = p.transform.position.z;
        yield return new WaitForSeconds(.2f);
        Check(p.transform.position.z == z, "dead player stops moving");
        Check(gm.Best >= Mathf.FloorToInt(gm.score), "best score saved");
        yield return new WaitForSeconds(1.6f);
        Check(FindFirstObjectByType<DeathSplash>()==null,"sweat burst cleans itself up");
        File.WriteAllText(Path.Combine(output, "smoke-result.txt"), report.ToString());
        PlayerPrefs.SetInt("RunnerBest", previousBest);
        PlayerPrefs.Save();
        Application.Quit(failed ? 1 : 0);
    }
    static GameObject Hazard(PlayerController p, float ahead, float y, float height)
    {
        var hazard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hazard.name = "SmokeHazard";
        hazard.transform.position = new Vector3(p.transform.position.x, y, p.transform.position.z + ahead);
        hazard.transform.localScale = new Vector3(2.4f, height, .5f);
        hazard.AddComponent<Obstacle>();
        hazard.GetComponent<Renderer>().enabled=false;
        return hazard;
    }
    static Obstacle FindHazard(Obstacle.ObstacleType type)
    {
        Obstacle nearest=null;
        foreach(var obstacle in FindObjectsByType<Obstacle>(FindObjectsSortMode.None))
            if(obstacle.obstacleType==type && obstacle.transform.position.z>GameManager.Instance.Player.transform.position.z &&
                (nearest==null || obstacle.transform.position.z<nearest.transform.position.z)) nearest=obstacle;
        return nearest;
    }
    static void Place(PlayerController player,Vector3 position)
    {
        var controller=player.GetComponent<CharacterController>();
        controller.enabled=false; player.transform.position=position; controller.enabled=true;
        player.SetLane(Mathf.RoundToInt(position.x/3)+1);
    }
    static void Capture(Camera camera,string path)
    {
        var texture=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
        texture.Create();
        RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination=texture });
        var previous=RenderTexture.active; RenderTexture.active=texture;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
        File.WriteAllBytes(path,image.EncodeToPNG());
        RenderTexture.active=previous;
        texture.Release(); Destroy(texture); Destroy(image);
    }
}
