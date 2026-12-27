using UnityEngine;

public class RaidHUD : MonoBehaviour
{
    RaidGame g;
    RaidPlayer p;
    Font font, digits;
    GUIStyle label;
    Texture2D atlas, coast;
    float W,H,X,Y;
    bool help, confirm, viewingMap;
    public bool ShowingDialog => help || confirm || viewingMap;
    public void CloseDialog()
    {
        help=false;
        confirm=false;
        viewingMap=false;
    }
    static readonly Color ice=new Color32(136,229,255,255), gold=new Color32(255,187,96,255),
        white=new Color32(241,248,250,255), muted=new Color32(183,204,214,255),
        red=new Color32(255,113,102,255), mint=new Color32(151,248,201,255),
        ink=new Color32(8,25,33,232), line=new Color32(136,229,255,91);
    static readonly string[] difficulty={"新兵","老兵","精英"};
    static readonly string[] sites={"西区装配车间","中央高架平台","东区检修大厅","北侧撤离点"};
    static readonly string[] names={"猎手","射手","重甲","巢母"};
    static readonly string[] keys={"W A S D","Shift","Space","C","Alt","Q","左键","右键","R","B","1 / 2","V","G","H","E","Tab","Esc","滚轮"};
    static readonly string[] actions={"移动","冲刺","跳跃","蹲伏","闪避","左右换肩","射击","瞄准","换弹","切换射击模式","切换枪械","近战","投掷手雷","使用医疗包","启动中继或撤离","战术地图","暂停","切换枪械"};
    static readonly string[] upgrades={"穿甲弹","复合装甲","扩容弹匣"};
    static readonly string[] effects={"武器伤害提高 27%","生命上限增加 35 并回满","弹匣 +12 / +3，换弹耗时减少 20%"};

    void Awake()
    {
        g=GetComponent<RaidGame>();
        p=g.player;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Arial"},26);
        digits=Font.CreateDynamicFontFromOSFont("Consolas",32);
        atlas=Resources.Load<Texture2D>("Breakwater/Instruments");
        coast=Resources.Load<Texture2D>("Breakwater/Coast");
    }

