using UnityEngine;
using System.Collections.Generic;

public class LevelGenerator : MonoBehaviour
{
    [Min(16)] public float segmentLength = 20;
    [Min(80)] public float spawnDistance = 140;
    public Transform player;
    readonly Queue<GameObject> segments = new Queue<GameObject>();
    float nextZ = -10;
    int index;
    Material road, pink, dark;
    NatureLibrary nature;
    ForestScenery scenery;
    Mesh crystal;

    void Start()
    {
        player = GameManager.Instance.Player.transform;
        nature=gameObject.AddComponent<NatureLibrary>(); nature.Initialize();
        scenery=gameObject.AddComponent<ForestScenery>(); scenery.Initialize(nature);
        road = ForestScenery.Surface("brown_mud_03",new Color(.95f,.96f,.84f),.38f);
        pink = MakeMaterial(new Color(1, .26f, .64f), true);
        dark = MakeMaterial(new Color(.04f, .055f, .025f));
        crystal=MakeCrystal();
        while (nextZ < spawnDistance) SpawnSegment();
    }
    void Update()
    {
        if (!GameManager.Instance.IsRunning) return;
        while (segments.Count > 0 && segments.Peek().transform.position.z + segmentLength < player.position.z - 25)
            Destroy(segments.Dequeue());
        // Catch up after a teleport without constructing thousands of already expired plants.
        int skip=Mathf.Max(0,Mathf.FloorToInt((player.position.z-30-nextZ)/segmentLength));
        nextZ+=skip*segmentLength; index+=skip;
        while (nextZ < player.position.z + spawnDistance) SpawnSegment();
    }
    void SpawnSegment()
    {
        var root = new GameObject("Track_" + index);
        root.transform.SetParent(transform, false);
        root.transform.position = new Vector3(0, 0, nextZ);
        segments.Enqueue(root);
        bool safe = index < 3;
        int hazardLane = Random.Range(0, 3);
        int kind = index == 3 ? 0 : index == 4 ? 1 : index == 5 ? 2 : Random.Range(0, 3);
        float hazardZ = segmentLength * .5f;
        for (int lane = 0; lane < 3; lane++)
        {
            float x = (lane - 1) * 3;
            if (!safe && kind == 2 && lane == hazardLane)
            {
                const float gapLength = 4;
                float edge = hazardZ - gapLength / 2;
                Cube(root.transform, "RoadBeforeGap", new Vector3(x, -.25f, edge / 2), new Vector3(3, .5f, edge), road);
                Cube(root.transform, "RoadAfterGap", new Vector3(x, -.25f, (hazardZ + gapLength / 2 + segmentLength) / 2), new Vector3(3, .5f, segmentLength - hazardZ - gapLength / 2), road);
                Cube(root.transform, "GapWarning", new Vector3(x, .015f, edge - .25f), new Vector3(2.9f, .02f, .3f), pink, false);
                var pit = Cube(root.transform, "Pit", new Vector3(x, -2, hazardZ), new Vector3(3, .2f, gapLength), dark);
                pit.AddComponent<Obstacle>().obstacleType = Obstacle.ObstacleType.Gap;
            }
            else Cube(root.transform, "Road", new Vector3(x, -.25f, segmentLength / 2), new Vector3(3, .5f, segmentLength), road);
            // Two lanes always remain open; successive rows are 20 metres apart.
            if (!safe && lane == hazardLane && kind != 2)
            {
                bool overhead = kind == 1;
                var hazard=new GameObject(overhead ? "LowBranch" : "FallenLog");
                hazard.transform.SetParent(root.transform,false);
                hazard.transform.localPosition=new Vector3(x,overhead ? 1.2f : 0,hazardZ);
                var log=nature.Spawn("dead_tree_trunk",hazard.transform,Vector3.zero,2.55f);
                var renderers=log.GetComponentsInChildren<Renderer>();
                var bounds=renderers[0].bounds;
                foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                var collider=hazard.AddComponent<BoxCollider>();
                collider.center=hazard.transform.InverseTransformPoint(bounds.center);
                collider.size=new Vector3(Mathf.Min(2.55f,bounds.size.x),bounds.size.y,Mathf.Max(.4f,bounds.size.z));
                hazard.AddComponent<Obstacle>().obstacleType = overhead ? Obstacle.ObstacleType.Flying : Obstacle.ObstacleType.Ground;
                if (overhead)
                {
                    nature.Spawn("tree_stump_01",root.transform,new Vector3(x-1.35f,0,hazardZ),1.25f,0);
                    nature.Spawn("tree_stump_01",root.transform,new Vector3(x+1.35f,0,hazardZ),1.25f,130);
                }
            }
        }
        scenery.Populate(root.transform,segmentLength);
        int rewardLane = safe ? 1 : (hazardLane + (index % 2 == 0 ? 1 : 2)) % 3;
        for (float z = 3; z < segmentLength - 1; z += 3)
        {
            var reward = Cube(root.transform, "Crystal", new Vector3((rewardLane - 1) * 3, 1, z), Vector3.one * .38f, pink);
            reward.GetComponent<MeshFilter>().sharedMesh=crystal;
            reward.GetComponent<BoxCollider>().isTrigger = true;
            reward.AddComponent<RunnerPickup>();
        }
        nextZ += segmentLength; index++;
    }
    static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collision = true)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name; cube.transform.SetParent(parent, false);
        cube.transform.localPosition = position; cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) { cube.GetComponent<Collider>().enabled = false; Destroy(cube.GetComponent<Collider>()); }
        return cube;
    }
    static Material MakeMaterial(Color color, bool glow = false)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.color = color; material.SetFloat("_Smoothness", .25f);
        if (glow) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 1.3f); }
        return material;
    }
    static Mesh MakeCrystal()
    {
        var ring=new[]{new Vector3(.65f,0,0),new Vector3(0,0,.65f),new Vector3(-.65f,0,0),new Vector3(0,0,-.65f)};
        var vertices=new List<Vector3>(); var triangles=new List<int>();
        for(int i=0;i<4;i++)
        {
            int n=vertices.Count;
            vertices.AddRange(new[]{Vector3.up*.85f,ring[i],ring[(i+1)%4],Vector3.down*.85f,ring[(i+1)%4],ring[i]});
            triangles.AddRange(new[]{n,n+2,n+1,n+3,n+5,n+4});
        }
        var mesh=new Mesh { name="FacetedCrystal" };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); return mesh;
    }
    void OnDestroy()
    {
        foreach (var material in new[] { road, pink, dark }) if (material != null) Destroy(material);
        if(crystal!=null) Destroy(crystal);
    }
}
