using UnityEngine;
using System.Collections.Generic;

// Side objectives share the player's movement and the hose's first-hit raycast.
public sealed class RescueObjectives : MonoBehaviour
{
    enum CatStage { FindLadder, CarryLadder, Placed, CarryCat, Safe }
    enum CigaretteStage { Held, Falling, Smouldering, Out }
    CatStage catStage;
    CigaretteStage cigaretteStage;
    HoseMission hose;
    [SerializeField] GameObject catModelPrefab;
    Transform ladder, cat, kitten, basket, cigarette, ember;
    int rescued;
    Collider handTarget, buttTarget;
    Vector3 dropStart;
    float fallTime, wetTime, ascent;
    bool climbing;
    readonly Vector3 rack = new Vector3(1.75f,.28f,-1.28f);
    readonly Vector3 foot = new Vector3(3.05f,0,1.7f);
    readonly Vector3 sill = new Vector3(3.05f,2.95f,2.65f);
    readonly Vector3 landing = new Vector3(-3.15f,.08f,-4.32f);
    static readonly Color Metal=new Color32(145,167,166,255), Orange=new Color32(223,132,52,255),
        Coal=new Color32(55,50,46,255), Teal=new Color32(40,119,119,255);

    readonly Dictionary<Color, Material> finishes = new Dictionary<Color, Material>();
    void OnDestroy()
    {
        foreach(var material in finishes.Values) Destroy(material);
    }

