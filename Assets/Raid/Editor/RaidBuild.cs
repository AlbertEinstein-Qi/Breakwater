using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public static class RaidBuild
{
    public const string Scene="Assets/Raid/Breakwater.unity";
    static Transform[] Markers(string key,int n) => Enumerable.Range(1,n).Select(i=>GameObject.Find(key+i.ToString("00")).transform).ToArray();
    public static void RepairCover()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        int count=0;
        foreach(var box in Object.FindObjectsOfType<BoxCollider>())
        {
            if(box.gameObject.layer!=8 || box.transform.childCount!=1 ||
               !box.transform.GetChild(0).name.EndsWith("(Clone)")) continue;
            var meshes=box.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();
            if(meshes.Length==0) continue;
            Bounds bounds=meshes[0].bounds;
            foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            var t=box.transform;
            if(Quaternion.Angle(t.rotation,Quaternion.identity)>.01f) throw new System.Exception(t.name);
            box.center=t.InverseTransformPoint(bounds.center);
            box.size=t.InverseTransformVector(bounds.size);
            Physics.SyncTransforms();
            if((box.bounds.size-bounds.size).magnitude>.01f) throw new System.Exception(t.name);
            Debug.Log("COVER "+t.name+" "+box.bounds.size);
            count++;
        }
        if(count==0) throw new System.Exception("No cover");
        BakeCover(Object.FindObjectOfType<RaidGame>());
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("REPAIRED "+count);
    }

    static void BakeCover(RaidGame g)
    {
        Physics.SyncTransforms();
        var settings=NavMesh.GetSettingsByID(0);
        settings.agentRadius=.5f;settings.agentHeight=1.9f;settings.agentSlope=45;settings.agentClimb=.4f;
        var bounds=new Bounds(new Vector3(0,4,5),new Vector3(120,30,120));
        var sources=new List<NavMeshBuildSource>();
        UnityEngine.AI.NavMeshBuilder.CollectSources(bounds,1<<8,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        const string navFile="Assets/Raid/FoundryNav.asset";
        g.navigation=AssetDatabase.LoadAssetAtPath<NavMeshData>(navFile);
        if(!g.navigation){g.navigation=new NavMeshData(0);AssetDatabase.CreateAsset(g.navigation,navFile);}
        if(!UnityEngine.AI.NavMeshBuilder.UpdateNavMeshData(g.navigation,settings,sources,bounds))throw new System.Exception("Navigation build failed");
        EditorUtility.SetDirty(g.navigation);
        var nav=NavMesh.AddNavMeshData(g.navigation);
        foreach(var m in g.spawn.Concat(g.supply).Concat(g.relay).Append(g.exit))
        {
            var path=new NavMeshPath();
            bool ok=NavMesh.SamplePosition(m.position,out var point,1,NavMesh.AllAreas) &&
                NavMesh.CalculatePath(new Vector3(0,0,-32),point.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            Debug.Log("NAV "+m.name+" "+ok+" "+point.position);
        }
        nav.Remove();
    }

    public static void Create()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RaidArena.Build();
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.75f,.83f,.94f);
        RenderSettings.ambientEquatorColor=new Color(.54f,.61f,.72f);
        RenderSettings.ambientGroundColor=new Color(.38f,.34f,.3f);
        RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.64f,.76f,.8f);
        RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=28;RenderSettings.fogEndDistance=126;
        var sun=new GameObject("Afternoon").AddComponent<Light>();
        sun.type=LightType.Directional; sun.intensity=1.2f;
        sun.color=new Color(1,.89f,.73f);sun.shadows=LightShadows.Soft;
        sun.transform.rotation=Quaternion.Euler(39,-34,0);
        RenderSettings.sun=sun;
        var g=new GameObject("Operation BREAKWATER").AddComponent<RaidGame>();
        g.gameObject.AddComponent<RaidHUD>();
        g.spawn=Markers("Spawn",12);g.supply=Markers("Supply",8);g.relay=Markers("Relay",3);
        g.exit=GameObject.Find("Exit").transform;
        g.blue=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab02/Beacon.mat");
        g.amber=AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab02/Amber.mat");
        BakeCover(g);
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.045f;cam.farClipPlane=240;
        cam.gameObject.AddComponent<AudioListener>();
        cam.transform.SetPositionAndRotation(new Vector3(-18,15,-31),Quaternion.Euler(19,29,0));
        const string dir="Assets/StarterAssets/ThirdPersonController/Character/";
        var hero=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Models/Armature.fbx"));
        hero.name="Ranger";hero.tag="Player";hero.layer=9;
        hero.transform.position=new Vector3(0,.08f,-32);
        var p=g.player=hero.AddComponent<RaidPlayer>();
        p.view=cam;
        p.body=hero.GetComponent<Animator>();p.body.applyRootMotion=false;
        p.body.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        p.body.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dir+"Animations/StarterAssetsThirdPerson.controller");
        foreach(var r in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
            r.sharedMaterials=new[]{"Body","Arms","Legs"}.Select(id=>AssetDatabase.LoadAssetAtPath<Material>("Assets/Lab02/"+id+".mat")).ToArray();
        p.motor=hero.AddComponent<CharacterController>();
        p.motor.height=1.85f;p.motor.radius=.32f;p.motor.center=Vector3.up*.93f;
        p.motor.stepOffset=.32f;p.motor.slopeLimit=49;
        p.gun=RaidGunSetup.Attach(hero);
        g.prefab=RaidEnemySetup.Create();
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new System.Exception("Save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true),new EditorBuildSettingsScene("Assets/Lab02/Outpost.unity",true)};
        Debug.Log("RAID CREATED");
    }
    public static void Export()
    {
        PlayerSettings.productName="Breakwater";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.resizableWindow=true;
        var r=BuildPipeline.BuildPlayer(new[]{Scene,"Assets/Lab02/Outpost.unity"},"../Breakwater/Breakwater.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("EXPORT "+r.summary.result+" "+r.summary.totalSize);
        if(r.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Export failed");
    }
}
