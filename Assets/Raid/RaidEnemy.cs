using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class RaidEnemy : MonoBehaviour
{
    public float hp, maxHp;
    public int kind;
    public Animator rig;
    public SkinnedMeshRenderer skin;
    public Transform eyes;
    public GameObject[] variants;
    public ParticleSystem sparks;
    public LineRenderer ring;
    public Transform spit;
    public Material[] shells, cores;
    public AudioSource voice;
    public CapsuleCollider torso;
    public SphereCollider skull;
    public Vector3 Head => eyes.position;
    public bool Weak(Vector3 point) => point.y >= Head.y - .11f * size;

    enum Mode { Patrol, Hunt, Windup, Recover, Dead }
    Mode mode;
    RaidPlayer hero;
    NavMeshAgent agent;
    static readonly float[] Sizes = { .79f, .93f, 1.10f, 1.42f };
    static readonly float[] Health = { 68, 89, 195, 1120 };
    static readonly float[] Pace = { 4.3f, 3.4f, 2.95f, 3.6f };
    static readonly int Wall = 1 << 8;
    static readonly AudioClip[] sounds = new AudioClip[4];
    float size, memory, refresh, strike, ready, wake, flash, aggro, nextFlinch, growl;
    bool ranged, enraged;
    Vector3 destination, home, aim;
    MaterialPropertyBlock pulse;
    readonly Transform[] globes = new Transform[9];
    readonly Vector3[] velocity = new Vector3[9];
    readonly float[] expire = new float[9];

    public void Init(RaidPlayer player, int kind, int wave)
    {
        hero = player;
        this.kind = kind;
        size = Sizes[kind];
        maxHp = hp = Health[kind] * (1 + Mathf.Clamp(wave - 1, 0, 6) * .05f);
        rig.transform.localScale *= size;
        torso.radius = .5f * size;
        torso.height = 1.43f * size;
        torso.center = Vector3.up * (.72f * size);
        if (kind > 0) variants[kind - 1].SetActive(true);
        var slots = skin.sharedMaterials;
        for(int i=0;i<slots.Length;i++) slots[i] = i == 2 ? cores[kind] : shells[kind];
        skin.sharedMaterials = slots;
        pulse = new MaterialPropertyBlock();
        ring.sharedMaterial = cores[kind];
        spit.GetComponent<Renderer>().sharedMaterial = cores[kind];
        agent = GetComponent<NavMeshAgent>();
        agent.radius = Mathf.Min(.5f, .48f*size);
        agent.avoidancePriority = kind == 3 ? 15 : Random.Range(25,75);
        if (NavMesh.SamplePosition(transform.position,out var nav,6,NavMesh.AllAreas))
            agent.Warp(nav.position);
        home = destination = transform.position;
        wake = Time.time + Random.Range(.25f,1);
        aggro = Time.time + (wave > 1 || kind == 3 ? 0 : Random.Range(7f,14f));
        ready = Time.time + .7f;
        rig.Play("Walk",0,Random.value);
        if(kind==3) Cry(0);
    }

    public void Alert(Vector3 point)
    {
        if(hp<=0)return;
        destination=point;
        if(memory<Time.time) refresh=0;
        memory=Time.time+9;
    }

    public void Hit(float damage, Vector3 point)
    {
        if(hp<=0)return;
        hp=Mathf.Max(0,hp-damage);
        Burst(point, hp==0?32:9);
        flash=Time.time+.09f;
        Pulse(new Color(2.5f,.44f,.17f));
        if(hp==0)
        {
            mode=Mode.Dead;
            torso.enabled=false;
            skull.enabled=false;
            agent.enabled=false;
            rig.speed=1.35f;
            rig.CrossFadeInFixedTime("Dead",.05f,0,0);
            ring.enabled=false;
            Cry(3);
            RaidGame.I.Killed(this);
            Destroy(gameObject,4);
            return;
        }
        Alert(hero.transform.position);
        if (kind==3 && hp < maxHp*.5f && !enraged)
        {
            enraged=true;
            Cry(0);
        }
        if(Time.time>=nextFlinch && mode!=Mode.Windup)
        {
            Cry(1);
            if(kind<2) rig.CrossFadeInFixedTime("Hit",.045f,0,0);
            nextFlinch=Time.time+.72f;
        }
    }

    void Pulse(Color emission)
    {
        pulse.SetColor("_EmissionColor",emission);
        skin.SetPropertyBlock(pulse,0);
    }

    void Update()
    {
        if (!hero || Time.timeScale==0)return;
        float now=Time.time;
        if(flash>0 && now>=flash){skin.SetPropertyBlock(null,0);flash=0;}
        AdvanceShots();
        if(mode==Mode.Dead || now<wake || !agent.isOnNavMesh)return;
        var target=hero.transform.position+Vector3.up*.94f;
        Vector3 delta=target-Head;
        float d=delta.magnitude;
        bool clear=!Physics.Linecast(Head,target,Wall,QueryTriggerInteraction.Ignore);
        if(mode==Mode.Windup)
        {
            float left=Mathf.Max(0,strike-now);
            Pulse(new Color(2,.23f,.04f)*(1-left));
            ring.widthMultiplier=.035f+Mathf.PingPong(now*1.3f,.075f);
            if(now<strike)return;
            ring.enabled=false;
            skin.SetPropertyBlock(null,0);
            if(ranged)
            {
                Launch(0);
                if(kind==3){Launch(-12);Launch(12);}
            }
            else if(d < 1.4f+size && clear && Vector3.Dot(transform.forward,delta.normalized)>-.2f)
                hero.Hurt(kind==3 ? 22 : kind==2 ? 15 : 9,transform.position);
            Cry(2);
            mode=Mode.Recover;
            ready=now+(enraged?.85f:ranged?1.55f:1.05f);
            wake=now+.32f;
            return;
        }
        bool seen=clear && d<32 && (d<7 || Vector3.Dot(transform.forward,delta.normalized)>.26f);
        // The horde periodically receives the player's last known position.
        if (seen || now >= aggro)
        {
            if(memory < now && now>=growl){Cry(0);growl=now+8;}
            Alert(hero.transform.position);
            if(now>=aggro) aggro=now+5;
        }
        mode=now<memory?Mode.Hunt:Mode.Patrol;
        ranged=(kind==1 || kind==3) && d>2.2f;
        bool canStrike=clear && d < (ranged? (kind==3?23:18):.91f+size);
        if(canStrike && mode==Mode.Hunt)
        {
            agent.isStopped=true;
            delta.y=0;
            if(delta.sqrMagnitude>.001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),600*Time.deltaTime);
            if(now<ready && nextFlinch<=now && !rig.IsInTransition(0) && rig.GetCurrentAnimatorStateInfo(0).IsName("Attack"))
            {
                rig.speed=.25f;
                rig.CrossFadeInFixedTime("Walk",.12f);
            }
            if(now>=ready && Vector3.Angle(transform.forward,delta)<15)
            {
                mode=Mode.Windup;
                aim=target;
                float wind=enraged?.37f:ranged?.65f:.48f;
                strike=now+wind;
                rig.speed=.54f/wind;
                rig.CrossFadeInFixedTime("Attack",.08f,0,0);
                ring.enabled=true;
                Cry(0);
            }
            return;
        }
        agent.isStopped=false;
        agent.speed=mode==Mode.Hunt?Pace[kind]*(enraged?1.45f:1):1.7f;
        if(now>=refresh)
        {
            if(mode==Mode.Patrol)
            {
                var offset=Random.insideUnitCircle*9;
                destination=home+new Vector3(offset.x,0,offset.y);
            }
            if(NavMesh.SamplePosition(destination,out var hit,3,NavMesh.AllAreas))
                agent.SetDestination(hit.position);
            refresh=now+(mode==Mode.Hunt?.35f:3.5f);
        }
        rig.speed=Mathf.Clamp(agent.velocity.magnitude/(2.4f*size),.5f,2);
        if(now>nextFlinch-.51f && !rig.IsInTransition(0) && !rig.GetCurrentAnimatorStateInfo(0).IsName("Walk"))
            rig.CrossFadeInFixedTime("Walk",.1f);
    }

    void OnDestroy()
    {
        foreach(var projectile in globes)if(projectile)Destroy(projectile.gameObject);
    }

    void Launch(float angle)
    {
        for(int i=0;i<globes.Length;i++)
        {
            if(expire[i]>0)continue;
            if(!globes[i])globes[i]=Instantiate(spit);
            globes[i].gameObject.SetActive(true);
            globes[i].position=Head;
            velocity[i]=Quaternion.Euler(0,angle,0)*(aim-Head).normalized*(enraged?21:15);
            expire[i]=Time.time+2.3f;
            return;
        }
    }
    void AdvanceShots()
    {
        for(int i=0;i<globes.Length;i++)
        {
            if(expire[i]<=0)continue;
            Vector3 step=velocity[i]*Time.deltaTime;
            var projectile=globes[i];
            bool hit=Physics.SphereCast(projectile.position,.145f,velocity[i].normalized,out var h,
                step.magnitude,Wall | 1<<9, QueryTriggerInteraction.Ignore);
            if(hit || Time.time>expire[i])
            {
                if(hit)
                {
                    if(h.collider.gameObject.layer==9)hero.Hurt(kind==3?13:8,transform.position);
                    Burst(h.point,12);
                }
                projectile.gameObject.SetActive(false);
                expire[i]=0;
            }
            else projectile.position+=step;
        }
    }
    void Burst(Vector3 point,int count)
    {
        var emission=new ParticleSystem.EmitParams {position=point,startColor=cores[kind].color};
        sparks.Emit(emission,count);
    }

    void Cry(int index)
    {
        if(!sounds[index])
        {
            // Generate four short textured calls once, shared by all instances.
            const int rate=22050;
            int n=(int)(rate*(index==3?.9f:index==0?.51f:.2f));
            float[] samples=new float[n];
            float phase=0,noise=0;
            var rng=new System.Random(453+index);
            for(int j=0;j<n;j++)
            {
                float t=(float)j/n;
                float f=(index==2?270:index==1?470:118)*(1.2f-t*.79f);
                phase+=6.283f*f/rate;
                noise=Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.29f);
                float rasp=Mathf.Sin(phase+1.7f*Mathf.Sin(phase*1.56f));
                samples[j]=(.33f*rasp+.72f*noise)*Mathf.Min(t*30,1)*(1-t);
            }
            sounds[index]=AudioClip.Create("Hive call "+index,n,1,rate,false);
            sounds[index].SetData(samples,0);
        }
        voice.pitch=Random.Range(.9f,1.1f)/size;
        voice.PlayOneShot(sounds[index],index==0?.42f:.7f);
    }
}


