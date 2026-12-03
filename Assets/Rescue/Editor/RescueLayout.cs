using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RescueLayout
{
    const string Root = "Assets/Rescue/Models/";
    const string Scene = "Assets/Scenes/RescueMission.unity";
    static Transform Group(string name, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }
    static Bounds BoundsOf(GameObject g)
    {
        var renderers = g.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new Exception("Empty model: " + g.name);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
    static Transform Place(string file, string folder, Transform parent, string name, Vector3 floor, float extent, bool height = false, float yaw = 0, float roll = 0)
    {
        var path = Directory.GetFiles("Assets",file+".glb",SearchOption.AllDirectories).Single().Replace('\\','/');
        var target = Root+folder+"/"+Path.GetFileName(path);
        if(path != target)
        {
            Directory.CreateDirectory(Root+folder);
            AssetDatabase.Refresh();
            var error = AssetDatabase.MoveAsset(path,target);
            if(error.Length>0) throw new Exception(error);
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(target);
        if (!asset) throw new Exception("Import failed: "+target);
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
        obj.name = name;
        var t = obj.transform;
        var b = BoundsOf(obj);
        t.localScale *= extent/(height ? b.size.y : Mathf.Max(b.size.x,b.size.y,b.size.z));
        t.rotation = Quaternion.Euler(0,yaw,roll);
        b=BoundsOf(obj);
        t.position += floor-new Vector3(b.center.x,b.min.y,b.center.z);
        return t;
    }
    static void Slab(Transform parent,string name, Vector3 center, Vector3 size,Color color)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name=name;obj.transform.SetParent(parent);obj.transform.position=center;obj.transform.localScale=size;
        var path="Assets/Rescue/"+name+".mat";
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=color;
        AssetDatabase.CreateAsset(mat,path);obj.GetComponent<Renderer>().sharedMaterial=mat;
    }
    public static void Build()
    {
        if(File.Exists(Scene))throw new Exception("Scene already exists");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var people=Group("Characters");var pair=Group("Evacuation pair",people);
        var crew=Group("Hose team",people);
        Place("FireCaptain","Characters/Captain",pair,"Captain",new Vector3(0,0,1),1.83f,true,180);
        Place("Man in Long Sleeves-DLptRuewTn","Characters/Resident",pair,"Resident (carried)",new Vector3(0,.84f,.68f),1.65f,true,0,80);
        Place("HoseFirefighter","Characters/HoseCrew",crew,"Hose operator",new Vector3(-1.5f,0,-1),1.78f,true,20);
        var env=Group("Environment");var room=Group("Living room",env);
        Slab(room,"Floor",new Vector3(0,-.1f,2),new Vector3(9,.2f,8),new Color(.53f,.36f,.23f));
        Slab(room,"Rear wall",new Vector3(0,1.45f,6),new Vector3(9,2.9f,.2f),new Color(.63f,.72f,.68f));
        Slab(room,"Side wall",new Vector3(-4.5f,1.45f,2),new Vector3(.2f,2.9f,8),new Color(.78f,.72f,.62f));
        Place("Couch Medium-fFfoi1LNKY","Interior",room,"Sofa",new Vector3(0,0,4.6f),2.7f);
        Place("Shelf Small-0REJqMlmSW","Interior",room,"Bookshelf",new Vector3(-3.2f,0,5.3f),1.45f,true);
        Place("Light Floor-eBQtooeh43","Interior",room,"Standing lamp",new Vector3(2.4f,0,5),1.65f,true);
        var street=Group("Evacuation zone",env);
        Slab(street,"Street",new Vector3(0,-.15f,-5.5f),new Vector3(13,.26f,7),new Color(.24f,.28f,.31f));
        Place("FireEngine","Vehicles",street,"Fire engine",new Vector3(2.6f,0,-5.5f),5.5f,false,90);
        var kit=Group("Equipment");
        Place("FireHydrant","Equipment",kit,"Hydrant",new Vector3(-3,0,-3),.85f,true);
        Place("RolledHose","Equipment",kit,"Rolled hose",new Vector3(-2.4f,0,-3),.55f);
        Place("Coupling","Equipment",kit,"Spare coupling",new Vector3(-2.05f,0,-3),.14f);
        Place("WorkGloves","Equipment",kit,"Work gloves",new Vector3(-2.08f,0,-2.7f),.26f);
        Place("HoseNozzle","Equipment",kit,"Spare nozzle",new Vector3(-2.5f,0,-2.6f),.42f);
        var rig=Group("Lighting and camera");
        var cam=Group("Main Camera",rig).gameObject.AddComponent<Camera>();
        cam.tag="MainCamera";cam.gameObject.AddComponent<AudioListener>();
        cam.transform.position=new Vector3(10,7,-10);cam.transform.LookAt(new Vector3(0,.65f,0));cam.fieldOfView=52;
        var sun=Group("Late afternoon sun",rig).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;sun.transform.rotation=Quaternion.Euler(42,-32,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.68f,.72f);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=Scene)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Scene);
        if(UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length<15)throw new Exception("Missing scene renderers");
        Debug.Log("RESCUE_SCENE_VERIFIED");
    }

    [MenuItem("Tools/Flame & Blame/Apply Requested Changes")]
    public static void ApplyRequestedChanges()
    {
        AssetDatabase.Refresh();
        var scene=EditorSceneManager.OpenScene(Scene,OpenSceneMode.Single);
        var room=GameObject.Find("Living room")?.transform;
        if(!room)throw new Exception("Living room group is missing");
        var furniture=room.Find("Additional free furniture");
        if(!furniture)furniture=Group("Additional free furniture",room);
        if(furniture.childCount==0)
        {
            const string folder="Interior/Free Furniture Pack";
            Place("rug",folder,furniture,"Living room rug",new Vector3(0,.015f,3.55f),2.2f);
            Place("coffee_table",folder,furniture,"Coffee table",new Vector3(0,0,3.05f),1.12f,false,180);
            Place("armchair",folder,furniture,"Armchair",new Vector3(-2.25f,0,3.25f),.86f,false,35);
            Place("side_table",folder,furniture,"Side table",new Vector3(2.05f,0,3.55f),.58f);
            Place("potted_plant",folder,furniture,"Potted plant",new Vector3(3.65f,0,5.15f),.98f,true);
        }

        var objectives=UnityEngine.Object.FindAnyObjectByType<RescueObjectives>();
        if(!objectives)throw new Exception("RescueObjectives component is missing");
        var cat=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Rescue/Models/Characters/Cats/animal_cat.glb");
        if(!cat)throw new Exception("Cat model import failed");
        var serialized=new SerializedObject(objectives);
        serialized.FindProperty("catModelPrefab").objectReferenceValue=cat;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save mission scene");

        const string sampleScene="Assets/Scenes/SampleScene.unity";
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=sampleScene).ToArray();
        if(File.Exists(sampleScene) && !AssetDatabase.DeleteAsset(sampleScene))
            throw new Exception("Could not remove empty SampleScene");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("REQUESTED_CHANGES_APPLIED: cat model, five furniture props, SampleScene removed");
    }
}
