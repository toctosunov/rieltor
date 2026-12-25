using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SunnyRadio : MonoBehaviour
{
    const string Key = "settings.musicVolume";
    static SunnyRadio radio;
    public static float Volume { get; private set; } = .56f;
    AudioSource source;
    bool inside;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Key,.56f));
        SceneManager.sceneLoaded -= Enter;
        SceneManager.sceneLoaded += Enter;
    }

    static void Enter(Scene scene, LoadSceneMode mode)
    {
        if (scene.name!="MainMenu" && scene.name!="Shop" && scene.name!="House") return;
        if (!radio)
        {
            radio=new GameObject("Sunny Keys").AddComponent<SunnyRadio>();
            DontDestroyOnLoad(radio.gameObject);
            var player=radio.source=radio.gameObject.AddComponent<AudioSource>();
            player.playOnAwake=false;
            player.clip=Resources.Load<AudioClip>("Music/SunnyKeys");
            player.ignoreListenerPause=true;
            player.spatialBlend=0;
            player.volume=0;
            player.loop=true;
            if(player.clip) player.Play();
        }
        radio.inside=scene.name=="House";
        foreach(var root in scene.GetRootGameObjects())
        {
            var canvas=root.GetComponent<Canvas>();
            if (!canvas || !canvas.isRootCanvas || canvas.name!="Canvas") continue;
            var shop=scene.name=="Shop"?FindFirstObjectByType<HouseSelectionMenu>():null;
            HomeUI.Build(canvas,shop);
            break;
        }
        if(radio.inside && GameAudio.Instance) GameAudio.Instance.ambientVolume=.09f;
    }

    public static void SetVolume(float amount)
    {
        Volume=Mathf.Clamp01(amount);
        PlayerPrefs.SetFloat(Key,Volume);
    }

    void Update()
    {
        float gain=AudioListener.pause?.23f:inside?.29f:.55f;
        source.volume=Mathf.MoveTowards(source.volume,Volume*gain,Time.unscaledDeltaTime*.55f);
    }
}
