using UnityEngine;

[RequireComponent(typeof(Animator))]
public class RaidGun : MonoBehaviour
{
    public Transform rifle, muzzle;
    public Light lightBurst;
    public AudioSource source;
    public AudioClip shot, equip;
    public LineRenderer tracer;
    public ParticleSystem sparks;

    Animator anim;
    RaidPlayer player;
    Vector3 target;
    float crouch, ads, lowered, kick, reload, magazine;
    float firedAt = -10;
    Quaternion rightOffset, leftOffset;
    bool calibrated;

    GameObject secondary,main;
    float bashTime=-1;
    public void Bash(){bashTime=Time.time;}
    public void Select(bool alt)
    {
        if(!secondary)
        {
            main=rifle.GetChild(0).gameObject;
            secondary=new GameObject("S8 Scattergun");
            secondary.transform.SetParent(rifle,false);
            var black=new Material(Shader.Find("Standard")){color=new Color(.085f,.105f,.12f)};
            var steel=new Material(black){color=new Color(.29f,.34f,.36f)};
            steel.SetFloat("_Metallic",.72f);
            var orange=RaidGame.I.amber;
            void Piece(float z,float y,float w,float h,float len,Material mat,bool round=false,float tilt=0)
            {
                var piece=GameObject.CreatePrimitive(round?PrimitiveType.Cylinder:PrimitiveType.Cube);
                piece.GetComponent<Collider>().enabled=false;
                piece.transform.SetParent(secondary.transform,false);
                piece.transform.localPosition=new Vector3(0,y,z);
                piece.transform.localScale=round?new Vector3(w,len/2,w):new Vector3(w,h,len);
                piece.transform.localRotation=Quaternion.Euler(round?90:tilt,0,0);
                piece.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Piece(.1f,-.03f,.073f,.11f,.2f,black);
            Piece(.014f,-.03f,.078f,.12f,.025f,orange);
            Piece(.21f,-.105f,.055f,.155f,.06f,black,false,22);
            Piece(.31f,-.007f,.085f,.115f,.26f,steel);
            Piece(.32f,.06f,.06f,.027f,.16f,black);
            Piece(.66f,.019f,.065f,0,.49f,black,true);
            Piece(.64f,-.052f,.05f,0,.45f,steel,true);
            Piece(.526f,-.052f,.087f,.082f,.19f,black);
            for(int i=0;i<6;i++)Piece(.46f+i*.025f,-.052f,.091f,.086f,.008f,steel);
            Piece(.873f,.019f,.08f,0,.068f,steel,true);
            Piece(.86f,.07f,.013f,.03f,.021f,orange);
        }
        secondary.SetActive(alt);main.SetActive(!alt);
        Reload();
    }
    void Awake()
    {
        anim = GetComponent<Animator>();
        player = GetComponent<RaidPlayer>();
        target = muzzle.position + transform.forward * 40;
    }

    public void Pose(Vector3 aimPoint, bool aiming, bool sprinting, float reloadProgress)
    {
        target = aimPoint;
        float dt = Time.deltaTime;
        ads = Mathf.MoveTowards(ads, aiming ? 1 : 0, dt*9);
        lowered = Mathf.MoveTowards(lowered, sprinting ? 1 : 0, dt*7);
        crouch = Mathf.MoveTowards(crouch, player && player.crouched ? 1 : 0, dt*7);
        kick *= Mathf.Exp(-dt*23);
        float t = Mathf.Clamp01(reloadProgress);
        reload = Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*4);
        magazine = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.18f,.69f,t));
        PositionRifle();
    }

    void PositionRifle()
    {
        Vector3 stock = transform.TransformPoint(new Vector3(.176f-.05f*ads,
            1.435f + .066f*ads - .45f*crouch - .06f*lowered - reload*.08f, .059f));
        Vector3 direction = target-stock;
        if (Vector3.Dot(direction,transform.forward) < .03f)
            direction = transform.forward;
        Quaternion rotation = Quaternion.LookRotation(direction) *
            Quaternion.Euler(lowered*33-reload*19-kick*3.5f, -lowered*25-reload*18, reload*48);
        float bash=Mathf.Sin(Mathf.Clamp01((Time.time-bashTime)*3.1f)*Mathf.PI);
        rotation*=Quaternion.Euler(0,-48*bash,28*bash);
        rifle.SetPositionAndRotation(stock+transform.forward*.24f*bash - rotation*Vector3.forward*(kick*.047f),rotation);
    }

    // Preserve the rig's individual wrist axes when applying a world-space grip.
    Quaternion Palm(AvatarIKGoal goal, HumanBodyBones hand, HumanBodyBones middle, HumanBodyBones index)
    {
        var wrist = anim.GetBoneTransform(hand);
        var forward = anim.GetBoneTransform(middle).position - wrist.position;
        var across = anim.GetBoneTransform(index).position - wrist.position;
        return Quaternion.Inverse(Quaternion.LookRotation(forward,across))*anim.GetIKRotation(goal);
    }

    void OnAnimatorIK(int layer)
    {
        if (layer != 0) return;
        if (!calibrated)
        {
            rightOffset = Palm(AvatarIKGoal.RightHand,HumanBodyBones.RightHand,
                HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightIndexProximal);
            leftOffset = Palm(AvatarIKGoal.LeftHand,HumanBodyBones.LeftHand,
                HumanBodyBones.LeftMiddleProximal,HumanBodyBones.LeftIndexProximal);
            calibrated = true;
        }
        if (crouch > .001f)
        {
            Foot(AvatarIKGoal.LeftFoot);
            Foot(AvatarIKGoal.RightFoot);
            anim.bodyPosition -= Vector3.up*(.45f*crouch);
        }
        anim.SetLookAtWeight(.8f,.23f,.68f,0,.52f);
        anim.SetLookAtPosition(target);
        Hand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow,
            new Vector3(.041f,-.129f,.20f),Quaternion.Euler(-10,-15,0)*rightOffset,1);
        Vector3 support = Vector3.Lerp(new Vector3(-.034f,-.075f,.468f),
            new Vector3(-.043f,-.20f,.395f),reload);
        support += new Vector3(-.1f,-.238f,-.10f)*magazine;
        Hand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,support,
            Quaternion.Euler(-25,37,70-reload*48)*leftOffset,-1);
    }

    void Foot(AvatarIKGoal goal)
    {
        Vector3 pos = anim.GetIKPosition(goal);
        anim.SetIKPositionWeight(goal,1);
        anim.SetIKPosition(goal,pos);
        anim.SetIKRotationWeight(goal,1);
        anim.SetIKRotation(goal,anim.GetIKRotation(goal));
    }

    void Hand(AvatarIKGoal goal, AvatarIKHint hint, Vector3 point, Quaternion rotation, float side)
    {
        anim.SetIKPositionWeight(goal,1);
        anim.SetIKPosition(goal,rifle.TransformPoint(point));
        anim.SetIKRotationWeight(goal,1);
        anim.SetIKRotation(goal,rifle.rotation*rotation);
        anim.SetIKHintPositionWeight(hint,.9f);
        anim.SetIKHintPosition(hint,transform.TransformPoint(new Vector3(side*.41f,1.04f-crouch*.43f,.026f)));
    }

    public void Reload()
    {
        source.pitch = 1;
        source.PlayOneShot(equip,.79f);
    }

    public void Fire(Vector3 end,bool impact)
    {
        var origin = muzzle.position;
        Vector3 ray = (end-origin).normalized;
        source.pitch = player.shotgun?.63f:Random.Range(.95f,1.045f);
        source.PlayOneShot(shot,.53f);
        firedAt = Time.time;
        tracer.SetPosition(0,origin);
        tracer.SetPosition(1,end);
        tracer.enabled = true;
        lightBurst.intensity = 5;
        if (!sparks.isPlaying) sparks.Play();
        for(int i=0;i<9;i++)
        {
            Ember(origin,ray*Random.Range(1f,4f)+Random.insideUnitSphere*2,.044f,.047f);
            if (impact) Ember(end-ray*.035f,-ray*1.6f+Random.insideUnitSphere*4,Random.Range(.08f,.27f),.021f);
        }
        Ember(rifle.TransformPoint(.044f,0,.36f),rifle.right*2+Vector3.up*1.55f,.58f,.018f);
        kick = 1;
        PositionRifle();
    }

    void Ember(Vector3 p,Vector3 v,float lifetime,float size)
    {
        var spark = new ParticleSystem.EmitParams {
            position=p,velocity=v,startLifetime=lifetime,startSize=size,
            startColor=Color.Lerp(new Color(1,.34f,.04f),new Color(1,.98f,.54f),Random.value)
        };
        sparks.Emit(spark,1);
    }

    void LateUpdate()
    {
        float age = Time.time-firedAt;
        if (age>.046f) tracer.enabled=false;
        lightBurst.intensity = 5*Mathf.Clamp01(1-age*17);
    }
}
