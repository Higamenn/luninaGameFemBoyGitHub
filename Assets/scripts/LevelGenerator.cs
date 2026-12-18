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
    Material road, gold;
    NatureLibrary nature;
    ForestScenery scenery;
    Mesh crystal;

    void Start()
    {
        player = GameManager.Instance.Player.transform;
        nature=gameObject.AddComponent<NatureLibrary>(); nature.Initialize();
        scenery=gameObject.AddComponent<ForestScenery>(); scenery.Initialize(nature);
        road = ForestScenery.Surface("brown_mud_03",new Color(.95f,.96f,.84f),.38f);
        gold = MakeMaterial(new Color(1, .69f, .13f), true);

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
            Cube(root.transform, "Road", new Vector3(x, -.25f, segmentLength / 2), new Vector3(3, .5f, segmentLength), road);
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
        if (!safe && kind == 2)
        {
            var enemy = new GameObject("ForestSentinel");
            enemy.transform.SetParent(root.transform, false);
            enemy.transform.localPosition = new Vector3((hazardLane - 1) * 3, 0, hazardZ);
            enemy.AddComponent<ForestSentinel>();
        }
        scenery.Populate(root.transform,segmentLength);
        int rewardLane = safe ? 1 : (hazardLane + (index % 2 == 0 ? 1 : 2)) % 3;
        for (float z = 3; z < segmentLength - 1; z += 3)
        {
            var reward = Cube(root.transform, "Coin", new Vector3((rewardLane - 1) * 3, 1, z), new Vector3(.38f,.38f,.13f), gold);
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
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        const int sides = 20;
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2 / sides;
            float b = (i + 1) * Mathf.PI * 2 / sides;
            Vector3 left = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * .65f;
            Vector3 right = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * .65f;
            Vector3 front = Vector3.forward * .3f;
            int n = vertices.Count;
            vertices.AddRange(new[]{front,left+front,right+front,-front,right-front,left-front,left+front,left-front,right-front,right+front});
            triangles.AddRange(new[]{n,n+1,n+2,n+3,n+4,n+5,n+6,n+7,n+8,n+6,n+8,n+9});
        }
        var mesh=new Mesh { name="FacetedCrystal" };
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); return mesh;
    }
    void OnDestroy()
    {
        foreach (var material in new[] { road, gold }) if (material != null) Destroy(material);
        if(crystal!=null) Destroy(crystal);
    }
}
