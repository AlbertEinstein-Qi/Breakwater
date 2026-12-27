using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class RaidGame : MonoBehaviour
{
    public static RaidGame I;
    public NavMeshData navigation;
    NavMeshDataInstance nav;
    public enum Mode { Brief, Live, Pause, Upgrade, Won, Lost }
    public Mode mode;
    public bool Playing => mode==Mode.Live;
    public RaidPlayer player;
    public RaidEnemy prefab;
    public Transform[] spawn, relay, supply;
    public Transform exit;
    public Material amber,blue;
    public List<RaidEnemy> enemies=new List<RaidEnemy>();
    public int difficulty=1,wave,kills,score,hits,shots,stage;
    public float Threat => difficulty==0?.65f:difficulty==1?1:1.45f;
    public bool endless;
    public float clock,sensitivity,volume;
    public string notice;
    public float noticeUntil;
    public Vector3 Goal => stage>=3?exit.position:relay[stage].position;
    public bool engaged;
    public float upload;
    public bool InRange => Vector3.Distance(player.transform.position,Goal)<3 && !Physics.Linecast(player.transform.position+Vector3.up,Goal+Vector3.up,1<<8);
    public string Record => "Outpost.Record."+endless+"."+difficulty;
    public int best;
    public struct FloatText { public Vector3 pos; public string value; public float start; public bool crit; }
    public FloatText[] numbers=new FloatText[24];
    int textIndex;
    float[] cooldown;
    float nextAlert;
    int lastSpawn=-1;
    AudioSource speaker;
    readonly Dictionary<int,AudioClip> sounds=new Dictionary<int,AudioClip>();
    readonly List<Transform> drops=new List<Transform>();
    public IReadOnlyList<Transform> Drops => drops;
    static bool retry,previousEndless;
    static int previousDifficulty;

    RaidHUD interfaceView;
    TextMesh[] signs;
    void LateUpdate()
    {
        var cameraPosition=player.view.transform.position;
        foreach(var sign in signs)
        {
            var t=sign.transform;
            Vector3 front=t.position-t.forward*.12f;
            bool show=Vector3.Dot(t.forward,t.position-cameraPosition)>0 &&
                !Physics.Linecast(cameraPosition,front,1<<8);
            if(show!=sign.gameObject.activeSelf)sign.gameObject.SetActive(show);
        }
    }
    void Awake()
    {
        interfaceView=GetComponent<RaidHUD>();
        signs=FindObjectsOfType<TextMesh>();I=this;nav=NavMesh.AddNavMeshData(navigation);
        Application.targetFrameRate=120;
        sensitivity=PlayerPrefs.GetFloat("Raid.Sensitivity",2.1f);
        AudioListener.volume=volume=PlayerPrefs.GetFloat("Raid.Volume",.68f);
        difficulty=PlayerPrefs.GetInt("Raid.Difficulty",1);
        speaker=gameObject.AddComponent<AudioSource>();
        cooldown=new float[supply.Length];
        foreach(var s in supply)Crate(s);
        for(int i=0;i<relay.Length;i++) Beacon(relay[i],i);
        Beacon(exit,3);
        Switch(Mode.Brief);
        if(retry){retry=false;difficulty=previousDifficulty;Begin(previousEndless);}
    }

    void Start()
    {
        #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-raidPreview")>=0)
            StartCoroutine(Preview());
        #endif
        if(mode==Mode.Brief)
            player.view.transform.SetPositionAndRotation(new Vector3(-18,15,-31),Quaternion.Euler(19,29,0));
    }
    #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    System.Collections.IEnumerator Preview()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(1);
        ScreenCapture.CaptureScreenshot("Menu.png");
        yield return new WaitForSecondsRealtime(.5f);
        Begin(false);
        yield return new WaitForSecondsRealtime(1);
        ScreenCapture.CaptureScreenshot("Mission.png");
        yield return new WaitForSecondsRealtime(.6f);
        Debug.Log("Standalone preview: "+mode+" enemies="+enemies.Count);
        Application.Quit();
    }
    #endif
    void OnDestroy(){if(nav.valid)nav.Remove();if(I==this){Time.timeScale=1;AudioListener.pause=false;I=null;}}
    public void SavePrefs()
    {
        PlayerPrefs.SetFloat("Raid.Sensitivity",sensitivity);
        PlayerPrefs.SetFloat("Raid.Volume",volume);
        PlayerPrefs.SetInt("Raid.Difficulty",difficulty);
        PlayerPrefs.Save();
    }

    public void Switch(Mode next)
    {
        mode=next;
        Time.timeScale=Playing?1:0;
        AudioListener.pause=!Playing;
        Cursor.visible=!Playing;
        Cursor.lockState=Playing?CursorLockMode.Locked:CursorLockMode.None;
    }

    public void Begin(bool survival)
    {
        if(mode!=Mode.Brief)return;
        endless=survival;
        best=PlayerPrefs.GetInt(Record);
        Switch(Mode.Live);
        player.CameraPose(1);
        if(endless) StartWave();
        else
        {
            for(int i=0;i<4;i++) Spawn(i%2,false);
            Notify("前往 01 号中继站   ·   靠近后按 E 启动");
        }
    }

    public void Restart(bool same)
    {
        retry=same;previousEndless=endless;previousDifficulty=difficulty;
        Time.timeScale=1;AudioListener.pause=false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void Finish(bool victory)
    {
        if(!Playing)return;
        if(victory)score+=1500+Mathf.Max(0,900-(int)clock);
        best=Mathf.Max(score,best);
        PlayerPrefs.SetInt(Record,best);SavePrefs();
        Switch(victory?Mode.Won:Mode.Lost);
    }

    public void Sound(int hz,float duration,float volume=.19f)
    {
        if(!sounds.TryGetValue(hz,out var clip))
        {
            int n=(int)(duration*22050);
            clip=AudioClip.Create("Signal "+hz,n,1,22050,false);
            float[] data=new float[n];
            for(int i=0;i<n;i++)
            {
                float t=(float)i/n;
                data[i]=Mathf.Sin(6.283185f*hz*i/22050*(1-.24f*t))*(1-t)*(1-t);
            }
            clip.SetData(data,0);sounds.Add(hz,clip);
        }
        speaker.PlayOneShot(clip,volume);
    }
    public void Notify(string s){notice=s;noticeUntil=Time.time+3.3f;}
    public void Number(Vector3 pos,int damage,bool crit)
    {
        numbers[textIndex++%numbers.Length]=new FloatText{pos=pos,value=damage.ToString(),crit=crit,start=Time.time};
    }

    public void Killed(RaidEnemy e)
    {
        if(!enemies.Remove(e))return;
        kills++;score+=e.kind==3?1000:100+e.kind*35;
        if(kills%3==0 || e.kind==3)
        {
            var t=new GameObject("Field cache").transform;t.position=e.transform.position;
            Crate(t);drops.Add(t);
        }
        Sound(620,.09f);
    }

    void Spawn(int type,bool alerted)
    {
        int selected=0;
        float bestValue=float.MaxValue;
        for(int i=0;i<spawn.Length;i++)
        {
            float d=Vector3.Distance(player.transform.position,spawn[i].position);
            float value=Mathf.Abs(d-(alerted?20:28))+Random.value*14+(d<10?100:0)+(lastSpawn==i?100:0);
            foreach(var enemy in enemies)
                if(Vector3.Distance(enemy.transform.position,spawn[i].position)<3)value+=18;
            if(value<bestValue){bestValue=value;selected=i;}
        }
        lastSpawn=selected;
        var p=spawn[selected].position;
        if(NavMesh.SamplePosition(p+Random.insideUnitSphere*1.6f,out var hit,4,NavMesh.AllAreas))p=hit.position;
        var e=Instantiate(prefab,p,Quaternion.identity);
        enemies.Add(e);e.gameObject.SetActive(true);
        e.Init(player,type,wave);
        if(alerted)e.Alert(player.transform.position);
    }

    public void StartWave()
    {
        engaged=true;wave++;
        int count=Mathf.Min(22,3+wave*2+difficulty);
        for(int i=0;i<count;i++)Spawn(i%5==4?2:i%3==2?1:0,true);
        if(wave%3==0)Spawn(3,true);
        foreach(var e in enemies)e.Alert(player.transform.position);
        Notify(wave%3==0?"警告   /   巢母已进入战区":"警告   /   异形正在接近");
        Sound(340,.54f);
    }

    public void Interact()
    {
        if(!Playing || !InRange || engaged || endless)return;
        if(stage==3)Finish(true);
        else StartWave();
    }

    public void Choose(int index)
    {
        if(mode!=Mode.Upgrade)return;
        if(index==0)player.damage*=1.27f;
        if(index==1){player.maxHp+=35;player.hp=player.maxHp;}
        if(index==2){player.Expand();player.reloadLength*=.8f;}
        player.rounds=player.capacity;
        player.Restock();
        player.hp=Mathf.Min(player.hp+25,player.maxHp);
        Switch(Mode.Live);
        if(endless)StartWave();
        else Notify(stage==3?"通道已开启   /   前往北侧撤离":"中继站上线   /   前往下一处目标");
    }

    public void Rescue()
    {
        player.motor.enabled=false;
        player.transform.position=new Vector3(0,.2f,-32);
        player.motor.enabled=true;
    }

    void Update()
    {
        if(interfaceView && interfaceView.ShowingDialog)
        {
            if(Input.GetKeyDown(KeyCode.Escape))interfaceView.CloseDialog();
            return;
        }
        if(!Application.isFocused && Playing && !Application.isBatchMode && !Application.runInBackground) { Switch(Mode.Pause);return; }
        if(mode==Mode.Brief)
        {
            float t=Time.unscaledTime*.13f;
            player.view.transform.SetPositionAndRotation(new Vector3(-18+Mathf.Sin(t)*3,15,-31),Quaternion.Euler(19,29-Mathf.Sin(t)*4,0));
            if(Input.GetKeyDown(KeyCode.Return))Begin(false);
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(Playing) Switch(Mode.Pause);
            else if(mode==Mode.Pause){SavePrefs();Switch(Mode.Live);}
            return;
        }
        if(!Playing)return;
        clock+=Time.deltaTime;
        if(Input.GetKeyDown(KeyCode.E)) Interact();
        if(engaged)
        {
            if(!endless && InRange)upload=Mathf.Min(1,upload+Time.deltaTime/6);
            if(Time.time>=nextAlert)
            {
                nextAlert=Time.time+2;
                foreach(var e in enemies)e.Alert(player.transform.position);
            }
            if(enemies.Count==0 && (endless || upload>=1))
            {
                score+=500;
                engaged=false;upload=0;
                if(!endless)stage++;
                Switch(Mode.Upgrade);
            }
        }
        for(int i=0;i<supply.Length;i++)
        {
            var s=supply[i];
            if(Time.time<cooldown[i])continue;
            if(!s.gameObject.activeSelf)s.gameObject.SetActive(true);
            if(Near(s))
            {
                player.Supply();cooldown[i]=Time.time+55;s.gameObject.SetActive(false);
            }
        }
        for(int i=drops.Count-1;i>=0;i--)
        {
            if(!Near(drops[i]))continue;
            player.Supply();Destroy(drops[i].gameObject);drops.RemoveAt(i);
        }
    }

    bool Near(Transform t) => Vector3.Distance(t.position,player.transform.position)<1.7f &&
        !Physics.Linecast(t.position+Vector3.up,player.transform.position+Vector3.up,1<<8);
    void Part(Transform root,Vector3 local,Vector3 size,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.GetComponent<Collider>().enabled=false;
        g.transform.SetParent(root,false);g.transform.localPosition=local;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=m;
    }
    void Crate(Transform t)
    {
        Part(t,new Vector3(0,.23f,0),new Vector3(.68f,.43f,.49f),blue);
        Part(t,new Vector3(0,.48f,0),new Vector3(.72f,.05f,.53f),amber);
        Part(t,new Vector3(0,.76f,0),new Vector3(.12f,.4f,.12f),blue);
        Part(t,new Vector3(0,.76f,0),new Vector3(.4f,.12f,.12f),blue);
    }
    void Beacon(Transform t,int n)
    {
        for(int j=0;j<24;j++)
        {
            var q=Quaternion.Euler(0,j*15,0);
            Part(t,q*Vector3.forward*2.7f+Vector3.up*.035f,new Vector3(.56f,.04f,.09f),n==3?blue:amber);
            t.GetChild(t.childCount-1).localRotation=q;
        }
    }
}


