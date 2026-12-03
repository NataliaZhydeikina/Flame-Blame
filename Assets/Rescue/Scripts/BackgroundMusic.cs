using UnityEngine;

public sealed class BackgroundMusic : MonoBehaviour
{
    static BackgroundMusic instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CreateBeforeSceneLoad()
    {
        if(instance)return;
        new GameObject("Background Music").AddComponent<BackgroundMusic>();
    }

    void Awake()
    {
        if(instance && instance!=this)
        {
            Destroy(gameObject);
            return;
        }
        instance=this;
        DontDestroyOnLoad(gameObject);

        var clip=Resources.Load<AudioClip>("Audio/02_quiet_library_loop");
        if(!clip)
        {
            Debug.LogWarning("Background music clip was not found in Resources/Audio.");
            return;
        }

        var source=gameObject.AddComponent<AudioSource>();
        source.clip=clip;
        source.loop=true;
        source.playOnAwake=false;
        source.spatialBlend=0;
        source.volume=.16f;
        source.dopplerLevel=0;
        source.Play();
    }
}
