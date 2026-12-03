using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class HoseSetup
{
    static Bounds Measure(GameObject obj)
    {
        var renderers=obj.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;
        foreach(var r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
    static BoxCollider WorldBox(Transform parent,string label,Bounds bounds)
    {
        var g=new GameObject(label);
        g.transform.position=bounds.center;
        g.transform.SetParent(parent,true);
        var box=g.AddComponent<BoxCollider>();
        box.size=bounds.size;
        return box;
    }
    static Material MaterialAsset(string name,Color color)
    {
        var mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        mat.SetColor("_BaseColor",color);
        AssetDatabase.CreateAsset(mat,"Assets/Rescue/"+name+".mat");
        return mat;
    }
    public static void Install()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/RescueMission.unity");
        if(UnityEngine.Object.FindAnyObjectByType<HoseMission>())return;
        var mission=new GameObject("Hose mission").AddComponent<HoseMission>();
        var audioFields = new SerializedObject(mission);
        audioFields.FindProperty("waterClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Rescue/Audio/WaterFlow.mp3");
        audioFields.FindProperty("crackleClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Rescue/Audio/FireCrackle.ogg");
        audioFields.FindProperty("hissClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Rescue/Audio/ExtinguishHiss.wav");
        audioFields.ApplyModifiedPropertiesWithoutUndo();
        mission.waterMaterial=MaterialAsset("Water stream",new Color(.24f,.76f,1));
        mission.flameMaterial=MaterialAsset("Sofa flames",Color.white);
        foreach(string name in new[]{"Captain","Resident (carried)","Bookshelf","Standing lamp","Fire engine","Hydrant","Sofa"})
        {
            var target=GameObject.Find(name);
            var bounds=Measure(target);
            var box=WorldBox(target.transform,"Hose collision",bounds);
            if(name!="Sofa")continue;
            mission.couch=box;
            var center=bounds.center;center.y=bounds.max.y+.3f;
            mission.fireTarget=WorldBox(target.transform,"Burning upholstery",new Bounds(center,new Vector3(bounds.size.x*.85f,.85f,bounds.size.z*.85f)));
            mission.fireTarget.isTrigger=true;
        }
        var p=new GameObject("First person firefighter");
        p.transform.SetParent(mission.transform);
        p.transform.position=new Vector3(0,.02f,-1.8f);
        p.layer=2;
        mission.player=p.AddComponent<CharacterController>();
        mission.player.height=1.75f;mission.player.radius=.29f;mission.player.center=Vector3.up*.875f;
        var camera=Camera.main;
        camera.transform.SetParent(p.transform,false);
        camera.transform.localPosition=Vector3.up*1.48f;
        camera.transform.localRotation=Quaternion.identity;
        camera.fieldOfView=67;camera.nearClipPlane=.04f;
        mission.view=camera;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Rescue/Models/Equipment/HoseNozzle.glb");
        var nozzle=(GameObject)PrefabUtility.InstantiatePrefab(model,camera.transform);
        nozzle.name="Handheld nozzle";
        nozzle.transform.localPosition=new Vector3(.19f,-.15f,.31f);
        nozzle.transform.localRotation=Quaternion.Euler(0,180,0);
        var tip=new GameObject("Outlet").transform;
        tip.SetParent(camera.transform,false);
        var nozzleBounds=Measure(nozzle);
        tip.position=new Vector3(nozzleBounds.center.x,nozzleBounds.center.y+.025f,nozzleBounds.max.z);
        mission.nozzleTip=tip;
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save mission");
        Debug.Log("HOSE_INSTALLED");
    }
    public static void Verify()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/RescueMission.unity");
        SessionState.SetBool("CheckRescueHose",true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod]
    static void RegisterPlayCheck()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if(state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CheckRescueHose",false))return;
            SessionState.EraseBool("CheckRescueHose");
            EditorApplication.delayCall += () =>
            {
                try { CheckHits(); EditorApplication.Exit(0); }
                catch(Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
            };
        };
    }
    static void CheckHits()
    {
        var h=UnityEngine.Object.FindAnyObjectByType<HoseMission>();
        if(!h)throw new Exception("Missing mission");
        Physics.SyncTransforms();
        var blocked=h.view.transform.position;
        var aim=h.fireTarget.bounds.center;
        var ray=(aim-blocked).normalized;
        if(!Physics.Raycast(blocked,ray,out var hit,13) || !hit.transform.IsChildOf(GameObject.Find("Characters").transform))
            throw new Exception("Initial line of sight is not blocked by a character: "+hit.collider);
        h.Spray(blocked,ray,1);
        if(h.Heat!=1)throw new Exception("Water passed through character");
        var clear=blocked+Vector3.right*2.6f;
        ray=(aim-clear).normalized;
        h.Spray(clear,ray,1);
        if(!(h.Heat>0 && h.Heat<1))throw new Exception("Direct hit did not reduce heat");
        h.Spray(clear,ray,3);
        if(h.Heat!=0 || h.fireTarget.enabled)throw new Exception("Fire did not extinguish");
        Debug.Log("HOSE_VERIFIED: occlusion, direct hit, extinguished");
    }
}