    void RectFill(float x,float y,float width,float height,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    void Sprite(float x,float y,float width,float height,int u,int v,int sw,int sh,Color tint)
    {
        GUI.color=tint;
        GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),atlas,
            new Rect(u/2000f,1-(v+sh)/900f,sw/2000f,sh/900f));
        GUI.color=Color.white;
    }

    // 2x SVG atlas. The upper rows contain isolated icons on a 400 by 220 grid.
    static readonly int[] widths={70,32,26,30,157,96,98,100,28,26};
    static readonly int[] heights={48,32,26,32,36,100,102,104,28,26};
    void Icon(int i,float x,float y,float scale=1,Color? tint=null)
    {
        int width=widths[i],height=heights[i];
        Sprite(x,y,width*scale,height*scale,i%5*400+6,i/5*220+6,width*2,height*2,tint??Color.white);
    }
    void Fade(float x,float y,float width,float height) =>
        Sprite(x,y,width,height,441,441,797,276,Color.white);
    void Ticks(float x,float y,float width) =>
        Sprite(x,y,width,13,440,740,958,26,Color.white);

    void Text(float x,float y,float width,string value,int size,Color color,bool center=false,bool bold=false,bool numeric=false)
    {
        label.font=numeric?digits:font;
        label.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
        label.fontSize=size;
        label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        var area=new Rect(x,y,width,size*1.6f);
        if(color!=ink)
        {
            label.normal.textColor=new Color(0,0,0,.72f);
            GUI.Label(new Rect(x+1,y+2,width,area.height),value,label);
        }
        label.normal.textColor=color;
        GUI.Label(area,value,label);
    }

    bool Button(float x,float y,float width,string title,bool primary=false)
    {
        var area=new Rect(x,y,width,64);
        bool hover=area.Contains(Event.current.mousePosition);
        bool lit=primary||hover;
        var fg=lit?ink:white;
        RectFill(x,y,width,64,hover?white:primary?ice:ink);
        RectFill(x,y,3,64,ice);
        RectFill(x,y+63,width,1,line);
        Text(x+24,y+11,width-65,title,24,fg);
        Text(x+width-44,y+3,36,"›",32,fg);
        return GUI.Button(area,GUIContent.none,GUIStyle.none);
    }

    void Bar(float x,float y,float width,float height,float fraction,Color color)
    {
        RectFill(x,y,width,height,ink);
        RectFill(x,y,width*Mathf.Clamp01(fraction),height,color);
    }

    void Heading(string title,string id)
    {
        Icon(0,76,64,.85f);
        Text(162,70,690,"BREAKWATER    /    "+id,22,ice,false,false,true);
        Text(76,124,W-152,title,54,white);
        RectFill(76,240,W-152,1,line);
        Ticks(W-400,218,324);
    }

    void Slider(float x,float y,string title,ref float value,float min,float max)
    {
        Text(x,y,230,title,22,muted);
        Text(x+309,y,100,max==1?value.ToString("P0"):value.ToString("0.0"),22,ice);
        value=GUI.HorizontalSlider(new Rect(x,y+44,392,28),value,min,max,GUIStyle.none,GUI.skin.horizontalSliderThumb);
        float length=Mathf.InverseLerp(min,max,value)*390;
        RectFill(x,y+56,390,3,line);
        RectFill(x,y+56,length,3,ice);
        RectFill(x+length-3,y+46,6,23,white);
    }
    void Options(float x,float y)
    {
        Slider(x,y,"鼠标灵敏度",ref g.sensitivity,.5f,5);
        Slider(x,y+92,"主音量",ref g.volume,0,1);
        AudioListener.volume=g.volume;
    }

    string Timer() => $"{(int)g.clock/60:00}:{(int)g.clock%60:00}";

    void Home()
    {
        GUI.DrawTexture(new Rect(0,0,W,H),coast,ScaleMode.ScaleAndCrop);
        Fade(0,0,920,H);
        Icon(0,116,103);
        Text(210,110,550,"C O A S T A L   D E F E N C E",20,ice);
        Text(107,174,660,"防 波 堤",100,white,false,true);
        Text(116,333,680,"B R E A K W A T E R",39,ice);
        Ticks(117,435,450);
        if(Button(116,486,450,"开始行动",true)){g.SavePrefs();g.Begin(false);}
        if(Button(116,568,450,"无尽防守")){g.SavePrefs();g.Begin(true);}
        if(Button(116,650,450,"操作指南"))help=true;
        if(Button(116,732,450,"退出游戏"))Application.Quit();
        if(Button(116,846,450,"行动难度             "+difficulty[g.difficulty]))g.difficulty=(g.difficulty+1)%3;
        Text(116,957,760,"重启三座中继站，从北门撤离。",23,white);
        RectFill(W-544,H-254,472,200,ink);
        Options(W-504,H-235);
    }

    void Guide()
    {
        RectFill(0,0,W,H,ink);
        Heading("操作指南","CONTROLS");
        float column=(W-152)/3;
        for(int i=0;i<keys.Length;i++)
        {
            float x=76+i/6*column,y=310+i%6*88;
            RectFill(x,y,column-42,1,line);
            Text(x+12,y+22,155,keys[i],24,ice);
            Text(x+164,y+22,column-170,actions[i],23,white);
        }
        if(Button(76,922,280,"返回",true))help=false;
    }

    void Pause()
    {
        RectFill(0,0,W,H,ink);
        Heading("行动暂停","PAUSED");
        if(confirm)
        {
            Text(100,375,910,"重新部署将清空本局进度",36,white);
            if(Button(100,505,340,"取消",true))confirm=false;
            if(Button(465,505,340,"重新部署"))g.Restart(true);
            return;
        }
        if(Button(100,336,456,"继续行动",true)){g.SavePrefs();g.Switch(RaidGame.Mode.Live);}
        if(Button(100,430,456,"重新部署"))confirm=true;
        if(Button(100,524,456,"操作指南"))help=true;
        if(Button(100,618,456,"战术地图"))viewingMap=true;
        if(Button(100,712,456,"返回主菜单"))g.Restart(false);
        Text(X,320,550,g.endless?"无尽防守":sites[g.stage],38,white);
        Text(X,405,570,$"第 {g.wave} 波     敌人  {g.enemies.Count:00}      {Timer()}",24,ice);
        Options(X,505);
    }

    void Result()
    {
        bool won=g.mode==RaidGame.Mode.Won;
        GUI.DrawTexture(new Rect(0,0,W,H),coast,ScaleMode.ScaleAndCrop);
        Fade(0,0,W*.86f,H);
        Heading(won?"撤离成功":"行动失败","AFTER ACTION");
        Text(80,316,380,"行动得分",24,muted);
        Text(72,359,900,g.score.ToString("000 000"),112,won?mint:red,false,false,true);
        Text(81,536,500,$"个人最高   {g.best}",22,ice);
        void Stat(int i,string title,string value)
        {
            float x=80+i*250;
            RectFill(x,625,210,1,line);
            Text(x,642,210,title,22,muted);
            Text(x,692,210,value,40,white,false,false,true);
        }
        Stat(0,g.endless?"波次":"中继站",g.endless?g.wave.ToString():$"{g.stage:00} / 03");
        Stat(1,"击杀",g.kills.ToString());
        Stat(2,"命中率",(g.shots==0?0:100*g.hits/g.shots)+"%");
        Stat(3,"行动时间",Timer());
        if(Button(80,875,420,"重新部署",true))g.Restart(true);
        if(Button(524,875,420,"返回主菜单"))g.Restart(false);
    }

    void Upgrade()
    {
        RectFill(0,0,W,H,ink);
        Heading("选择强化","FIELD UPGRADES");
        Text(76,263,980,"区域已肃清    /    选择一项，本次行动持续生效",22,muted);
        float width=(W-220)/3;
        for(int i=0;i<3;i++)
        {
            float x=76+i*(width+34);
            bool active=new Rect(x,372,width,480).Contains(Event.current.mousePosition);
            RectFill(x,372,width,480,active?new Color32(18,56,73,245):ink);
            RectFill(x,372,width,active?4:1,ice);
            Icon(5+i,x+width/2-48,439);
            Text(x,576,width,upgrades[i],34,white,true);
            Text(x,660,width,effects[i],21,muted,true);
            if(Button(x,788,width,"装备",active||i==0))g.Choose(i);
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
        if(!edge && (a.x<65 || a.x>W-65 || a.y<140 || a.y>H-175))return;
        if(edge){a.x=Mathf.Clamp(a.x,96,W-96);a.y=Mathf.Clamp(a.y,140,H-155);}
        Text(a.x-90,a.y-28,180,text,16,c,true,true);
        Icon(edge?1:2,a.x-14,a.y-1,.93f);
    }
    void Play()
    {
        if(Time.time-p.hurtTime<.45f)
        {
            RectFill(0,0,W,H,new Color(.8f,.02f,0,.22f*(1-(Time.time-p.hurtTime)/.45f)));
            var m=GUI.matrix;GUIUtility.RotateAroundPivot(p.direction,new Vector2(X,Y));
            RectFill(X-45,Y-108,90,7,red);GUI.matrix=m;
        }
        if(!g.endless)Marker(g.Goal+Vector3.up*1.3f,g.InRange&&!g.engaged?(g.stage==3?"[ E ] 撤离":"[ E ] 启动中继"):$"{(int)Vector3.Distance(p.transform.position,g.Goal)} m",gold,true);
        foreach(var t in g.supply)if(t.gameObject.activeSelf && Vector3.Distance(t.position,p.transform.position)<22)
            Marker(t.position+Vector3.up,"补给",ice,false);
        foreach(var e in g.enemies)
        {
            Vector3 v=e.Head+Vector3.up*(e.kind==3?1.1f:.68f);
            if(p.view.WorldToViewportPoint(v).z<0 || Physics.Linecast(p.view.transform.position,v,1<<8))continue;
            var a=ScreenPoint(v);
            if(a.x<60 || a.x>W-60 || a.y<95 || a.y>H-168)continue;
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
        float gap=(p.shotgun?20:5)+p.spread*4;
        Color cross=Time.time-p.hitTime<.14f?red:white;
        RectFill(X-1,Y-1,3,3,cross);RectFill(X-gap-9,Y,9,2,cross);RectFill(X+gap,Y,9,2,cross);
        RectFill(X,Y-gap-9,2,9,cross);RectFill(X,Y+gap,2,9,cross);
        if(p.ReloadProgress>=0)
        {
            for(int i=0;i<44;i++)
            {
                float angle=i*Mathf.PI/22;
                RectFill(X+44*Mathf.Cos(angle-1.57f),Y+44*Mathf.Sin(angle-1.57f),4,4,i<44*p.ReloadProgress?gold:line);
            }
        }
        Mission();
        Status();
        Map(false);
    }
    void Map(bool large)
    {
        float size=large?710:208;
        float x=large?90:W-280,y=large?286:54;
        float unit=size/112;
        if(large)
        {
            RectFill(0,0,W,H,ink);
            Heading("战术地图","TACTICAL MAP");
            RectFill(x,y,size,size,ink);
            for(int n=0;n<=16;n++)
            {
                RectFill(x+n*size/16,y,1,size,line);
                RectFill(x,y+n*size/16,size,1,line);
            }
            float tx=850+(W-1400)*.25f;
            Icon(1,tx,361);
            Text(tx+56,349,485,g.endless?"无尽防守":sites[g.stage],35,white);
            Text(tx,446,540,g.endless?"清理当前波次的异形。":g.stage==3?"前往北侧出口撤离。":g.stage==1?"从南侧或北侧楼梯前往二层。":"进入厂房并启动中继站。",22,muted);
            Ticks(tx,542,420);
            for(int i=0;i<4;i++)
            {
                bool current=i==g.stage&&!g.endless;
                Text(tx,602+i*66,375,$"{i+1:00}    {sites[i]}",23,current?gold:white);
                if(!g.endless)Text(tx+315,602+i*66,130,current?"追踪中":i<g.stage?"已完成":"待开启",22,current?gold:i<g.stage?mint:muted);
            }
            Text(tx,914,490,"白色  自己     红色  异形     青色  补给",22,white);
        }
        else Sprite(x,y,size,size,0,440,416,416,Color.white);

        Vector2 Project(Vector3 pos) => new Vector2(x+size*.5f+pos.x*unit,y+size*.5f-(pos.z-5)*unit);
        for(int i=0;i<3;i++)
        {
            var v=Project(g.relay[i].position);
            float h=i==1?6:12;
            RectFill(v.x-unit*10,v.y-unit*h,20*unit,2*h*unit,new Color(.45f,.72f,.8f,.24f));
            if(large)Text(v.x-30,v.y-49,60,$"{i+1:00}",20,white,true);
        }
        var middle=Project(g.relay[1].position);
        RectFill(middle.x-unit*3,middle.y-unit*13,unit*6,unit*27,line);
        void Point(Vector3 pos,int id,float scale,Color tint)
        {
            Vector2 q=Project(pos);
            if(large)scale*=1.7f;
            Icon(id,q.x-widths[id]*scale/2,q.y-heights[id]*scale/2,scale,tint);
        }
        foreach(var t in g.supply)if(t.gameObject.activeSelf)Point(t.position,2,.42f,Color.white);
        foreach(var t in g.Drops)Point(t.position,2,.42f,Color.white);
        foreach(var e in g.enemies)Point(e.transform.position,8,.43f,red);
        if(!g.endless)Point(g.Goal,1,.72f,Color.white);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(p.yaw,Project(p.transform.position));
        Point(p.transform.position,9,.78f,Color.white);
        GUI.matrix=matrix;
        Text(x,y,size,"N",18,white,true);
    }

    void Status()
    {
        float y=H-165;
        Fade(72,y,400,111);
        RectFill(72,y,2,68,ice);
        Icon(2,89,y+16);
        Text(128,y+1,73,Mathf.CeilToInt(p.hp).ToString(),34,p.hp<30?red:white,false,false,true);
        Text(200,y+12,85,"/ "+p.maxHp,20,muted);
        Icon(2,287,y+18,.82f);
        Text(317,y+10,50,p.meds.ToString("00"),23,white);
        Icon(3,364,y+13,.87f);
        Text(397,y+10,50,p.grenades.ToString("00"),23,white);
        if(p.hp<30)Text(87,y-45,240,"!   生命值过低",22,red);
        for(int i=0;i<25;i++)
            RectFill(88+i*13,y+56,11,9,i<p.hp/p.maxHp*25?(p.hp<30?red:ice):line);
        Bar(88,y+82,322,4,p.stamina/100,white);
        Ticks(88,y+95,322);

        float x=W-412;
        RectFill(x,y,340,111,new Color(.03f,.09f,.13f,.82f));
        RectFill(x+338,y,2,70,ice);
        Icon(4,x+18,y+15,.8f);
        Text(x+18,y+51,171,p.shotgun?"S8   霰弹枪":p.burst?"M4   三连发":"M4   全自动",21,ice);
        Color ammo=p.rounds==0?red:p.rounds<6?gold:white;
        Text(x+167,y+1,88,p.rounds.ToString("00"),56,ammo,true,false,true);
        Text(x+254,y+39,85,"/ "+p.reserve,22,muted,false,false,true);
        if(p.rounds==0)Text(x+257,y+9,80,"空仓",19,red);
        float step=304f/p.capacity;
        for(int i=0;i<p.capacity;i++)
            RectFill(x+18+i*step,y+89,step*.73f,i%5==0?12:7,i<p.rounds?ammo:line);
    }

    void Mission()
    {
        Fade(72,54,530,143);
        RectFill(72,54,3,128,ice);
        Icon(1,94,71,.75f);
        string phase=g.endless?"无尽防守":g.stage==3?"北侧撤离":$"中继站   {g.stage+1:00}   /   03";
        Text(134,63,385,phase,21,ice);
        Text(94,99,475,g.endless?"消灭本波异形":sites[g.stage],30,white,false,true);
        Text(94,144,480,$"第 {g.wave} 波     敌人  {g.enemies.Count:00}     {Timer()}     积分  {g.score}",20,muted);
        if(!g.endless && g.engaged)
        {
            Bar(94,191,368,5,g.upload,gold);
            Text(94,204,470,g.upload>=1?"清除剩余异形":g.InRange?$"正在上传   {g.upload:P0}":"上传暂停 · 返回标记圈",22,gold);
        }
        Ticks(X-174,54,348);
        Text(X-120,74,240,$"{Mathf.Repeat(p.yaw,360):000}°",22,white,true);
        if(Time.time<g.noticeUntil)
        {
            RectFill(W-565,286,493,52,ink);
            Text(W-555,294,473,g.notice,20,white,true);
        }
    }

    void OnGUI()
    {
        if(label==null)label=new GUIStyle(GUI.skin.label){padding=new RectOffset(),wordWrap=false};
        float scale=Mathf.Min(Screen.width/1400f,Screen.height/1080f);
        if(scale<=0)return;
        W=Screen.width/scale;H=Screen.height/scale;X=W/2;Y=H/2;
        Matrix4x4 matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(g.Playing)
        {
            CloseDialog();
            if(Event.current.type==EventType.Repaint)
            {
                if(Input.GetKey(KeyCode.Tab))Map(true);
                else Play();
            }
        }
        else if(viewingMap)
        {
            Map(true);
            if(Button(W-355,142,270,"返回"))viewingMap=false;
        }
        else if(help)Guide();
        else if(g.mode==RaidGame.Mode.Brief)Home();
        else if(g.mode==RaidGame.Mode.Pause)Pause();
        else if(g.mode==RaidGame.Mode.Upgrade)Upgrade();
        else Result();
        GUI.matrix=matrix;
    }
}
