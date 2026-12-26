using UnityEngine;
using System.Collections.Generic;

public class RaidPlayer : MonoBehaviour
{
    public Camera view;
    public Animator body;
    public RaidGun gun;
    public CharacterController motor;
    public float hp=100,maxHp=100,stamina=100, damage=29;
    public int rounds=30,reserve=150,capacity=30,meds=2,grenades=3;
    public bool aiming, crouched, sprinting, burst;
    public float yaw,pitch=9,hitTime=-10,hurtTime=-10,direction,spread;
    public bool critical;
    public float ReloadProgress => reloadEnd>0?Mathf.Clamp01(1-(reloadEnd-Time.time)/reloadLength):-1;
    public float reloadLength=1.65f;
    public Vector3 Target {get; private set;}
    float kick,vertical,shotTime,reloadEnd,zoom,rollEnd,rollReady,healReady,bombReady;
    float side=1,shoulder=1;
    int queue;
    Vector3 dodge;
    const int Solid=1<<8, Targets=Solid|(1<<10);
    RaidGame Game => RaidGame.I;

    public void Hurt(float amount, Vector3 source)
    {
        if(!Game.Playing || Time.time<rollEnd || hp<=0)return;
        hp=Mathf.Max(0,hp-amount*Game.Threat);
        hurtTime=Time.time;
        var v=source-transform.position;
        direction=Mathf.DeltaAngle(yaw, Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg);
        Game.Sound(120,.24f,.32f);
        if(hp<=0) Game.Finish(false);
    }

    public void Heal()
    {
        if(meds==0 || hp>=maxHp || Time.time<healReady)return;
        meds--;hp=Mathf.Min(maxHp,hp+55);healReady=Time.time+1;
        Game.Notify("医疗包  ·  生命恢复");Game.Sound(770,.21f);
    }

    public bool shotgun;
    int storedRounds=7,storedReserve=35,storedCapacity=7;
    float meleeReady;
    public void Swap(bool alt)
    {
        if(shotgun==alt || reloadEnd>0 || !Game.Playing)return;
        shotgun=alt;
        (rounds,storedRounds)=(storedRounds,rounds);
        (reserve,storedReserve)=(storedReserve,reserve);
        (capacity,storedCapacity)=(storedCapacity,capacity);
        queue=0;burst=false;shotTime=Time.time+.33f;
        gun.Select(shotgun);
    }
    public void Expand()
    {
        capacity+=shotgun?3:12;storedCapacity+=shotgun?12:3;
    }
    public void Restock()
    {
        reserve=Mathf.Min(shotgun?72:300,reserve+(shotgun?15:75));
        storedReserve=Mathf.Min(shotgun?300:72,storedReserve+(shotgun?75:15));
    }
    public void Bash()
    {
        if(Time.time<meleeReady || stamina<12 || reloadEnd>0)return;
        stamina-=12;
        meleeReady=Time.time+.65f;shotTime=Time.time+.33f;
        gun.Bash();Game.Sound(160,.19f,.36f);
        Vector3 center=transform.position+Vector3.up;
        for(int i=Game.enemies.Count-1;i>=0;i--)
        {
            var enemy=Game.enemies[i];var v=enemy.Head-center;
            if(v.magnitude>2.55f || Vector3.Dot(v.normalized,transform.forward)<.22f ||
                Physics.Linecast(center,enemy.Head,Solid)) continue;
            Game.Number(enemy.Head,65,false);enemy.Hit(65,enemy.Head);
        }
    }

    public void Supply()
    {
        Restock();
        grenades=Mathf.Min(6,grenades+1);
        meds=Mathf.Min(4,meds+1);
        Game.Notify("补给已收取   /   双枪弹药     医疗包  +1     榴弹  +1");
        Game.Sound(880,.18f);
    }

    public void Reload()
    {
        if(reloadEnd>0 || rounds==capacity || reserve==0)return;
        queue=0;
        reloadEnd=Time.time+reloadLength;
        gun.Reload();
    }

    public void LookAt(Vector3 point)
    {
        Vector3 d=point-view.transform.position;
        yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        pitch=-Mathf.Asin(d.normalized.y)*Mathf.Rad2Deg;
    }

