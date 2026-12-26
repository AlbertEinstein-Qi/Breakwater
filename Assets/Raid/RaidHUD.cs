using UnityEngine;

public class RaidHUD:MonoBehaviour
{
    RaidGame g;
    RaidPlayer p;
    Font font;
    GUIStyle label;
    static readonly Color gold=new Color(1,.69f,.2f),ice=new Color(.25f,.95f,.88f),white=Color.white,
        ink=new Color(.035f,.07f,.1f,.9f), muted=new Color(.72f,.81f,.85f),red=new Color(1,.26f,.14f);
    static readonly string[] difficulty={"新兵","老兵","精英"};
    static readonly string[] sites={"01    西区装配车间","02    中央高架平台  ·  二层","03    东区检修大厅","04    北侧撤离点"};
    static readonly string[] names={"猎手","射手","重甲","巢母"};
    float W,H=810,X,Y;
    bool help;
    void Awake()
    {
        g=GetComponent<RaidGame>();p=g.player;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Arial"},26);
    }
    void RectFill(float x,float y,float w,float h,Color c)
    {
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=white;
    }
    void Text(float x,float y,float w,string s,int size,Color c,bool center=false,bool bold=false)
    {
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        var r=new Rect(x+1,y+1,w,size*1.6f);
        label.normal.textColor=new Color(0,0,0,.62f);
        GUI.Label(r,s,label);
        r.x--;r.y--;label.normal.textColor=c;GUI.Label(r,s,label);
    }
    bool Button(float x,float y,float w,string s,bool main=false)
    {
        var r=new Rect(x,y,w,51);
        bool hover=r.Contains(Event.current.mousePosition);
        RectFill(x,y,w,51,hover?ice:main?gold:new Color(.14f,.22f,.28f,.94f));
        Text(x+18,y+9,w-20,s,19,hover||main?ink:white,false,true);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Bar(float x,float y,float w,float h,float f,Color c)
    {
        RectFill(x,y,w,h,new Color(.04f,.07f,.1f,.7f));RectFill(x,y,w*Mathf.Clamp01(f),h,c);
    }
    void Options(float x,float y)
    {
        Text(x,y,150,"鼠标灵敏度",16,muted);
        g.sensitivity=GUI.HorizontalSlider(new Rect(x+147,y+8,235,20),g.sensitivity,.5f,5);
        Text(x,y+44,150,"主音量",16,muted);
        AudioListener.volume=g.volume=GUI.HorizontalSlider(new Rect(x+147,y+52,235,20),g.volume,0,1);
    }
    void Menu()
    {
        RectFill(0,0,W,H,new Color(.01f,.04f,.08f,.18f));
        RectFill(0,0,520,H,new Color(.019f,.05f,.078f,.94f));
        RectFill(0,0,6,H,gold);
        float x=56;
        Text(x,61,430,"O P E R A T I O N     /     0 2",17,ice,false,true);
        Text(x,99,450,"防  波  堤",63,white,false,true);
        Text(x,199,430,"B R E A K W A T E R",26,gold,false,true);
        RectFill(x,280,390,1,new Color(.4f,.52f,.6f,.6f));
        if(help)
        {
            string[] lines={"WASD   移动       Shift   冲刺       空格   跳跃","C   蹲伏          左 Alt   闪避          Q   换肩","左键   射击       右键   瞄准         B   切换射击","R  换弹     G  手雷     H  医疗包     V  近战","E  启动或撤离     Tab  地图     1 / 2  换枪","走近蓝色补给箱自动拾取，命中头部伤害翻倍。","在橙色圈内完成上传并清理敌人后选择强化。"};
            for(int i=0;i<lines.Length;i++)Text(x,310+i*42,444,lines[i],16,i>4?ice:white);
            if(Button(x,657,390,"返回"))help=false;
            return;
        }
        if(g.mode==RaidGame.Mode.Brief)
        {
            Text(x,305,425,"启动三座中继站，击败巢母，从北门撤离。",18,white);
            Text(x,347,425,"行动难度     /     "+difficulty[g.difficulty],16,ice);
            if(Button(x,405,390,"01     开始行动                         ENTER",true)){g.SavePrefs();g.Begin(false);}
            if(Button(x,467,390,"02     无尽防守")){g.SavePrefs();g.Begin(true);}
            if(Button(x,529,190,"难度     "+difficulty[g.difficulty]))g.difficulty=(g.difficulty+1)%3;
            if(Button(x+200,529,190,"操作指南"))help=true;
            Options(x,614);
            if(Button(x,723,390,"退出游戏"))Application.Quit();
        }
        else
        {
            bool paused=g.mode==RaidGame.Mode.Pause;
            string title=paused?"行动暂停":g.mode==RaidGame.Mode.Won?"撤离成功":"行动结束";
            Text(x,304,410,title,30,white,false,true);
            Text(x,363,442,$"击杀  {g.kills}      得分  {g.score}      最高  {g.best}",19,gold);
            Text(x,400,442,$"波次  {g.wave}     用时  {Timer()}     命中率  {(g.shots==0?0:100*g.hits/g.shots)}%",16,muted);
            if(paused)
            {
                Options(x,445);
                if(Button(x,554,390,"继续行动",true)){g.SavePrefs();g.Switch(RaidGame.Mode.Live);}
            }
            if(Button(x,616,390,"重新部署",!paused))g.Restart(true);
            if(Button(x,678,190,"主菜单"))g.Restart(false);
            if(Button(x+200,678,190,"操作指南"))help=true;
        }
    }
    string Timer() => $"{(int)g.clock/60:00}:{(int)g.clock%60:00}";
    void Upgrade()
    {
        RectFill(0,0,W,H,new Color(.012f,.04f,.064f,.89f));
        Text(0,204,W,"区域肃清    /    选择强化",36,white,true,true);
        Text(0,282,W,"补充弹药和生命，继续下一阶段",18,ice,true);
        string[] headers={"穿甲弹","复合装甲","扩容弹匣"};
        string[] detail={"武器伤害 +27%","生命上限 +35 并回满","弹匣 +12 / +3，换弹耗时 -20%"};
        for(int i=0;i<3;i++)
        {
            float x=X-465+i*318;
            RectFill(x,370,295,190,ink);RectFill(x,370,295,4,ice);
            Text(x+22,392,280,headers[i],26,white,false,true);
            Text(x+22,448,280,detail[i],17,muted);
            if(Button(x,509,295,"装备   /   0"+(i+1),true))g.Choose(i);
        }
    }
    Vector2 ScreenPoint(Vector3 pos)
    {
        var pt=p.view.WorldToViewportPoint(pos);
        return new Vector2(pt.x*W,(1-pt.y)*H);
    }
    void Marker(Vector3 pos,string text,Color c,bool edge)
    {
        Vector3 v=p.view.WorldToViewportPoint(pos);
        Vector2 a=ScreenPoint(pos);
        if(v.z<=0)
        {
            if(!edge)return;
            a.x=a.x>X?25:W-25;a.y=Y;
        }
        if(edge){a.x=Mathf.Clamp(a.x,96,W-96);a.y=Mathf.Clamp(a.y,140,H-155);}
        Text(a.x-90,a.y-28,180,text,16,c,true,true);
        Text(a.x-18,a.y-8,36,"◇",25,c,true,true);
    }
    void Map(bool large)
    {
        float s=large?600:172,x=large?X-300:W-205,y=large?Y-300:29;
        RectFill(x,y,s,s,ink);RectFill(x,y,s,2,ice);
        float unit=s/112;
        void Spot(Vector3 v,Color c,float r)
        {
            RectFill(x+s*.5f+v.x*unit-r,y+s*.5f-(v.z-5)*unit-r,r*2,r*2,c);
        }
        for(int i=1;i<4;i++){RectFill(x+i*s/4,y,1,s,new Color(1,1,1,.1f));RectFill(x,y+i*s/4,s,1,new Color(1,1,1,.1f));}
        foreach(var t in g.relay)Spot(t.position,new Color(.25f,.32f,.37f),unit*8);
        foreach(var t in g.supply)if(t.gameObject.activeSelf)Spot(t.position,ice,large?5:2);
        foreach(var t in g.Drops)Spot(t.position,ice,large?5:2);
        foreach(var e in g.enemies)Spot(e.transform.position,red,large?6:3);
        if(!g.endless)Spot(g.Goal,gold,large?8:5);
        Spot(p.transform.position,white,large?6:4);
        Spot(p.transform.position+Quaternion.Euler(0,p.yaw,0)*Vector3.forward*(large?3:5),white,2);
        Text(x,y+4,s,"N",13,muted,true);
        if(large)Text(x,y+s+6,s,"白  /  自己       红  /  异形       黄  /  目标       青  /  补给",18,white,true);
    }
    void Play()
    {
        if(Time.time-p.hurtTime<.45f)
        {
            RectFill(0,0,W,H,new Color(.8f,.02f,0,.22f*(1-(Time.time-p.hurtTime)/.45f)));
            var m=GUI.matrix;GUIUtility.RotateAroundPivot(p.direction,new Vector2(X,Y));
            RectFill(X-45,Y-108,90,7,red);GUI.matrix=m;
        }
        if(!g.endless)Marker(g.Goal+Vector3.up*1.3f,$"{(int)Vector3.Distance(p.transform.position,g.Goal)} m",gold,true);
        foreach(var t in g.supply)if(t.gameObject.activeSelf && Vector3.Distance(t.position,p.transform.position)<22)
            Marker(t.position+Vector3.up,"补给",ice,false);
        foreach(var e in g.enemies)
        {
            Vector3 v=e.Head+Vector3.up*(e.kind==3?1.1f:.68f);
            if(p.view.WorldToViewportPoint(v).z<0 || Physics.Linecast(p.view.transform.position,v,1<<8))continue;
            var a=ScreenPoint(v);
            Text(a.x-55,a.y-25,110,names[e.kind],14,white,true);
            Bar(a.x-40,a.y,80,5,e.hp/e.maxHp,red);
        }
        foreach(var t in g.numbers)
        {
            float age=Time.time-t.start;
            if(t.value==null||age>.6f)continue;
            var a=ScreenPoint(t.pos);
            Text(a.x-5,a.y-42-age*65,80,t.value,t.crit?25:20,t.crit?gold:white,true,true);
        }
        RectFill(31,29,357,98,ink);RectFill(31,29,4,98,gold);
        Text(52,39,325,g.endless?"无尽防守    /    生存":sites[g.stage],20,white,false,true);
        Text(52,80,330,$"波次  {g.wave:00}      敌人  {g.enemies.Count:00}      积分  {g.score}     {Timer()}",15,ice);
        if(!g.endless && g.engaged)Bar(31,122,357,5,g.upload,gold);
        if(!g.endless)
        {
            var task=g.engaged?(g.upload>=1?"消灭剩余异形":g.InRange?"保持在圈内   /   上传 "+(int)(g.upload*100)+"%":"返回标记圈继续上传"):
                g.InRange?(g.stage==3?"[ E ]  确认撤离":"[ E ]  启动中继"):"前往目标位置";
            Text(35,139,425,task,18,gold,false,true);
        }
        if(Time.time<g.noticeUntil)Text(0,88,W,g.notice,19,white,true,true);
        float gap=(p.shotgun?20:5)+p.spread*4;
        Color cross=Time.time-p.hitTime<.14f?red:white;
        RectFill(X-1,Y-1,3,3,cross);RectFill(X-gap-9,Y,9,2,cross);RectFill(X+gap,Y,9,2,cross);
        RectFill(X,Y-gap-9,2,9,cross);RectFill(X,Y+gap,2,9,cross);
        if(p.ReloadProgress>=0){Bar(X-60,Y+53,120,4,p.ReloadProgress,gold);Text(X-60,Y+60,120,"换弹中",15,white,true);}
        RectFill(32,H-119,333,88,ink);
        Text(50,H-111,320,$"HP  {(int)p.hp} / {p.maxHp}       H  医疗  {p.meds}       G  雷  {p.grenades}",17,white);
        Bar(50,H-73,296,13,p.hp/p.maxHp,p.hp<30?red:ice);
        Bar(50,H-52,296,4,p.stamina/100,gold);
        RectFill(W-288,H-119,256,88,ink);
        Text(W-270,H-115,190,p.shotgun?"S8    /    霰弹枪":"M4    /    "+(p.burst?"三连发":"全自动"),16,ice);
        Text(W-270,H-90,225,$"{p.rounds:00}   /   {p.reserve:000}",32,p.rounds<6?gold:white,false,true);
        if(g.clock<18)Text(0,H-76,W,"右键瞄准    左键射击    R 换弹    1 / 2 换枪    Tab 地图    Esc 暂停",16,white,true);
        Map(Input.GetKey(KeyCode.Tab));
    }

    void OnGUI()
    {
        if(label==null)label=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),wordWrap=false};
        W=Mathf.Max(1000,810f*Screen.width/Screen.height);
        H=W*Screen.height/Screen.width;
        X=W/2;Y=H/2;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*(Screen.width/W));
        if(g.Playing){help=false;if(Event.current.type==EventType.Repaint)Play();}
        else if(g.mode==RaidGame.Mode.Upgrade)Upgrade();
        else Menu();
    }
}
