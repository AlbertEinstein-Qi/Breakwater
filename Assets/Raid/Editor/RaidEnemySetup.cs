using UnityEngine;
using UnityEditor;
using UnityEngine.AI;
using System.Linq;

public static class RaidEnemySetup
{
    const string Folder="Assets/Raid/Brood/";
    static Material Make(string id,Color tint,bool lit=false,bool body=false)
    {
        string path=Folder+id+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m)
        {
            m=new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m,path);
        }
        if(body)m.mainTexture=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab02/Carapace.mat").mainTexture;
        m.color=tint;
        m.SetFloat("_Glossiness",body?.37f:.57f);
        m.SetFloat("_Metallic",body?.05f:.45f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",lit?tint*2:Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Solid(Transform parent,PrimitiveType shape,Material mat,Vector3 p,Vector3 size)
    {
        var go=GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent,false);
        go.transform.localPosition=p;
        go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=mat;
        return go.transform;
    }

    public static RaidEnemy Create()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Raid/Brood"))
            AssetDatabase.CreateFolder("Assets/Raid","Brood");
        var root=new GameObject("Brood • template");
        root.SetActive(false);
        root.layer=10;
        var enemy=root.AddComponent<RaidEnemy>();
        var nav=root.GetComponent<NavMeshAgent>();
        nav.angularSpeed=560; nav.acceleration=26;nav.height=1.9f;
        nav.stoppingDistance=.56f;
        nav.updateRotation=true;
        enemy.torso=root.AddComponent<CapsuleCollider>();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stocklancer/ArachnidAlienHead_Lite/Mesh/SKM_ArachnidAlienHead_Lite.fbx");
        var model=Object.Instantiate(source,root.transform,false);
        enemy.rig=model.GetComponent<Animator>();
        enemy.rig.applyRootMotion=false;
        enemy.rig.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Lab02/Alien.controller");
        enemy.skin=model.GetComponentInChildren<SkinnedMeshRenderer>(true);
        model.transform.localScale*=3.45f;
        enemy.shells=new Material[4];
        enemy.cores=new Material[4];
        Color[] colors={new Color(1,.81f,.68f), new Color(.31f,1,.73f), new Color(.46f,.64f,.96f), new Color(.97f,.17f,.21f)};
        Color[] eyes={new Color(1,.26f,.04f),new Color(.4f,1,.05f),new Color(.15f,.8f,1),new Color(1,.05f,.01f)};
        for(int i=0;i<4;i++)
        {
            enemy.shells[i]=Make("Chitin"+i,colors[i],false,true);
            enemy.cores[i]=Make("Iris"+i,eyes[i],true);
        }
        enemy.skin.sharedMaterials=Enumerable.Repeat(enemy.shells[0],enemy.skin.sharedMaterials.Length).ToArray();
        var bones=model.GetComponentsInChildren<Transform>(true);
        var eye=bones.First(t=>t.name=="eyeL");
        enemy.eyes=new GameObject("Weak point").transform;
        enemy.eyes.SetParent(eye.parent,false);
        enemy.eyes.localPosition=(eye.localPosition+bones.First(t=>t.name=="eyeR").localPosition)*.5f;
        enemy.eyes.gameObject.layer=10;
        enemy.skull=enemy.eyes.gameObject.AddComponent<SphereCollider>();
        enemy.skull.radius=.103f;
        enemy.skull.center=new Vector3(0,.025f,-.042f);
        var armor=Make("Obsidian",new Color(.085f,.11f,.16f));
        enemy.variants=new GameObject[3];
        for(int i=1;i<=3;i++)
        {
            var gear=new GameObject(i==1?"Venom sacs":i==2?"Plated skull":"Matriarch crown");
            gear.transform.SetParent(enemy.eyes,false);
            gear.SetActive(false);
            enemy.variants[i-1]=gear;
            if(i==1)
            {
                for(int a=-1;a<=1;a++)
                    Solid(gear.transform,PrimitiveType.Sphere,enemy.cores[i],
                        new Vector3(a*.063f,.038f,-.151f),new Vector3(.075f,.105f,.079f));
                continue;
            }
            for(int s=-1;s<=1;s+=2)
            {
                var shell=Solid(gear.transform,PrimitiveType.Sphere,armor,
                    new Vector3(.062f*s,.055f,-.078f),new Vector3(.137f,.082f,.222f));
                shell.localRotation=Quaternion.Euler(-15,14*s,-33*s);
                for(int j=0;j<(i==2?2:4);j++)
                {
                    var spike=Solid(gear.transform,PrimitiveType.Capsule,j%2==0?enemy.cores[i]:armor,
                        new Vector3(.089f*s,.082f,-.044f-j*.043f),new Vector3(.025f,i==2?.034f:.079f,.024f));
                    spike.localRotation=Quaternion.Euler(-26-j*8,0,-s*(20+j*10));
                }
            }
        }
        enemy.spit=Solid(root.transform,PrimitiveType.Sphere,enemy.cores[1],Vector3.zero,Vector3.one*.31f);
        enemy.spit.gameObject.SetActive(false);
        enemy.voice=root.AddComponent<AudioSource>();
        enemy.voice.playOnAwake=false;
        enemy.voice.spatialBlend=1; enemy.voice.dopplerLevel=0;
        enemy.voice.minDistance=4; enemy.voice.maxDistance=39;
        enemy.voice.rolloffMode=AudioRolloffMode.Linear;
        var fx=new GameObject("Impact");
        fx.transform.SetParent(root.transform,false);
        enemy.sparks=fx.AddComponent<ParticleSystem>();
        var particles=enemy.sparks.main;
        particles.playOnAwake=false;particles.loop=false;
        particles.startSpeed=new ParticleSystem.MinMaxCurve(1.4f,5f);
        particles.gravityModifier=1.5f;
        particles.startLifetime=new ParticleSystem.MinMaxCurve(.09f,.38f);
        particles.startSize=new ParticleSystem.MinMaxCurve(.024f,.102f);
        particles.simulationSpace=ParticleSystemSimulationSpace.World;
        var emit=enemy.sparks.emission;
        emit.enabled=false;
        var shape=enemy.sparks.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=.02f;
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Sparks.mat");
        if(!mat)
        {
            mat=new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat,Folder+"Sparks.mat");
        }
        fx.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
        enemy.ring=root.AddComponent<LineRenderer>();
        enemy.ring.enabled=false;
        enemy.ring.useWorldSpace=false;
        enemy.ring.loop=true;enemy.ring.positionCount=48;
        enemy.ring.sharedMaterial=enemy.cores[0];
        for(int i=0;i<48;i++)
            enemy.ring.SetPosition(i,Quaternion.Euler(0,i*7.5f,0)*new Vector3(0,.07f,1.26f));
        return enemy;
    }
}