    Transform Group(string label, Vector3 pos)
    {
        var t=new GameObject(label).transform;
        t.SetParent(transform,false); t.position=pos;
        return t;
    }
    Transform Part(Transform parent,string name,Vector3 pos,Vector3 size,Color color,
                   PrimitiveType form=PrimitiveType.Cube,bool solid=false)
    {
        var obj=GameObject.CreatePrimitive(form);
        obj.name=name;obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;obj.transform.localScale=size;
        if(!finishes.TryGetValue(color,out var material))
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color=color;
            finishes.Add(color,material);
        }
        obj.GetComponent<Renderer>().sharedMaterial=material;
        var c=obj.GetComponent<Collider>();
        c.enabled=solid;
        return obj.transform;
    }
    bool AddCatModel(Transform root)
    {
        var prefab=catModelPrefab;
        if(!prefab)return false;
        var visual=Instantiate(prefab,root);
        visual.name="Animated rescue cat";
        visual.transform.localPosition=Vector3.zero;
        visual.transform.localRotation=Quaternion.Euler(0,180,0);
        visual.transform.localScale=Vector3.one*.62f;
        return true;
    }
    void Awake()
    {
        hose=GetComponent<HoseMission>();
        var window=Group("Window above the ladder",sill);
        Part(window,"Wall",new Vector3(0,-1.1f,.35f),new Vector3(2.35f,4.1f,.16f),new Color(.58f,.46f,.36f),solid:true);
        Part(window,"Pane",new Vector3(0,.47f,.22f),new Vector3(1.45f,1.1f,.09f),Teal);
        Part(window,"Sill",Vector3.down*.06f,new Vector3(1.7f,.12f,.56f),Metal);
        ladder=Group("Rescue ladder",rack);
        foreach(float x in new[]{-.29f,.29f})
            Part(ladder,"Rail",new Vector3(x,1.55f,0),new Vector3(.09f,3.1f,.085f),Metal);
        for(int i=1;i<=9;i++)
            Part(ladder,"Rung",Vector3.up*(i*.31f),new Vector3(.55f,.065f,.07f),Orange);
        cat=Group("Ginger cat",sill);
        if(!AddCatModel(cat)){
            Part(cat,"Body",new Vector3(0,.19f,.06f),new Vector3(.43f,.37f,.5f),Orange,PrimitiveType.Sphere);
            Part(cat,"Head",new Vector3(0,.44f,-.12f),new Vector3(.42f,.36f,.33f),Orange,PrimitiveType.Sphere);
            foreach(float x in new[]{-.13f,.13f}){
                var ear=Part(cat,"Ear",new Vector3(x,.60f,-.12f),new Vector3(.135f,.135f,.09f),Orange);
                ear.localRotation=Quaternion.Euler(0,0,45);
                Part(cat,"Eye",new Vector3(x*.75f,.46f,-.27f),Vector3.one*.055f,Coal,PrimitiveType.Sphere);
            }
            Part(cat,"Nose",new Vector3(0,.40f,-.28f),Vector3.one*.05f,new Color(.94f,.47f,.45f),PrimitiveType.Sphere);
            Part(cat,"Tail",new Vector3(.23f,.25f,.19f),new Vector3(.09f,.4f,.11f),Orange,PrimitiveType.Sphere);
        }
        cat.position += Vector3.left*.29f;
        kitten=Instantiate(cat,transform);
        kitten.name="Ginger kitten";
        kitten.position=sill+Vector3.right*.28f;
        kitten.localScale=Vector3.one*.72f;
        basket=Group("Pet carrier",new Vector3(1.55f,.02f,-3.15f));
        Part(basket,"Base",Vector3.up*.06f,new Vector3(.95f,.12f,.75f),Teal);
        foreach(float x in new[]{-.45f,.45f})Part(basket,"Side",new Vector3(x,.18f,0),new Vector3(.06f,.34f,.75f),Teal);
        Part(basket,"Back",new Vector3(0,.18f,.35f),new Vector3(.95f,.34f,.06f),Teal);
        var smoker=Group("Smoker",new Vector3(-3.6f,0,-5.4f));
        var skin=new Color(.78f,.52f,.35f);
        foreach(float x in new[]{-.14f,.14f})Part(smoker,"Leg",new Vector3(x,.41f,0),new Vector3(.23f,.82f,.27f),Coal,solid:true);
        Part(smoker,"Jacket",Vector3.up*1.06f,new Vector3(.65f,.64f,.37f),Teal,solid:true);
        Part(smoker,"Head",Vector3.up*1.62f,new Vector3(.39f,.46f,.38f),skin,PrimitiveType.Sphere,true);
        Part(smoker,"Hair",Vector3.up*1.80f,new Vector3(.39f,.14f,.38f),Coal,PrimitiveType.Sphere);
        foreach(float x in new[]{-.085f,.085f})Part(smoker,"Eye",new Vector3(x,1.65f,.177f),Vector3.one*.038f,Coal,PrimitiveType.Sphere);
        Part(smoker,"Sleeve",new Vector3(.40f,1.24f,.045f),new Vector3(.28f,.19f,.22f),Teal);
        var hand=Part(smoker,"Hand holding cigarette",new Vector3(.55f,1.29f,.11f),new Vector3(.25f,.22f,.26f),skin,PrimitiveType.Sphere,true);
        handTarget=hand.GetComponent<Collider>();
        cigarette=Group("Cigarette",hand.position+new Vector3(.10f,.07f,.09f));
        Part(cigarette,"Paper",Vector3.zero,new Vector3(.20f,.045f,.045f),Color.white);
        ember=Part(cigarette,"Ember",Vector3.right*.105f,new Vector3(.05f,.055f,.055f),new Color(1,.20f,.02f));
        var hitBox=cigarette.gameObject.AddComponent<BoxCollider>();
        hitBox.size=new Vector3(.30f,.18f,.20f); hitBox.isTrigger=true; buttTarget=hitBox;
        ladder.rotation=Quaternion.Euler(0,90,-86);
    }
    bool Near(Vector3 point,float radius=1.75f)
    {
        var delta=hose.player.transform.position-point;
        return Mathf.Abs(delta.y)<1.8f && new Vector2(delta.x,delta.z).magnitude<radius;
    }
    public bool HandsBusy => climbing || catStage==CatStage.CarryLadder || catStage==CatStage.CarryCat;
    public bool OnLadder => climbing;
    public bool CatSafe => catStage==CatStage.Safe;
    public bool CigaretteOut => cigaretteStage==CigaretteStage.Out;

    public void Interact()
    {
        if(catStage==CatStage.FindLadder && Near(rack,2.2f)){
            catStage=CatStage.CarryLadder;
            ladder.SetParent(hose.view.transform,false);
            ladder.localPosition=new Vector3(.44f,-.34f,.42f);
            ladder.localRotation=Quaternion.Euler(78,0,0);
        }else if(catStage==CatStage.CarryLadder && Near(foot)){
            ladder.SetParent(transform,true);ladder.position=foot;ladder.rotation=Quaternion.Euler(16,0,0);
            catStage=CatStage.Placed;
        }else if(catStage==CatStage.Placed && climbing && ascent>=2.25f && Vector3.Distance(hose.view.transform.position,cat.position)<2f){
            catStage=CatStage.CarryCat;
            cat.SetParent(hose.view.transform,false);cat.localPosition=new Vector3(-.27f,-.40f,.59f);
            cat.localRotation=Quaternion.identity;
        }else if(catStage==CatStage.Placed && !climbing && Near(foot)){
            climbing=true;ascent=0;
            hose.player.Move(foot-Vector3.forward*.32f-hose.player.transform.position);
        }else if(catStage==CatStage.CarryCat && !climbing && Near(basket.position)){
            cat.SetParent(basket,false);cat.localPosition=new Vector3(rescued==0 ? -.20f : .20f,.13f,0);cat.localRotation=Quaternion.identity;
            rescued++;
            if(rescued==1){cat=kitten;catStage=CatStage.Placed;}
            else catStage=CatStage.Safe;
        }
    }

    public void Climb(float distance)
    {
        if(!climbing)return;
        ascent=Mathf.Clamp(ascent+distance,0,2.6f);
        var target=foot-Vector3.forward*.32f+new Vector3(0,ascent,ascent*.28f);
        hose.player.Move(target-hose.player.transform.position);
        if(distance<0 && ascent<=.001f)climbing=false;
    }

    public void WaterHit(Collider hit,float seconds)
    {
        if(cigaretteStage==CigaretteStage.Held && (hit==handTarget || hit==buttTarget)){
            dropStart=cigarette.position;cigaretteStage=CigaretteStage.Falling;
        }else if(cigaretteStage==CigaretteStage.Smouldering && hit==buttTarget){
            wetTime+=seconds;
            if(wetTime>=.55f){ember.gameObject.SetActive(false);cigaretteStage=CigaretteStage.Out;}
        }
    }
    void Update()
    {
        if(cigaretteStage!=CigaretteStage.Falling)return;
        fallTime=Mathf.Min(1,fallTime+Time.deltaTime*2);
        cigarette.position=Vector3.Lerp(dropStart,landing,fallTime)+Vector3.up*(.9f*fallTime*(1-fallTime));
        cigarette.rotation=Quaternion.Euler(0,fallTime*210,fallTime*180);
        if(fallTime>=1){
            cigaretteStage=CigaretteStage.Smouldering;
            ((BoxCollider)buttTarget).size=new Vector3(.48f,.20f,.38f);
        }
    }

    public string CatHint()
    {
        switch(catStage){
            case CatStage.FindLadder:return Near(rack,2.2f)?"E — взяти драбину":"Знайди драбину біля входу";
            case CatStage.CarryLadder:return Near(foot)?"E — приставити драбину":"Віднеси драбину під вікно з котом";
            case CatStage.Placed:return climbing?(ascent>=2.25f?"E — взяти кота":"W — вгору   •   S — вниз"):(Near(foot)?"E — стати на драбину":(rescued==1?"1/2 у переносці — повернися по кошеня":"Підійди до драбини"));
            case CatStage.CarryCat:return climbing?"S — спуститися з котом":(Near(basket.position)?"E — посадити кота в переноску":"Віднеси кота в бірюзову переноску у дворі");
            default:return "Обидва котики в переносці";
        }
    }
    public string SmokerHint => CigaretteOut?"Недопалок загашено":cigaretteStage==CigaretteStage.Held?
        "У дворі: спрямуй воду на цигарку в руці":"Загаси недопалок на землі";
}
