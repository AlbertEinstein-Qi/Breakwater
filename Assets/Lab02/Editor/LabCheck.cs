using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class LabCheck
{
    const string Key="Lab02.Check";
    static LabCheck()
    {
        if(SessionState.GetBool(Key,false)) EditorApplication.update+=Tick;
    }
    public static void Run()
    {
        LabBuild.Build();
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static int step;
    static float start;
    static Vector3 init;
    static void Place(Transform t, Vector3 p)
    {
        var c=t.GetComponent<CharacterController>();
        if(c)c.enabled=false;
        t.position=p;
        if(c)c.enabled=true;
        Physics.SyncTransforms();
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount<3) return;
        var e=Object.FindObjectOfType<SimpleFSM>();
        if(!e) return;
        var p=e.player;
        float t=Time.time;
        if(step==0){init=e.transform.position;step++;start=t;}
        if(t-start<1) return;
        Debug.Log($"CHECK {step} {e.state} {e.visible} {e.transform.position} {p.health} path={e.route.positionCount} alien={e.alien.GetComponentInChildren<SkinnedMeshRenderer>().bounds} animator={e.alien.GetCurrentAnimatorStateInfo(0).normalizedTime}");
        if ((step==1 || step==4) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            var rt = RenderTexture.GetTemporary(960,540,24);
            var old = RenderTexture.active;
            p.view.targetTexture=rt;
            p.view.Render();
            RenderTexture.active=rt;
            var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,960,540),0,0);
            tex.Apply();
            System.IO.File.WriteAllBytes(Application.dataPath+"/../../View"+step+".png",tex.EncodeToPNG());
            p.view.targetTexture=null;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(tex);
        }
        bool pass=false;
        switch(step)
        {
            case 1:
                pass=e.state==SimpleFSM.State.Patrol && Vector3.Distance(init,e.transform.position)>.4f;
                Place(e.transform,new Vector3(0,0,0)); e.transform.forward=Vector3.forward;
                Place(p.transform,new Vector3(0,0,6));
                break;
            case 2:
                pass=!e.visible;
                Place(e.transform,new Vector3(0,0,-2));e.transform.forward=Vector3.back;
                Place(p.transform,new Vector3(0,0,-15));
                break;
            case 3:
                pass=e.state==SimpleFSM.State.Chase;
                Place(p.transform,e.transform.position+Vector3.back*4);
                break;
            case 4:
                pass=e.state==SimpleFSM.State.Attack && p.health<5;
                if(!pass && t-start<2) return;
                Place(p.transform,new Vector3(13,0,13));
                start=t+2.1f;
                break;
            case 5:
                pass=e.state==SimpleFSM.State.Patrol;
                e.Hit();e.Hit();e.Hit();
                break;
            case 6: pass=e.state==SimpleFSM.State.Dead;break;
        }
        if(!pass || step==6)
        {
            SessionState.SetBool(Key,false);
            EditorApplication.update-=Tick;
            Debug.Log(pass?"CHECK PASS":"CHECK FAILED");
            EditorApplication.Exit(pass?0:2);
        }
        if(step!=4) start=t;
        step++;
    }
}

