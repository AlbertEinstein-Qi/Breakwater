using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor-only geometry pass. The collision layer is also the source for navigation.
public static class RaidArena
{
    const string Dir = "Assets/Raid/Foundry/";
    const string Starter = "Assets/StarterAssets/Environment/Art/Models/";
    static Transform root;
    static Material iron, ivory, amber, cyan, lamps, concrete, tar, blue;
    static readonly Dictionary<string,Material> mats = new Dictionary<string,Material>();
    static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
    static Material Paint(string id,string hex="FFFFFF", string map=null,float tile=1,float light=0)
    {
        if(mats.TryGetValue(id,out var mat)) return mat;
        string path=Dir+id+".mat";
        mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat,path);
        }
        ColorUtility.TryParseHtmlString("#"+hex,out var c);
        mat.color=c;
        mat.SetFloat("_Glossiness",.17f);
        if(map!=null)
        {
            mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+map+".tga");
            mat.mainTextureScale=Vector2.one*tile;
        }
        if(light>0){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",c*light);}
        EditorUtility.SetDirty(mat);
        return mats[id]=mat;
    }

    static GameObject Node(string name,Vector3 position)
    {
        var go=new GameObject(name);
        go.transform.SetParent(root,false);
        go.transform.position=position;
        return go;
    }
    static void Solid(GameObject go)
    {
        go.layer=8;
        GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
    }
    static GameObject Block(Material mat,Vector3 pos,Vector3 size,bool collide=true,string name="Panel")
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name; g.transform.SetParent(root,false);
        g.transform.position=pos; g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if(collide) Solid(g); else Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static void Label(string s,Vector3 pos,float height,float angle=0)
    {
        var t=Node(s,pos).AddComponent<TextMesh>();
        t.anchor=TextAnchor.MiddleCenter;
        t.alignment=TextAlignment.Center;
        t.fontSize=96;
        t.characterSize=.085f*height;
        t.color=new Color(.98f,.94f,.82f);
        t.text=s;
        t.transform.rotation=Quaternion.Euler(0,angle,0);
    }
    static void Lamp(Vector3 p, Color color, float range=10)
    {
        var l=Node("Maintenance light",p).AddComponent<Light>();
        l.type=LightType.Point; l.range=range; l.intensity=1.7f; l.color=color;
    }

    // Fit artists' meshes into measured world-space footprints, independently of FBX axis and unit settings.
    static GameObject Model(string key,Vector3 foot,Vector3 size, Material mat=null,bool solid=true,bool stair=false)
    {
        bool starter=key.EndsWith("_Mesh");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>((starter? Starter:Dir)+key+".fbx");
        if(!source) throw new InvalidOperationException(key+" not imported");
        var g=Node(key,foot);
        var shape=Object.Instantiate(source,g.transform,false);
        // These FBXs contain mutually exclusive mesh variants in one file.
        string suffix=stair ? "_Mesh" : key=="Cargo_container_v1" ? "_LD2close" :
            key=="Barrel_v2" ? "_single" : key=="Wooden_box_v1" ? "_LD2square" :
            key=="Hangar_v1" ? "_full" : "";
        var rs=shape.GetComponentsInChildren<MeshRenderer>();
        if(suffix!="" && rs.Any(r=>r.name.EndsWith(suffix)))
        {
            foreach(var r in rs) if(!r.name.EndsWith(suffix)) r.enabled=false;
            rs=rs.Where(r=>r.enabled).ToArray();
        }
        if(rs.Length==0) throw new InvalidOperationException("Missing geometry "+key);
        if(!mat)mat=Paint(key,"FFFFFF",key);
        foreach(var r in rs)r.sharedMaterials=Enumerable.Repeat(mat,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();
        Bounds BoundsOf()
        {
            Bounds b=rs[0].bounds;
            foreach(var r in rs)b.Encapsulate(r.bounds);
            return b;
        }
        var b0=BoundsOf();
        if((b0.size.x>b0.size.z)!=(size.x>size.z))
            shape.transform.RotateAround(foot,Vector3.up,90);
        if(stair)
        {
            var bounds=BoundsOf();
            // For a stair flight, the uppermost vertices are at the high end.
            var points=rs.Select(r=>r.GetComponent<MeshFilter>())
                .SelectMany(f=>f.sharedMesh.vertices.Select(v=>f.transform.TransformPoint(v)))
                .Where(v=>v.y>bounds.max.y-.1f*bounds.size.y).ToArray();
            if(points.Length>0 && points.Average(v=>v.z)<bounds.center.z)
                shape.transform.RotateAround(foot,Vector3.up,180);
        }
        var b=BoundsOf();
        shape.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z)-foot;
        g.transform.localScale=V(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
        if(solid)
        {
            Solid(g);
            var box=g.AddComponent<BoxCollider>(); box.center=Vector3.up*(b.size.y*.5f); box.size=b.size;
        }
        return g;
    }

    static void Flight(float z,float sign)
    {
        var stairs=Model("Stairs_650_400_300_Mesh",V(0,0,z),V(6,4,8),ivory,false,true);
        if(sign<0) stairs.transform.Rotate(0,180,0);
        float tilt=-sign*Mathf.Atan(.5f)*Mathf.Rad2Deg;
        // Continuous walk surface avoids step-offset jitter and gaps during baking.
        var ramp=Block(iron,V(0,1.89f,z),V(6,.24f,Mathf.Sqrt(80)),true,"Stair collision");
        ramp.transform.rotation=Quaternion.Euler(tilt,0,0);
        ramp.GetComponent<Renderer>().enabled=false;
        foreach(int s in new[]{-1,1})
        {
            Block(amber,V(3.08f*s,2,z),V(.18f,.4f,8.95f)).transform.rotation=Quaternion.Euler(tilt,0,0);
            Block(iron,V(3.08f*s,2.84f,z),V(.12f,.12f,8.95f)).transform.rotation=Quaternion.Euler(tilt,0,0);
            for(int n=-4;n<=4;n+=2)
                Block(iron,V(s*3.08f,2.36f+n*.5f*sign,z+n),V(.11f,1,.11f),false);
        }
    }

    static void Control()
    {
        Flight(0,1); Flight(19,-1);
        Block(concrete,V(0,3.75f,9.5f),V(20,.5f,11),true,"Observation deck");
        foreach(int i in new[]{-1,1})
        {
            foreach(int j in new[]{-1,1})
            {
                float x=i*6.7f,z=9.5f+j*5.25f;
                Block(iron,V(x,4.55f,z),V(6.6f,1.1f,.5f));
                Block(amber,V(x,5.1f,z),V(6.6f,.12f,.52f),false);
                Label("02   /   RELAY", V(x,4.55f,z+j*.26f),.78f,j<0?0:180);
                Block(ivory,V(i*8,1.75f,z),V(1,3.5f,1));
                Block(amber,V(i*8,.55f,z),V(1.05f,1.1f,1.05f),false);
                Block(iron,V(i*9.6f,6,z),V(.5f,4,.5f));
                Block(lamps,V(i*5.8f,7.9f,z),V(6,.12f,.16f),false);
            }
            Block(concrete,V(i*9.75f,4.65f,9.5f),V(.5f,1.3f,10));
            Box(i*6,10,4);
            Block(iron,V(i*8,8.1f,9.5f),V(5,.26f,12));
            Block(iron,V(0,8.1f,9.5f+i*5.25f),V(12,.26f,.5f));
        }
        Block(iron,V(0,9.17f,4.3f),V(11,2,.35f));
        Label("S E C T O R    /    0 2",V(0,9.2f,4.11f),1.58f);
        Block(cyan,V(0,8.24f,4.1f),V(11,.12f,.15f),false);
        Lamp(V(0,3,10),Color.white,12);
    }

    static void Depot(float x,float z,int sign)
    {
        var accent=sign<0?amber:blue;
        string caption=sign<0?"01    /    FUEL":"03    /    WORKS";
        Block(iron,V(x,6.15f,z),V(22,.3f,24),true,caption);
        foreach(int s in new[]{-1,1})
        {
            Block(accent,V(x,5.1f,z+11.8f*s),V(22,1.8f,.4f));
            Label(caption,V(x,5.1f,z+12.02f*s),1.43f,s<0?0:180);
            Block(lamps,V(x,4.18f,z+11.8f*s),V(7,.1f,.4f),false);
            foreach(int j in new[]{-1,1})
            {
                Block(concrete,V(x+7*j,2.1f,z+11.8f*s),V(8,4.2f,.4f));
                Block(iron,V(x+3.2f*j,2.1f,z+11.8f*s),V(.45f,4.2f,.65f));
                Block(accent,V(x+7*j,1,z+11.8f*s),V(8,.22f,.45f),false);
                Block(concrete,V(x+10.76f*s,3,z+7.2f*j),V(.48f,6,9));
                Block(accent,V(x+10.76f*s,4.8f,z+7.2f*j),V(.52f,1.2f,9),false);
                Block(iron,V(x+10.76f*s,2.15f,z+2.9f*j),V(.7f,4.3f,.42f));
                Block(iron,V(x+10.76f*s,5.1f,z),V(.5f,1.8f,5.5f));
            }
            Model("Generator_v1",V(x+6*s,0,z+6*s),V(5,2.2f,3));
            Box(x-6*s,z+5*s);
            Model("Conditioner_v1",V(x+7*s,6.3f,z),V(3,1.6f,2));
            Block(lamps,V(x,5.94f,z+5*s),V(10,.07f,.25f),false);
            Lamp(V(x,4.8f,z+5*s),s<0?new Color(.65f,.9f,1):new Color(1,.78f,.48f),15);
            Block(amber,V(x+3*s,.01f,z),V(.12f,.018f,22),false);
        }
    }

    static void Box(float x,float z,float y=0)
    {
        Model("Wooden_box_v1",V(x,y,z),V(1.5f,1.3f,1.5f));
        Model("Barrel_v2",V(x+1.26f,y,z),V(.78f,1.1f,.78f));
    }
    static void Cargo(float x,float z,int index,bool side=false,bool stack=false)
    {
        var scale=side?V(3,3,9):V(9,3,3);
        Model("Cargo_container_v1",V(x,0,z),scale,Paint("Cargo"+index,"FFFFFF","Cargo_container_v"+index));
        if(stack)Model("Cargo_container_v1",V(x,3,z),scale,Paint("Cargo3","FFFFFF","Cargo_container_v3"));
    }

    static void Mark(string prefix,params Vector3[] points)
    {
        for(int n=0;n<points.Length;n++) Node(prefix+(n+1).ToString("00"),points[n]);
    }

    public static void Build()
    {
        mats.Clear();
        root=new GameObject("Foundry  /  Industrial District").transform;
        iron=Paint("Gunmetal","2B4051");
        amber=Paint("Orange","F4842A");
        ivory=Paint("Ivory","CAD5D2");
        blue=Paint("Maritime","146485");
        cyan=Paint("Indicator","40E8FC",null,1,1.1f);
        lamps=Paint("Daylight","FEF6CE",null,1,1.3f);
        concrete=Paint("Concrete","FFF7EF","UNIConcrete_wall_v2",2);
        tar=Paint("Tarmac","B6C2C9","Seamless_asphalt_v1",16);
        Block(tar,V(0,-.25f,5),V(106,.5f,102),true,"Asphalt apron");
        Depot(-29,-2,-1);
        Depot(29,19,1);
        Control();
        foreach(int s in new[]{-1,1})
        {
            Block(concrete,V(52.5f*s,2.75f,5),V(1,5.5f,101));
            Block(concrete,V(0,2.75f,5+50.5f*s),V(106,5.5f,1));
            Block(amber,V(52.5f*s,5.5f,5),V(1,.28f,101),false);
            Block(amber,V(0,5.5f,5+50.5f*s),V(106,.28f,1),false);
            for(int n=-40;n<=50;n+=10)
            {
                Block(iron,V(51.9f*s,3,5+n),V(.65f,6,.65f));
                Block(iron,V(n,3,5+49.9f*s),V(.65f,6,.65f));
            }
            Model("Hangar_v1",V(73*s,0,24),V(33,18,40),null,false);
            Model("Hangar_v1",V(24*s,0,75),V(33,15,35),null,false);
            for(int n=0;n<4;n++)
                Model("Industrial_pipe_v1",V((58+n*5)*s,0,-23+n*7),V(4,18+4*n,4),null,false);
            for(int n=0;n<3;n++)
                Model("Oil_tank_v2",V(45*s,0,(s<0?18:-33)+10*n),V(8,9,8));
            for(int n=-34;n<49;n+=6)
                Block(ivory,V(4.6f*s,.006f,n),V(.11f,.01f,3),false);
            Model("Road_block_v1",V(s*6,0,-24),V(5,1.05f,.75f));
            Model("Road_block_v1",V(s*12,0,29),V(5,1.05f,.75f));
            Model("Box_350x250x200_Mesh",V(s*8,0,-12),V(4,1.35f,2.5f),blue);
            Block(amber,V(s*8,1.27f,-12),V(4.1f,.1f,2.6f),false);
            Model("Box_350x250x300_Mesh",V(s*9,0,38),V(4,1.35f,3),iron);
            Model("Wall_Mesh",V(s*16,0,-34),V(9,2.5f,1),ivory);
            Box(11*s,-26); Box(14*s,2); Box(6*s,25); Box(17*s,44);
            Block(iron,V(6*s,3,48),V(1,6,1));
            Block(cyan,V(5.46f*s,3,48),V(.12f,6,.9f),false);
            for(int n=0;n<7;n++)
                Block(amber,V(s*(2+n*.5f),.01f,46),V(.23f,.015f,2),false).transform.rotation=Quaternion.Euler(0,s*30,0);
        }
        Block(iron,V(0,6.5f,48),V(13,2,1));
        Label("EVAC    /    NORTH",V(0,6.55f,47.48f),1.32f);
        Cargo(-16,-21,1,true);Cargo(-29,-26,3);Cargo(-40,-31,2,true,true);
        Cargo(20,-22,3,true,true);Cargo(30,-14,1);Cargo(14,-6,2,true);
        Cargo(-30,20,1); Cargo(-16,22,2,true,true);Cargo(-26,37,3,true);
        Cargo(30,39,1); Cargo(43,5,2,true,true);
        Box(26,-30);Box(35,-4);Box(-34,33);
        Mark("Spawn",V(-32,0,-39),V(31,0,-35),V(-48,0,-4),V(-31,0,5),
            V(32,0,-7),V(48,0,21),V(-46,0,48),V(24,0,26),V(-13,0,34),
            V(3,4,12),V(40,0,47),V(-8,0,49));
        Mark("Supply",V(-5,0,-30),V(25,0,-23),V(-33,0,-5),V(4,4,7),
            V(-25,0,29),V(32,0,23),V(15,0,35),V(-6,0,42));
        Mark("Relay",V(-29,0,-2),V(0,4,9),V(29,0,19));
        Node("Exit",V(0,0,48));
        Physics.SyncTransforms();
        AssetDatabase.SaveAssets();
    }
}


