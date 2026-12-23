using UnityEngine;
using static Forge;
using static UnityEngine.Mathf;
using System.Collections.Generic;

public partial class AirRail {
    // Unified sci-fi palette: #101C29 / #32E6DC / #FF8533 / #EAF4FA / #F34D55
    const int White=0xeaf4fa, Night=0x101c29, Teal=0x32e6dc, Sub=0xa9c0d1, Orange=0xff8533, Danger=0xf34d55;
    const TextAnchor L=TextAnchor.MiddleLeft,C=TextAnchor.MiddleCenter,H=TextAnchor.MiddleRight;
    string loginName="",password="",hint="";
    bool register,hideUI;
    GUIStyle label,edit;
    Texture2D shade;
    float sw,sh;
    void Style(){
        if(label!=null)return;
        label=new GUIStyle(GUI.skin.label){font=font,padding=new RectOffset(),richText=false,wordWrap=false};
        edit=new GUIStyle(label){fontSize=23,alignment=L,clipping=TextClipping.Clip};
        edit.normal.textColor=edit.focused.textColor=edit.hover.textColor=edit.active.textColor=RGB(White);
        GUI.skin.settings.cursorColor=RGB(Teal);GUI.skin.settings.selectionColor=new Color(.07f,.45f,.6f);
        shade=new Texture2D(2,128,TextureFormat.RGBA32,false);shade.wrapMode=TextureWrapMode.Clamp;
        for(int i=0;i<128;i++)for(int x=0;x<2;x++)shade.SetPixel(x,i,new Color(.007f,.045f,.095f,Pow(1-i/127f,1.6f)*.97f));
        shade.Apply();
    }
    static Color Ink(int c,float a=1){Color k=RGB(c);k.a=a;return k;}
    void Fill(float x,float y,float w,float h,int col,float a=1){
        if(w<=0||h<=0)return;GUI.color=Ink(col,a);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Txt(string s,float x,float y,float w,int size=18,int col=White,TextAnchor align=L,bool bold=false,float ht=0){
        label.alignment=align;label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        label.normal.textColor=Ink(col);GUI.Label(new Rect(x,y,w,ht==0?size*1.68f:ht),s,label);
    }
    void Pivot(float degrees,Vector2 at){
        Vector3 c=at;
        GUI.matrix=GUI.matrix*Matrix4x4.TRS(c,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.Translate(-c);
    }
    void Stroke(float x,float y,float xx,float yy,float thick,int color,float alpha=1){
        var old=GUI.matrix;Pivot(Atan2(yy-y,xx-x)*Rad2Deg,new Vector2(x,y));
        Fill(x,y-thick/2,Sqrt((xx-x)*(xx-x)+(yy-y)*(yy-y)),thick,color,alpha);GUI.matrix=old;
    }
    void Edge(float x,float y,float w,float h,float t,int c){
        float n=Min(18,w*.22f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
            float a=x+i*w/2,b=y+j*h/2;Stroke(a,b,a-i*n,b,t,c);Stroke(a,b,a,b-j*n,t,c);
        }
    }
    bool Button(string title,float x,float y,float w,float h,bool primary=false){
        var r=new Rect(x,y,w,h);bool hover=r.Contains(Event.current.mousePosition);
        Fill(x,y,w,h,primary?(hover?White:Teal):(hover?0x345266:0x213848),.99f);
        Txt(title,x+18,y,w-36,19,primary?Night:White,L,true,h);
        Txt(primary?"›":"→",x+w-54,y,32,26,primary?Night:Teal,H,true,h);
        bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
        if(clicked)Play("ui_click",.45f);
        return clicked;
    }
    void OnGUI(){
        if(Arg("-survey")||!cam||hideUI)return;
        float scale=Min(Screen.width/1600f,Screen.height/900f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        sw=Screen.width/scale;sh=Screen.height/scale;Style();
        if(IsGame){HUD();if(paused)Menu();else if(!running&&(showMap||(!auto&&Input.GetKey(KeyCode.Tab))))CampusMap();}
        else Terminal();
    }
    void Emblem(float x,float y){
        Stroke(x,y+40,x+24,y,7,Teal);Stroke(x+24,y,x+48,y+40,7,White);
        Stroke(x+13,y+40,x+25,y+20,5,White);Stroke(x+25,y+20,x+34,y+35,5,Teal);
    }
    void Terminal(){
        GUI.DrawTexture(new Rect(0,sh-570,sw,570),shade);
        Fill(0,0,sw,sh,Night,.072f);
        Fill(45,42,290,74,Night,.94f);Emblem(63,59);
        Txt("JXUT    /    AIR RAIL",131,54,196,19,White,L,true);
        Txt("南昌     ·     校园立体机动演练",132,85,190,13,Teal);
        float x=sw-532,y=sh/2-306;
        Fill(x,y,470,612,Night,.957f);Fill(x,y,138,5,Teal);Fill(x+144,y,24,5,Orange);
        Txt("江科·空轨",62,sh-251,780,89,White,L,true);
        Fill(68,sh-101,38,4,Teal);Txt("求真湖    /    蓝天阁      +      机动训练场",120,sh-121,600,22,White);
        Txt("地图数据 © OpenStreetMap contributors    ·    openstreetmap.org/copyright    ·    ODbL 1.0",68,sh-48,900,14,Sub);
        Txt("肖铭科    /    FPS JK TEST",sw-486,sh-50,420,15,White,H,true);
        x+=44;
        if(scene=="Debrief"){
            Txt("03    /    AFTER ACTION",x,y+34,360,17,win?Teal:Danger,L,true);
            Txt(win?"演练通过":"演练失败",x,y+76,375,46,White,L,true);
            Txt("驾驶员    "+user,x,y+167,376,20,Sub);
            string[] names={"击落数量","演练用时","射击命中率"};
            string[] nums={finalKills+"  /  "+finalTotalGoal,ClockText(finalTime),Percent(finalHits,finalShots)};
            for(int i=0;i<3;i++){
                float line=y+225+i*58;Fill(x,line,382,1,Sub,.3f);
                Txt(names[i],x,line,200,19,Sub,L,false,56);
                Txt(nums[i],x+190,line,192,26,White,H,true,56);
            }
            if(Button("再来一局      [ R ]",x,y+438,382,60,true))Retry(false);
            if(Button("退出登录",x,y+512,382,56))Logout();
            return;
        }
        Txt("01    /    PILOT ACCESS",x,y+33,373,17,Teal,L,true);
        Txt(register?"创建飞行档案":"驾驶员登录",x,y+73,372,40,White,L,true);
        Txt("账号",x,y+168,370,17,Sub);
        Txt("密码",x,y+274,370,17,Sub);
        Field("pilot",ref loginName,x,y+203,false);
        Field("code",ref password,x,y+309,true);
        Txt(hint==""?(register?"使用课堂演示密码，至少 6 位":"档案仅保存在本机"):hint,x,y+373,395,16,hint==""?Sub:Orange);
        bool enter=Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter);
        if(Button(register?"注册并进入校园":"进入校园",x,y+426,382,61,true)||enter){
            if(enter)Event.current.Use();
            Submit();
        }
        if(Button(register?"已有账号，返回登录":"首次使用，创建账号",x,y+501,382,53)){
            register=!register;hint="";password="";GUI.FocusControl("pilot");
        }
        if(GUI.Button(new Rect(x,y+563,382,35),GUIContent.none,GUIStyle.none))Application.Quit();
        Txt("退出游戏",x,y+565,382,16,Sub,C);
    }
    void Field(string id,ref string s,float x,float y,bool hide){
        Fill(x,y,382,54,0x1a3244);Fill(x,y+52,382,2,GUI.GetNameOfFocusedControl()==id?Teal:0x3a5669);
        GUI.SetNextControlName(id);var r=new Rect(x+12,y+3,358,48);
        s=hide?GUI.PasswordField(r,s,'●',64,edit):GUI.TextField(r,s,18,edit);
    }
    void Submit(){
        hint=PilotStore.Try(loginName,password,register);
        if(hint!="")return;
        user=loginName.Trim();password="";again=false;Change("Campus");
    }
    void Logout(){user="";again=false;Change("Terminal");}
    static string ClockText(float t)=>((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
    static string Percent(int a,int b)=>b==0?"—":RoundToInt(100f*a/b)+"%";
    bool Point(Vector3 pos,out Vector2 p) {
        var r=cam.WorldToViewportPoint(pos);p=new Vector2(r.x*sw,(1-r.y)*sh);
        return r.z>.1f&&r.x>0&&r.x<1&&r.y>0&&r.y<1;
    }
    void HUD(){
        float x=sw*.5f,y=sh*.5f;
        if(riding)Cockpit();
        if(damageFlash>0)Fill(0,0,sw,sh,Danger,damageFlash*.42f);

        // Top-left mission tracker
        Fill(38,33,380,77,Night,.88f);Fill(38,33,5,77,running?Orange:Teal);
        Txt(running?((fastDemo?"快演 ":"演练 ")+wave+"/"+totalWaves+"   ·   击落 "+kills+" / "+totalKillsGoal):"自由探索    /    江西科技学院",56,39,350,20,White,L,true);
        Txt(running?"剩余目标 "+drones.Count+"     用时 "+ClockText(elapsed):"E 开始演练    K 课堂快演    Tab 校园地图",56,76,355,15,Sub);

        // Top-right quick controls
        Fill(sw-289,33,251,50,Night,.86f);
        Txt((mute?"M 开声音":"M 静音")+"   /   ESC 菜单",sw-282,33,237,17,White,C,false,50);

        if(!running){
            Fill(38,114,380,38,Night,.86f);
            Txt("1 正门  2 湖  3 操场  4 图书馆  5 宿舍  T 广场",50,114,362,15,Teal,L,false,38);
        }

        // Boss health bar (top center) if Boss active
        var boss=drones.Find(b=>b.type==BotType.Boss);
        if(boss!=null){
            Fill(x-220,34,440,46,Night,.9f);
            Txt("精英统帅机  ·  ELITE BOSS",x-210,36,420,15,Danger,C,true,22);
            Fill(x-200,62,400,10,0x2c3c4c);
            Fill(x-200,62,400f*Clamp01((float)boss.hp/boss.max),10,Danger);
        }

        // Mobility state badge (Wall-run / Slide / Grapple / ADS)
        string mobState=wallRunning?"WALL-RUN  ·  按空格蹬墙跳":sliding?"SLIDE  ·  滑铲加速中":tether?"GRAPPLE  ·  摆荡牵引中":aiming?"ADS  ·  精确瞄准":"";
        if(mobState!=""){
            Fill(x-150,sh-174,300,32,Night,.88f);
            Fill(x-150,sh-174,4,32,Teal);
            Txt(mobState,x-140,sh-174,284,15,Teal,C,true,32);
        }

        if(!riding){
            if(drones.Exists(b=>b.fixedPoint)&&(Pos-CampusWorld.StartPoint).magnitude<3&&Point(V(-7.45f,4.96f,367),out var bank)){
                Edge(bank.x,bank.y,28,28,3,Orange);
                Fill(bank.x-60,bank.y-55,120,28,Night,.9f);Txt("Q 反弹瞄点",bank.x-60,bank.y-55,120,16,Orange,C,true,28);
            }
            var focus=ClosestHook(out bool isAnchor);
            foreach(var a in CampusWorld.Hooks){
                if((a-Eye).magnitude>75||!Point(a,out var p))continue;
                bool ok=focus.HasValue&&isAnchor&&focus.Value==a;
                float u=ok?13:8;
                var rot=GUI.matrix;Pivot(45,p);
                Fill(p.x-u,p.y-u,2*u,2*u,Night,.79f);
                Edge(p.x,p.y,u*2,u*2,2,Teal);Fill(p.x-3,p.y-3,6,6,Teal);
                GUI.matrix=rot;
                if(ok&&!tether){Fill(p.x-26,p.y+18,52,24,Night,.87f);Txt("右键",p.x-26,p.y+18,52,15,White,C,true,24);}
            }
            // Free-aim surface grapple indicator
            if(focus.HasValue&&!isAnchor&&!tether&&hookCD<=0&&Point(focus.Value,out var gp)){
                Edge(gp.x,gp.y,20,20,2,Teal);
                Txt("右键抓钩",gp.x-34,gp.y+12,68,12,Teal,C,true,18);
            }
            float dockDist=(Pos-walkerPos).magnitude;
            if(mechaUnlocked&&walker.activeSelf&&Point(walkerPos+U*5.4f,out var m)){
                Fill(m.x-72,m.y-17,144,34,Night,.91f);
                Txt(dockDist<6.8f?"E   驾驶机甲":"岩隼  "+RoundToInt(dockDist)+" m",m.x-72,m.y-17,144,17,Teal,C,true,34);
            }
        }

        // Drone world markers & lock-on box
        foreach(var b in drones){
            if(!Point(b.P,out var p)){
                var local=cam.transform.InverseTransformPoint(b.P);
                var angle=Atan2(-local.y,local.x);
                float ax=x+Cos(angle)*x*.77f,ay=y+Sin(angle)*y*.69f;
                var prev=GUI.matrix;Pivot(angle*Rad2Deg,new Vector2(ax,ay));
                Stroke(ax-9,ay-7,ax,ay,4,b.type==BotType.Boss?Danger:Orange);
                Stroke(ax-9,ay+7,ax,ay,4,b.type==BotType.Boss?Danger:Orange);
                GUI.matrix=prev;
                continue;
            }
            bool visible=Visible(b);bool focus=b==locked;
            float width=Clamp(3050/Max(1,(b.P-Eye).magnitude),38,146);
            if(visible){
                float y0=p.y-width*.52f-13;
                int barCol=b.type==BotType.Boss?Danger:(b.type==BotType.Fast?Teal:Orange);
                Fill(p.x-29,y0,58,6,Night);Fill(p.x-28,y0+1,56f*b.hp/b.max,4,barCol);
                if(b.telegraph>0){Fill(p.x-28,y0-20,56,18,Danger,.9f);Txt("蓄能!",p.x-28,y0-20,56,12,White,C,true,18);}
                if(focus){
                    Edge(p.x,p.y,width+8,width*.69f+10,3,locking>=1?Teal:Orange);
                    Fill(p.x-32,p.y+width*.43f,64*locking,4,Teal);
                }
            }else{
                Fill(p.x-30,p.y-12,60,24,Night,.78f);
                Txt("掩体后",p.x-30,p.y-12,60,14,Orange,C,false,24);
            }
        }

        // Dynamic Crosshair
        float spread=(aiming?4f:7f)+recoil*(aiming?4f:8f);
        for(int i=0;i<4;i++){
            var old=GUI.matrix;Pivot(90*i,new Vector2(x,y));
            Fill(x+spread-1,y-2,aiming?8:12,4,Night);Fill(x+spread,y-1,aiming?6:10,2,aiming?Teal:White);
            if(confirm>0)Stroke(x+8,y+8,x+16,y+16,3,Orange);
            GUI.matrix=old;
        }
        Fill(x-2,y-2,4,4,Night);Fill(x-1,y-1,2,2,Teal);

        // Bottom-left Health / Armor panel
        Fill(38,sh-132,312,91,Night,.92f);Fill(38,sh-132,4,91,hp<32?Danger:Teal);
        Txt(riding?"M-03  /  岩隼重装机甲":"P-01  /  立体机动驾驶员",56,sh-118,210,17,Sub);
        Txt(CeilToInt(hp).ToString(),246,sh-129,90,32,hp<32?Danger:White,H,true);
        for(int j=0;j<10;j++){
            Fill(56+27*j,sh-75,24,12,0x2a4457);
            Fill(56+27*j,sh-75,24*Clamp01(hp/(riding?20:10)-j),12,hp<32?Danger:Teal);
        }

        // Bottom-right Weapon / Ammo / Grapple panel
        Fill(sw-372,sh-132,334,91,Night,.92f);
        Fill(sw-42,sh-132,4,91,Orange);
        Txt(riding?"导弹舱 + 双联机炮":"R-07  /  突击步枪",sw-352,sh-123,200,17,Sub);
        Txt(riding?(locking>=1?"已锁定":"寻标中"):(reload>0?"换弹中":(ammo.ToString("00")+" / "+reserveAmmo)),sw-205,sh-130,152,riding?24:28,riding?Teal:White,H,true);
        Txt(riding?"左键导弹 · 右键机炮 · E 退出":"Q 榴弹×"+grenades+"  右键 "+(tether?"牵引":hookCD>0?"冷却":"抓钩")+"  V 开镜",sw-352,sh-85,305,15,Teal);

        if(!riding){
            Fill(sw-252,sh-172,214,34,Night,.88f);
            Txt(overheated?"激光高温":(laserReflecting?"激光反射!":"F 激光"),sw-240,sh-171,94,15,overheated?Danger:(laserReflecting?Teal:White),L,true,32);
            Fill(sw-144,sh-158,96,6,0x344a5c);Fill(sw-144,sh-158,96*(1-heat),6,heat>.7f?Orange:Teal);
        }

        string msg=tipTime>0?tip:!running?"E 开始5阶段演练  ·  K 课堂快速演示  ·  Shift 冲刺 · Ctrl 滑铲 · 靠墙墙跑":"";
        if(msg!=""){
            Fill(x-335,sh-103,670,51,Night,.88f);Fill(x-335,sh-103,4,51,Orange);
            Txt(msg,x-325,sh-103,650,18,White,C,true,51);
        }
        if(!riding&&guide.enabled){Fill(x-69,y+47,138,32,Night,.89f);Txt("松开 Q 发射",x-69,y+47,138,17,Orange,C,true,32);}
    }
    void Cockpit(){
        for(int j=-1;j<=1;j+=2){
            float a=j<0?0:sw;
            Stroke(a,0,a-j*136,sh*.29f,70,Night);Stroke(a-j*136,sh*.29f,a-j*45,sh*.81f,72,Night);
            Stroke(a-j*93,sh*.29f,a,sh*.81f,5,Teal);
            Stroke(a,sh*.79f,a-j*380,sh-12,100,Night);
            Stroke(a,sh*.79f-51,a-j*370,sh-75,6,Orange);
            Stroke(a-j*136,sh*.29f,a-j*45,sh*.81f,39,0x243841);
            Stroke(a-j*136,sh*.29f,a-j*45,sh*.81f,24,0x11232e);
            Fill(j<0?105:sw-165,sh*.29f-28,60,56,Night);
            Fill(j<0?116:sw-154,sh*.29f-18,38,36,0x355063);
            for(int k=-1;k<=1;k++)Fill(j<0?122:sw-148,sh*.29f-2+k*8,26,4,k==1?Orange:Teal);
            Stroke(a,sh*.84f,a-j*327,sh-26,31,0x395461);
            Stroke(a,sh*.84f,a-j*327,sh-26,20,0x172c39);
            for(int k=0;k<16;k++)Fill(j<0?189:sw-209,sh*.5f+(k-8)*15,k%4==0?24:11,2,Teal);
        }
        Fill(sw*.5f-175,0,350,54,Night);Txt("M-03 岩隼  /  导弹与机炮火控",sw*.5f-175,0,350,19,Teal,C,true,54);
        Fill(0,sh-45,sw,45,Night);
        for(int j=-8;j<=8;j++){
            var center=sw/2+j*39;
            Fill(center,sh-40,2,j%3==0?14:7,Sub);
            if(j%3==0)Txt(Repeat(Round(yaw)+j*5,360).ToString("000"),center-24,sh-26,48,13,j==0?Teal:White,C);
        }
        Fill(sw/2-4,sh-45,9,8,Orange);
    }
    void Menu(){
        Fill(0,0,sw,sh,Night,.74f);float x=sw/2-280,y=sh/2-360;
        Fill(x,y,560,720,Night,.97f);Fill(x,y,136,5,Teal);Fill(x+142,y,24,5,Orange);
        x+=36;
        Txt("系统菜单  /  操作与设置",x,y+24,480,30,White,L,true);
        Txt("移动：WASD · Shift 冲刺 · 空格 跳/蹬墙跳 · Ctrl 滑铲",x,y+84,490,16,Sub);
        Txt("武器：左键 射击/导弹 · V/中键 开镜 · R 换弹 · F 激光 · Q 榴弹",x,y+112,490,16,Sub);
        Txt("机动与机甲：右键 抓钩/机炮 · E 交互/上下机甲 · Tab 地图",x,y+140,490,16,Sub);

        // Sliders: Sensitivity, Shake, Master, SFX, BGM
        float sy=y+182;
        void SliderRow(string title,ref float val,float lo,float hi,System.Action onChange=null){
            Txt(title+"  "+RoundToInt(val*100/(hi==1?1:100))+(hi==1?"%":""),x,sy,185,16,White);
            float next=GUI.HorizontalSlider(new Rect(x+190,sy+8,290,22),val,lo,hi);
            if(Abs(next-val)>.0001f){val=next;onChange?.Invoke();}
            sy+=38;
        }
        Txt("鼠标灵敏度  "+sensitivity.ToString("0.0"),x,sy,185,16,White);
        sensitivity=GUI.HorizontalSlider(new Rect(x+190,sy+8,290,22),sensitivity,.5f,5.2f);
        sy+=38;
        SliderRow("镜头震动强度",ref shakeIntensity,0f,1.5f);
        SliderRow("总音量 Master",ref masterVolume,0f,1f,ApplyAudioVolumes);
        SliderRow("音效音量 SFX",ref sfxVolume,0f,1f,ApplyAudioVolumes);
        SliderRow("音乐音量 BGM",ref bgmVolume,0f,1f,ApplyAudioVolumes);

        float by=sy+12;
        if(Button("继续演练",x,by,488,50,true))Pause(false);
        if(Button("启动课堂快速演示模式 (2–3 分钟全玩法)",x,by+60,488,50))Retry(true);
        if(Button(running?"重新开始完整 5 阶段演练":"返回临水广场演练起点",x,by+120,488,50)){
            if(running)Retry(false);else{Warp(CampusWorld.StartPoint);Pause(false);}
        }
        if(Button("退出登录",x,by+180,488,48))Logout();
        if(Button("退出游戏",x,by+238,488,48))Application.Quit();
    }
}
