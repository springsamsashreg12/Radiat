using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
namespace Radiat {
public static class CreateBench {
    [MenuItem("Radiat/Create laboratory scene")]
    public static void Create(){
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var cam=new GameObject("Fixed Camera").AddComponent<Camera>();cam.tag="MainCamera";
        cam.transform.position=new Vector3(-1,0,-20);cam.orthographic=true;cam.orthographicSize=6;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.035f,.06f,.065f);
        var light=new GameObject("Lab Light").AddComponent<Light>();light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(30,-30,0);light.intensity=1.5f;
        var root=new GameObject("Laboratory");var bench=root.AddComponent<Bench>();
        var view=root.AddComponent<BenchView>();view.bench=bench;
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);view.particle=ball.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(ball);
        Shader shader=GraphicsSettings.currentRenderPipeline?Shader.Find("Universal Render Pipeline/Lit"):Shader.Find("Standard");
        view.particleMaterial=MakeMaterial("Particles",shader,new Color(.38f,1,.3f));
        view.deviceMaterial=MakeMaterial("Equipment",shader,Color.gray);
        root.AddComponent<BenchPanel>().benchCamera=cam;
        EditorSceneManager.SaveScene(scene,AssetDatabase.GenerateUniqueAssetPath("Assets/Radiat/Laboratory.unity"));
    }
    static Material MakeMaterial(string name,Shader shader,Color color){
        string path="Assets/Radiat/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(shader);m.color=color;m.enableInstancing=true;AssetDatabase.CreateAsset(m,path);return m;
    }
}
}
