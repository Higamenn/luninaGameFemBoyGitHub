using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class CharacterProbe
{
    public static void Inspect()
    {
        var model = Object.Instantiate(Resources.Load<GameObject>("Boykisser/source/ImageToStl_com_be510c0ad7de4e80b1effdeddaea3709"));
        var report = new StringBuilder();
        foreach (var t in model.GetComponentsInChildren<Transform>())
            if (t.name.StartsWith("Head_") || t.name.StartsWith("Pelvis_") || t.name.StartsWith("Foot") || t.name.StartsWith("Toe") || t.name.StartsWith("UpperArm") || t.name.StartsWith("ForeArm"))
                report.AppendLine(t.name + " position " + t.position.ToString("F4") + " rotation " + t.eulerAngles.ToString("F2"));
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh(); r.BakeMesh(baked);
            report.AppendLine(r.name + " world bounds " + r.bounds + " baked " + baked.bounds);
            report.AppendLine("renderer pose " + r.transform.position + " rotation " + r.transform.eulerAngles);
            var vertices = baked.vertices;
            var weights = r.sharedMesh.boneWeights;
            foreach(var prefix in new[]{"Head_","FootL_","Pelvis_"})
            {
                Vector3 sum = Vector3.zero; float total = 0;
                for(int i = 0; i < weights.Length; i++)
                {
                    var w = weights[i];
                    if(r.bones[w.boneIndex0].name.StartsWith(prefix)) { sum += r.transform.TransformPoint(vertices[i]) * w.weight0; total += w.weight0; }
                }
                if(total > 0) report.AppendLine(prefix + " skin centre " + (sum / total).ToString("F4"));
            }
            Object.DestroyImmediate(baked);
        }
        File.WriteAllText("Logs/character-probe.txt", report.ToString());
        Object.DestroyImmediate(model);
    }
}
