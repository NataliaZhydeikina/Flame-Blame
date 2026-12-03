using UnityEngine;
using UnityEngine.InputSystem;

public sealed class HoseMission : MonoBehaviour
{
    public Camera view;
    public CharacterController player;
    public BoxCollider couch, fireTarget;
    public Transform nozzleTip;
    public Material waterMaterial, flameMaterial;

    [SerializeField] AudioClip waterClip, crackleClip, hissClip;
    AudioSource waterAudio, crackleAudio, hissAudio;

    const float Range = 13f;
    const float ExtinguishTime = 3f;
    float heat = 1f, pitch, verticalSpeed;
    Vector3 spawn;
    Quaternion facing;
    ParticleSystem fire, smoke, embers, splash;
    Light fireLight;
    LineRenderer stream;
    bool aiming;
    RescueObjectives objectives;
    public float Heat => heat;

    void Awake()
    {
        objectives = GetComponent<RescueObjectives>();
        spawn = player.transform.position;
        facing = player.transform.rotation;
        stream = nozzleTip.gameObject.AddComponent<LineRenderer>();
        stream.sharedMaterial = waterMaterial;
        stream.startWidth = .047f;
        stream.endWidth = .095f;
        stream.positionCount = 2;
        stream.enabled = false;

        fire = MakeParticles("Полум’я", flameMaterial, .65f, .85f, .32f);
        fire.transform.position = fireTarget.bounds.center - Vector3.up * .28f;
        var shape = fire.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(fireTarget.bounds.size.x * .78f, .08f, fireTarget.bounds.size.z * .72f);
        var colors = fire.colorOverLifetime;
        colors.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.yellow, 0), new GradientColorKey(new Color(1,.24f,.015f), .52f), new GradientColorKey(Color.red, 1) },
            new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(0,1) });
        colors.color = gradient;
        var sizes=fire.sizeOverLifetime;
        sizes.enabled=true;
        sizes.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));

        smoke = MakeParticles("Дим від дивана", flameMaterial, 2.1f, .28f, .42f);
        smoke.transform.position = fireTarget.bounds.center + Vector3.up * .04f;
        smoke.transform.localScale = new Vector3(fireTarget.bounds.size.x * .64f, 1, fireTarget.bounds.size.z * .64f);
        var smokeMain = smoke.main;
        smokeMain.startColor = new Color(.24f,.23f,.22f,.38f);
        smokeMain.gravityModifier = -.045f;
        var smokeShape = smoke.shape;
        smokeShape.shapeType = ParticleSystemShapeType.Box;
        smokeShape.scale = new Vector3(1,.12f,1);
        var smokeEmission = smoke.emission;
        smokeEmission.rateOverTime = 20;
        var smokeFade = smoke.colorOverLifetime;
        smokeFade.enabled = true;
        var smokeGradient = new Gradient();
        smokeGradient.SetKeys(
            new[] { new GradientColorKey(new Color(.3f,.29f,.28f),0), new GradientColorKey(new Color(.2f,.2f,.2f),1) },
            new[] { new GradientAlphaKey(.35f,0), new GradientAlphaKey(.22f,.28f), new GradientAlphaKey(0,1) });
        smokeFade.color = smokeGradient;
        var smokeSize = smoke.sizeOverLifetime;
        smokeSize.enabled = true;
        smokeSize.size = new ParticleSystem.MinMaxCurve(.5f, AnimationCurve.EaseInOut(0,.55f,1,1.7f));

        embers = MakeParticles("Летючі жаринки", flameMaterial, .8f, 1.25f, .055f);
        embers.transform.position = fireTarget.bounds.center + Vector3.up * .12f;
        embers.transform.localScale = new Vector3(fireTarget.bounds.size.x * .6f,1,fireTarget.bounds.size.z * .6f);
        var emberMain = embers.main;
        emberMain.startColor = new Color(1,.38f,.045f,1);
        emberMain.gravityModifier = .42f;
        var emberShape = embers.shape;
        emberShape.shapeType = ParticleSystemShapeType.Cone;
        emberShape.angle = 13;
        emberShape.radius = .18f;
        var emberEmission = embers.emission;
        emberEmission.rateOverTime = 7;

        var lightObject = new GameObject("Мерехтіння вогню");
        lightObject.transform.SetParent(transform,false);
        lightObject.transform.position = fireTarget.bounds.center + Vector3.up * .3f;
        fireLight = lightObject.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1,.36f,.075f);
        fireLight.range = 4.5f;
        fireLight.intensity = 2.4f;
        fireLight.shadows = LightShadows.None;

        smoke.Play();
        embers.Play();
        splash = MakeParticles("Бризки", waterMaterial, .22f, 1.6f, .045f);
        var cone = splash.shape;
        cone.angle = 48;
        cone.radius = .035f;
        waterAudio = MakeAudio(nozzleTip, waterClip, true, .46f);
        crackleAudio = MakeAudio(couch.transform, crackleClip, true, .65f);
        hissAudio = MakeAudio(couch.transform, hissClip, false, .8f);
        fire.Play();
        UpdateFire();
    }

    static AudioSource MakeAudio(Transform emitter, AudioClip clip, bool loop, float volume)
    {
        var source = emitter.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = clip;
        source.loop = loop;
        source.volume = volume;
        source.spatialBlend = 1;
        source.minDistance = 3;
        source.maxDistance = 18;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0;
        return source;
    }

    static void SetLoop(AudioSource source, bool shouldPlay)
    {
        if (!source || !source.clip || source.isPlaying == shouldPlay) return;
        if (shouldPlay) source.Play();
        else source.Stop();
    }

    void OnEnable()
    {
        SetLoop(crackleAudio, heat > 0);
    }

    ParticleSystem MakeParticles(string label,Material material,float life,float speed,float size)
    {
        var obj = new GameObject(label);
        obj.transform.SetParent(transform,false);
        obj.transform.rotation = Quaternion.LookRotation(Vector3.up,Vector3.forward);
        var ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake=false;
        main.startLifetime=life;
        main.startSpeed=speed;
        main.startSize=size;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        obj.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;
        return ps;
    }

    void UpdateFire()
    {
        var emission = fire.emission;
        emission.rateOverTime=80*heat;
        var smokeEmission = smoke.emission;
        smokeEmission.rateOverTime = 20f * heat;
        var emberEmission = embers.emission;
        emberEmission.rateOverTime = 7f * heat;
        crackleAudio.volume = .65f * heat;
        SetLoop(crackleAudio, heat > 0);
        fireTarget.enabled=heat>0;
        if (heat > 0)
        {
            if (!fire.isPlaying) fire.Play();
            if (!smoke.isPlaying) smoke.Play();
            if (!embers.isPlaying) embers.Play();
        }
        else
        {
            fire.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            embers.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            fireLight.intensity = 0;
        }
    }

    public void Spray(Vector3 origin, Vector3 direction, float seconds)
    {
        if ((heat <= 0 && (!objectives || objectives.CigaretteOut)) || (objectives && objectives.HandsBusy)) return;
        SetLoop(waterAudio, true);
        Vector3 end=origin+direction*Range;
        if(Physics.Raycast(origin,direction,out var hit,Range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
        {
            if (objectives) objectives.WaterHit(hit.collider, seconds);
            end=hit.point;
            splash.transform.SetPositionAndRotation(hit.point+hit.normal*.015f,Quaternion.LookRotation(hit.normal));
            splash.Emit(2);
            if(heat > 0 && (hit.collider==couch || hit.collider==fireTarget))
            {
                heat=Mathf.Max(0,heat-seconds/ExtinguishTime);
                UpdateFire();
                if (heat == 0)
                {
                    SetLoop(waterAudio, false);
                    if (hissAudio.clip) hissAudio.Play();
                }
            }
        }
        stream.enabled=true;
        stream.SetPosition(0,nozzleTip.position);
        stream.SetPosition(1,end);
    }

    void Update()
    {
        var mouse=Mouse.current;
        var keys=Keyboard.current;
        if(keys==null || mouse==null)
        {
            SetLoop(waterAudio, false);
            stream.enabled=false;
            return;
        }
        if(keys.rKey.wasPressedThisFrame)
        {
            if (objectives)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("RescueMission");
                return;
            }
            player.enabled=false;
            player.transform.SetPositionAndRotation(spawn,facing);
            player.enabled=true;
            verticalSpeed=pitch=0;
            view.transform.localRotation=Quaternion.identity;
            hissAudio.Stop();
            SetLoop(waterAudio, false);
            heat=1;
            fire.Play();
            UpdateFire();
        }
        if(mouse.leftButton.wasPressedThisFrame) Capture(true);
        if(keys.escapeKey.wasPressedThisFrame) Capture(false);
        stream.enabled=false;
        fireLight.intensity = heat * (2.05f + Mathf.PerlinNoise(Time.time * 8f, .37f) * .75f);
        if(!aiming) return;
        var delta=mouse.delta.ReadValue()*.11f;
        player.transform.Rotate(0,delta.x,0);
        pitch=Mathf.Clamp(pitch-delta.y,-75,75);
        view.transform.localRotation=Quaternion.Euler(pitch,0,0);
        if (objectives && keys.eKey.wasPressedThisFrame) objectives.Interact();
        if (objectives && objectives.OnLadder)
        {
            int direction=(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0);
            objectives.Climb(direction*1.65f*Time.deltaTime);
            verticalSpeed=0;
            SetLoop(waterAudio,false);
            return;
        }
        var movement=player.transform.right*((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0))+
                     player.transform.forward*((keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        verticalSpeed=player.isGrounded?-2:verticalSpeed-12*Time.deltaTime;
        player.Move((movement.normalized*3.4f+Vector3.up*verticalSpeed)*Time.deltaTime);
        if(player.transform.position.y < -3)
        {
            player.enabled=false;
            player.transform.position=spawn;
            player.enabled=true;
            verticalSpeed=0;
        }
        if(mouse.leftButton.isPressed && (heat>0 || (objectives && !objectives.CigaretteOut)) && (!objectives || !objectives.HandsBusy)) Spray(view.transform.position,view.transform.forward,Time.deltaTime);
        else SetLoop(waterAudio, false);
    }

    void Capture(bool value)
    {
        aiming=value;
        if (!value) SetLoop(waterAudio, false);
        Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!value;
    }
    void OnDisable()
    {
        Capture(false);
        SetLoop(crackleAudio, false);
        if (hissAudio) hissAudio.Stop();
    }
    void OnApplicationFocus(bool focus) { if(!focus) Capture(false); }

    void ReturnToMenu() => UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");

    void OnGUI()
    {
        GUI.Box(new Rect(12,12,370,65), heat<=0?"Диван загашено!  •  R — повторити":"Загаси диван  •  Полум’я "+Mathf.CeilToInt(heat*100)+"%");
        GUI.Label(new Rect(22,44,350,24),aiming?"WASD — рух   |   ЛКМ — вода   |   Esc — курсор":"Клацни у вікні гри, щоб узяти шланг");
        if (objectives)
        {
            GUI.Box(new Rect(12,82,370,69),heat<=0 && objectives.CatSafe && objectives.CigaretteOut ? "Виклик завершено!" : "Рятувальні завдання");
            GUI.Label(new Rect(22,105,355,22),objectives.CatHint());
            GUI.Label(new Rect(22,128,355,22),objectives.SmokerHint);
        }
        if (!aiming && GUI.Button(new Rect(12,objectives ? 157 : 83,160,34),"Головне меню"))
            ReturnToMenu();
        GUI.Label(new Rect(Screen.width*.5f-4,Screen.height*.5f-11,20,22),"+");
    }
}
