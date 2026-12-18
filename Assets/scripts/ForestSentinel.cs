using UnityEngine;

public class ForestSentinel : MonoBehaviour
{
    float origin;
    ForestCharacters body;
    void Awake()
    {
        origin=transform.position.z;
        var model=new GameObject("SentinelModel");
        model.transform.SetParent(transform,false);
        model.transform.localScale=Vector3.one*.5f;
        model.transform.localRotation=Quaternion.Euler(0,180,0);
        body=model.AddComponent<ForestCharacters>();
        body.Build(false);
        var box=gameObject.AddComponent<BoxCollider>();
        box.center=Vector3.up*.48f;
        box.size=new Vector3(.63f,.96f,.55f);
        gameObject.AddComponent<Obstacle>().obstacleType=Obstacle.ObstacleType.Ground;
    }
    void Update()
    {
        var game=GameManager.Instance;
        if(!game.IsRunning || Mathf.Abs(game.Player.transform.position.z-transform.position.z)>22) return;
        var position=transform.position;
        position.z=Mathf.MoveTowards(position.z,origin-5,2.4f*Time.deltaTime);
        transform.position=position;
        body.Pose(Mathf.Sin(Time.time*11));
    }
}
