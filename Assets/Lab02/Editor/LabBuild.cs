using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
using Pathfinding;

public static class LabBuild
{
    const string Dir = "Assets/Lab02/";
    const string A = "Assets/Stocklancer/ArachnidAlienHead_Lite/";
    const string P = "Assets/StarterAssets/ThirdPersonController/Character/";
    const string Scene = Dir+"Outpost.unity";
    static Material Mat(string name,string color,string tex=null,bool glow=false)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Dir+name+".mat");
        if (!m)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m,Dir+name+".mat");
        }
        ColorUtility.TryParseHtmlString("#"+color,out var c);
        m.color=c;
        m.SetFloat("_Glossiness",.25f);
        if (tex!=null) m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
        if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.2f); }
        EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Box(string n,Vector3 p,Vector3 scale,Material m,int layer=0)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=n;
        g.transform.position=p;
        g.transform.localScale=scale;
        g.GetComponent<Renderer>().sharedMaterial=m;
        g.layer=layer;
        if(layer==0) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Model(string path)
    {
        var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        g.GetComponent<Animator>().applyRootMotion=false;
        return g;
    }
    public static void Build()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var names=tags.FindProperty("tags");
        foreach(var s in new[]{"PatrolPoint","Enemy","Bullet"})
        {
            if(Enumerable.Range(0,names.arraySize).Any(i=>names.GetArrayElementAtIndex(i).stringValue==s)) continue;
            int k=names.arraySize++;
            names.GetArrayElementAtIndex(k).stringValue=s;
        }
        foreach(var pair in new[]{(8,"Cover"),(9,"Runner"),(10,"Hostile")})
            tags.FindProperty("layers").GetArrayElementAtIndex(pair.Item1).stringValue=pair.Item2;
        tags.ApplyModifiedProperties();
        var light=new GameObject("Sun").AddComponent<Light>();
        light.type=LightType.Directional;
        light.shadows=LightShadows.Soft;
        light.intensity=1.18f;
        light.transform.rotation=Quaternion.Euler(48,-32,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.58f,.64f,.73f);
        var floor=Mat("Slate","465867");
        var wall=Mat("Porcelain","CAD4D6");
        var trim=Mat("Amber","FF792C",null,true);
        var dark=Mat("Steel","243645");
        var cyan=Mat("Beacon","15E4D7",null,true);
        Box("Deck",new Vector3(0,-.25f,0),new Vector3(34,.5f,34),floor,11);
        for(int i=-16;i<=16;i+=2)
        {
            Box("Joint",new Vector3(i,.002f,0),new Vector3(.028f,.005f,32),dark);
            Box("Joint",new Vector3(0,.002f,i),new Vector3(32,.005f,.028f),dark);
        }
        void Cover(float x,float z,float w,float d,float h)
        {
            var root=Box("Barrier",new Vector3(x,h/2,z),new Vector3(w,h,d),wall,8);
            Box("Stripe",new Vector3(x,h-.35f,z),new Vector3(w+.02f,.14f,d+.02f),trim).transform.SetParent(root.transform);
            Box("Base",new Vector3(x,.22f,z),new Vector3(w+.03f,.44f,d+.03f),dark).transform.SetParent(root.transform);
        }
        foreach(int s in new[]{-1,1})
        {
            Cover(16.5f*s,0,1,34,3);
            Cover(0,16.5f*s,32,1,3);
            Cover(6*s,0,3,6,2.8f);
            Cover(10*s,8*s,4,2,2.2f);
            Cover(4*s,-8*s,3,2,2.2f);
            for(int i=-14;i<=14;i+=4)
                Box("Fin",new Vector3(i,2,s*16),new Vector3(.45f,4,.45f),dark,8);
        }
        Cover(0,3,4,2,2.5f);
        var nav=new GameObject("A* • Grid 64 x 64");
        nav.AddComponent<AstarPath>().scanOnStartup=false;
        nav.AddComponent<LabGrid>();
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.nearClipPlane=.05f;
        cam.fieldOfView=57;
        cam.transform.SetPositionAndRotation(new Vector3(1.45f,2.45f,-14.7f),Quaternion.Euler(13,-12,0));
        cam.gameObject.AddComponent<AudioListener>();
        var hero=Model(P+"Models/Armature.fbx");
        hero.name="Player";
        hero.tag="Player";
        hero.layer=9;
        hero.transform.position=new Vector3(0,.05f,-11);
        var motor=hero.AddComponent<CharacterController>();
        motor.height=1.85f;motor.center=Vector3.up*.93f;motor.radius=.32f;
        var player=hero.AddComponent<LabPlayer>();
        player.view=cam;
        player.body=hero.GetComponent<Animator>();
        player.body.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(P+"Animations/StarterAssetsThirdPerson.controller");
        foreach(var r in hero.GetComponentsInChildren<Renderer>())
        {
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
            {
                string id=new[]{"Body","Arms","Legs"}[i];
                mats[i]=Mat(id,"FFFFFF",P+"Textures/Armature_"+id+"_AlbedoTransparency.tif");
            }
            r.sharedMaterials=mats;
            Debug.Log("PLAYER "+r.name+" "+r.bounds);
        }
        var bot=new GameObject("Enemy • Arachnid");
        bot.tag="Enemy"; bot.layer=10;
        bot.transform.position=new Vector3(-8.5f,0,-5);
        bot.transform.forward=Vector3.forward;
        bot.AddComponent<Seeker>();
        var col=bot.AddComponent<CapsuleCollider>();
        col.height=1.7f;col.radius=.82f;col.center=Vector3.up*.85f;
        var ai=bot.AddComponent<SimpleFSM>();
        ai.player=player;player.enemy=ai;
        var model=Model(A+"Mesh/SKM_ArachnidAlienHead_Lite.fbx");
        model.transform.SetParent(bot.transform,false);
        var skin=Mat("Carapace","FFFFFF",A+"Textures/T_ArachnidHead_Lite1K_BC_Dirt.png");
        var renderers=model.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;
        foreach(var r in renderers){r.sharedMaterials=Enumerable.Repeat(skin,r.sharedMaterials.Length).ToArray();bounds.Encapsulate(r.bounds);}
        Debug.Log("ALIEN "+bounds);
        float scale=2.7f/Mathf.Max(bounds.size.x,bounds.size.z);
        model.transform.localScale*=scale;
        model.transform.localPosition=Vector3.zero;
        ai.alien=model.GetComponent<Animator>();
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Dir+"Alien.controller");
        if(!controller)
        {
            controller=AnimatorController.CreateAnimatorControllerAtPath(Dir+"Alien.controller");
            foreach(var pair in new[]{("Walk","WalkFW"),("Attack","Attack4"),("Hit","TakeHit"),("Dead","Dead")})
            {
                var clip=AssetDatabase.LoadAllAssetsAtPath(A+"Animation/AS_ArachnicAlienHead_"+pair.Item2+"_Lite.fbx")
                    .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
                if(pair.Item1=="Dead")
                {
                    clip=Object.Instantiate(clip);
                    var settings=AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime=false;
                    AnimationUtility.SetAnimationClipSettings(clip,settings);
                    AssetDatabase.CreateAsset(clip,Dir+"Dead.anim");
                }
                controller.layers[0].stateMachine.AddState(pair.Item1).motion=clip;
            }
        }
        ai.alien.runtimeAnimatorController=controller;
        ai.route=bot.AddComponent<LineRenderer>();
        ai.route.sharedMaterial=cyan;ai.route.widthMultiplier=.09f;ai.route.positionCount=0;
        ai.patrol=new Transform[4];
        int j=0;
        foreach(var pos in new[]{new Vector3(-10,0,6),new Vector3(9,0,5),new Vector3(9,0,-5),new Vector3(-10,0,-5)})
        {
            var marker=Box("Patrol "+(j+1),pos,new Vector3(.8f,.04f,.8f),cyan);
            marker.tag="PatrolPoint";ai.patrol[j++]=marker.transform;
        }
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(ball.GetComponent<Collider>());
        ball.name="Plasma";ball.tag="Bullet";ball.transform.localScale=Vector3.one*.28f;
        ball.GetComponent<Renderer>().sharedMaterial=Mat("Plasma","FF3010",null,true);
        ai.shot=ball.AddComponent<Bullet>();ball.SetActive(false);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene)) throw new System.Exception("Scene save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        Debug.Log("LAB BUILT");
    }
}