    void Update()
    {
        if(!Game.Playing)return;
        float dt=Time.deltaTime;
        if(reloadEnd>0 && Time.time>=reloadEnd)
        {
            int count=Mathf.Min(capacity-rounds,reserve);
            reserve-=count;rounds+=count;reloadEnd=0;
        }
        if(Input.GetKeyDown(KeyCode.Alpha1))Swap(false);
        if(Input.GetKeyDown(KeyCode.Alpha2))Swap(true);
        if(Input.mouseScrollDelta.y!=0)Swap(!shotgun);
        if(Input.GetKeyDown(KeyCode.V))Bash();
        if(Input.GetKeyDown(KeyCode.R))Reload();
        if(Input.GetKeyDown(KeyCode.H))Heal();
        if(Input.GetKeyDown(KeyCode.Q))side=-side;
        if(!shotgun && Input.GetKeyDown(KeyCode.B)){burst=!burst;queue=0;Game.Sound(450,.07f);}
        if(Input.GetKeyDown(KeyCode.C))SetCrouch(!crouched);
        if(Input.GetKeyDown(KeyCode.G))Grenade();
        aiming=Input.GetMouseButton(1) && reloadEnd==0 && Time.time>=rollEnd;
        float sense=Game.sensitivity*(aiming?.55f:1);
        yaw+=Input.GetAxisRaw("Mouse X")*sense;
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sense,-58,68);
        var stick=Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1);
        bool fire=Input.GetMouseButton(0);
        sprinting=Input.GetKey(KeyCode.LeftShift) && stick.z>.3f && !aiming && !fire && stamina>1 && !crouched;
        var rot=Quaternion.Euler(0,yaw,0);
        var move=rot*stick;
        if(Input.GetKeyDown(KeyCode.LeftAlt) && stamina>=24 && Time.time>rollReady && motor.isGrounded)
        {
            dodge=stick.sqrMagnitude>.01f?move.normalized:rot*Vector3.forward;
            rollEnd=Time.time+.29f;rollReady=Time.time+1.1f;stamina-=24;
        }
        bool rolling=Time.time<rollEnd;
        stamina=Mathf.Clamp(stamina+dt*(sprinting?-14:19),0,100);
        float speed=sprinting?7.8f:crouched?2.25f:aiming?2.8f:4.65f;
        if(motor.isGrounded)
        {
            vertical=-2;
            if(Input.GetKeyDown(KeyCode.Space) && !crouched && stamina>10){vertical=6.6f;stamina-=10;}
        }
        vertical-=20*dt;
        motor.Move(((rolling?dodge*12:move*speed)+Vector3.up*vertical)*dt);
        if(transform.position.y< -9) {Game.Rescue();vertical=0;}
        transform.rotation=Quaternion.Slerp(transform.rotation,sprinting?Quaternion.LookRotation(move):rot,22*dt);
        body.SetBool("Grounded",motor.isGrounded);
        body.SetBool("Jump",vertical>0);
        body.SetBool("FreeFall",!motor.isGrounded && vertical< -3);
        body.SetFloat("MotionSpeed",1);
        body.SetFloat("Speed",rolling?6:stick.magnitude*speed,.1f,dt);
        motor.height=Mathf.MoveTowards(motor.height,crouched?1.36f:1.85f,dt*3.5f);
        motor.center=Vector3.up*(motor.height*.5f+.005f);
        CameraPose(dt);
        Target=Aim(Vector2.zero);
        gun.Pose(Target,aiming,sprinting||rolling,ReloadProgress);
        spread=(aiming?.14f:1.05f)*(crouched?.55f:1)+stick.magnitude*(aiming?.35f:1.1f)+kick*.55f;
        if(burst && Input.GetMouseButtonDown(0) && queue==0)queue=3;
        if(!rolling && (burst?queue>0:fire) && Time.time>=shotTime && reloadEnd==0)
        {
            if(rounds>0)Shoot(Random.insideUnitCircle*spread);
            else if(reserve>0)Reload();
            else {queue=0;shotTime=Time.time+.2f; Game.Notify("弹药耗尽   /   前往蓝色补给箱");}
        }
    }

    public void SetCrouch(bool value)
    {
        if(!value && Physics.SphereCast(transform.position+Vector3.up*.7f,.31f,Vector3.up,out _,1,Solid))return;
        crouched=value;
    }

    public void CameraPose(float dt)
    {
        zoom=Mathf.MoveTowards(zoom,aiming?1:0,dt*6);
        shoulder=Mathf.MoveTowards(shoulder,side,dt*8);
        kick=Mathf.MoveTowards(kick,0,dt*5);
        Quaternion rot=Quaternion.Euler(pitch-kick,yaw,0);
        Vector3 pivot=transform.position+Vector3.up*(motor.height-.27f);
        Vector3 offset=rot*new Vector3(shoulder*Mathf.Lerp(.69f,.56f,zoom),.12f,-Mathf.Lerp(3.45f,1.55f,zoom));
        if(Physics.SphereCast(pivot,.18f,offset.normalized,out var wall,offset.magnitude,Solid))
            offset=offset.normalized*Mathf.Max(.02f,wall.distance-.06f);
        view.transform.SetPositionAndRotation(pivot+offset,rot);
        view.fieldOfView=Mathf.Lerp(sprinting?68:60,39,zoom);
    }

    Vector3 Aim(Vector2 scatter)
    {
        Vector3 f=view.transform.rotation*Quaternion.Euler(scatter.y,scatter.x,0)*Vector3.forward;
        return Physics.Raycast(view.transform.position,f,out var h,160,Targets,QueryTriggerInteraction.Ignore)?
            h.point:view.transform.position+f*160;
    }

    public void Shoot(Vector2 scatter)
    {
        if(rounds<=0 || reloadEnd>0 || !Game.Playing)return;
        rounds--;
        if(burst)queue=Mathf.Max(0,queue-1);
        shotTime=Time.time+(burst?(queue==0?.25f:.07f):.102f);
        if(shotgun)shotTime=Time.time+.72f;
        for(int i=0;i<(shotgun?8:1);i++)
            Trace(scatter+(i==0?Vector2.zero:Random.insideUnitCircle*(aiming?2.6f:4.7f)),i==0);
        kick=Mathf.Min(kick+(shotgun?3:aiming?.34f:.6f),3.4f);
        foreach(var e in Game.enemies)
            if((transform.position-e.transform.position).sqrMagnitude<35*35)e.Alert(transform.position);
    }

    void Trace(Vector2 scatter,bool primary)
    {
        Game.shots++;
        Vector3 end=Aim(scatter);
        Vector3 start=gun.muzzle.position;
        Vector3 root=transform.position+Vector3.up*(motor.height-.58f);
        bool blocked=Physics.Linecast(root,start,out var h,Solid);
        Vector3 d=end-start;
        bool impact=blocked || Physics.Raycast(start,d,out h,d.magnitude+.15f,Targets,QueryTriggerInteraction.Ignore);
        if(impact)
        {
            end=h.point;
            var enemy=h.collider.GetComponentInParent<RaidEnemy>();
            if(enemy && enemy.hp>0)
            {
                critical=enemy.Weak(end);
                float amount=damage*(critical?2:1)*(shotgun?.61f:1);
                enemy.Hit(amount,end); Game.hits++; hitTime=Time.time;
                Game.Number(end,Mathf.RoundToInt(amount),critical);
            }
        }
        if(primary)gun.Fire(end,impact);
    }

    public void Grenade()
    {
        if(grenades==0 || Time.time<bombReady)return;
        grenades--; bombReady=Time.time+.8f;
        Vector3 start=transform.position+Vector3.up*(motor.height-.55f);
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name="Frag";g.transform.position=start;g.transform.localScale=Vector3.one*.2f;
        g.GetComponent<Renderer>().sharedMaterial=Game.amber;
        var rb=g.AddComponent<Rigidbody>();rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        Physics.IgnoreCollision(motor,g.GetComponent<Collider>());
        rb.velocity=view.transform.forward*17+Vector3.up*4.8f;
        StartCoroutine(Fuse(g));
    }

    System.Collections.IEnumerator Fuse(GameObject g)
    {
        yield return new WaitForSeconds(1.75f);
        var center=g.transform.position; Destroy(g);
        Game.Sound(70,.55f,.7f);
        for(int i=Game.enemies.Count-1;i>=0;i--)
        {
            var e=Game.enemies[i];float dist=Vector3.Distance(center,e.Head);
            if(dist<7 && !Physics.Linecast(center,e.Head,Solid))
            {
                float amount=Mathf.Lerp(260,60,dist/7);
                Game.Number(e.Head,(int)amount,false);e.Hit(amount,e.Head);
            }
        }
        var flash=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(flash.GetComponent<Collider>());
        flash.transform.position=center;flash.GetComponent<Renderer>().sharedMaterial=Game.amber;
        var light=flash.AddComponent<Light>();light.range=15;light.color=new Color(1,.42f,.08f);
        for(float t=0;t<.32f;t+=Time.deltaTime)
        {
            light.intensity=(.32f-t)*26;
            flash.transform.localScale=Vector3.one*(Mathf.Sin(t*9.8f)*3);
            yield return null;
        }
        Destroy(flash);
    }

    void OnFootstep(AnimationEvent e){if(Game && Game.Playing && e.animatorClipInfo.weight>.45f)Game.Sound(94,.055f,.075f);}
    void OnLand(AnimationEvent e){if(Game && Game.Playing)Game.Sound(78,.13f,.17f);}
}


