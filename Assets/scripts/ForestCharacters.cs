using UnityEngine;

public class ForestCharacters : MonoBehaviour
{
    Material fur, cream, dark, accent;
    Transform left, right, tail;

    public void Build(bool fox)
    {
        fur = ColorMaterial(fox ? new Color(.86f,.29f,.09f) : new Color(.22f,.33f,.28f));
        cream = ColorMaterial(new Color(1,.84f,.61f));
        dark = ColorMaterial(new Color(.12f,.075f,.06f));
        accent = ColorMaterial(fox ? new Color(.1f,.45f,.37f) : new Color(1,.26f,.13f));
        var shape = fox ? PrimitiveType.Sphere : PrimitiveType.Cube;
        Part(shape, new Vector3(0,.92f,0), new Vector3(.69f,.8f,.55f), fur);
        Part(shape, new Vector3(0,1.52f,.05f), new Vector3(.76f,.58f,.64f), fur);
        Part(shape, new Vector3(0,1.43f,.35f), new Vector3(.43f,.24f,.27f), cream);
        for (int side=-1; side<=1; side+=2)
        {
            Part(shape,new Vector3(side*.16f,1.59f,.34f),new Vector3(.09f,.12f,.065f),fox ? dark : accent);
            var ear=Part(PrimitiveType.Sphere,new Vector3(side*.25f,1.85f,.02f),new Vector3(.19f,.42f,.19f),fur);
            ear.localRotation=Quaternion.Euler(0,0,-side*19);
            Part(shape,new Vector3(side*.39f,.94f,.06f),new Vector3(.2f,.54f,.23f),fur);
        }
        left=Part(shape,new Vector3(-.18f,.31f,0),new Vector3(.26f,.56f,.31f),dark);
        right=Part(shape,new Vector3(.18f,.31f,0),new Vector3(.26f,.56f,.31f),dark);
        Part(shape,new Vector3(0,1.19f,.02f),new Vector3(.71f,.15f,.58f),accent);
        if (fox)
        {
            Part(shape,new Vector3(0,1.46f,.48f),new Vector3(.12f,.085f,.08f),dark);
            tail=Part(shape,new Vector3(0,.66f,-.53f),new Vector3(.46f,.36f,.91f),fur);
            Part(shape,new Vector3(0,.7f,-.92f),new Vector3(.29f,.28f,.33f),cream).SetParent(tail,true);
        }
    }

    Material ColorMaterial(Color color) => new Material(Shader.Find("Universal Render Pipeline/Lit")) { color=color };
    Transform Part(PrimitiveType shape,Vector3 position,Vector3 scale,Material material)
    {
        var part=GameObject.CreatePrimitive(shape);
        part.GetComponent<Collider>().enabled=false;
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(transform,false);
        part.transform.localPosition=position;
        part.transform.localScale=scale;
        part.GetComponent<Renderer>().sharedMaterial=material;
        return part.transform;
    }
    public void Pose(float stride)
    {
        left.localRotation=Quaternion.Euler(stride*38,0,0);
        right.localRotation=Quaternion.Euler(-stride*38,0,0);
        if(tail!=null) tail.localRotation=Quaternion.Euler(-18,stride*20,0);
    }
    void OnDestroy()
    {
        foreach(var material in new[]{fur,cream,dark,accent}) if(material!=null) Destroy(material);
    }
}
