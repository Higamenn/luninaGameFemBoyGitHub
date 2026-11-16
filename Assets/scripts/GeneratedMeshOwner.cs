using UnityEngine;
public class GeneratedMeshOwner : MonoBehaviour
{
    public Mesh mesh;
    void OnDestroy() { if(mesh!=null) Destroy(mesh); }
}
