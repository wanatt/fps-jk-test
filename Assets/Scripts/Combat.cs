using UnityEngine;
using System.Collections.Generic;
using static Forge;
using static UnityEngine.Mathf;

public partial class AirRail {
    enum BotType{Patrol,Fast,Heavy,Boss}
    class Bot{
        public int id,hp,max;
        public BotType type;
        public Vector3 home,dodgeOffset;
        public float cd,flash,telegraph,dodgeCD;
        public Transform body;
        public Animator anim;
        public Vector3 P=>body.position;
        public Collider hit;
        public bool fixedPoint;
    }
    enum Kind{Rifle,Grenade,Missile,Incoming,Laser,MechaCannon}
    class Round{
        public Vector3 p,v;
        public float ttl;
        public int bounces;
        public Bot target;
        public Kind k;
        public LineRenderer line;
        public GameObject body;
    }
    class ShellCasing{
        public GameObject go;
        public Vector3 v,spin;
        public float ttl;
    }
    List<Bot> drones=new List<Bot>();
    List<Round> shotsInAir=new List<Round>();
    List<ShellCasing> shells=new List<ShellCasing>();
    int serial;
    LineRenderer cable,guide;
    Bot locked;
    int bounceCount,rocketKills,grenadeKills;

    LineRenderer Line(string name,float width,int color){
        var g=new GameObject(name);
        var l=g.AddComponent<LineRenderer>();l.sharedMaterial=sparkMat;
        l.useWorldSpace=true;l.positionCount=2;l.widthMultiplier=width;
        l.startColor=l.endColor=RGB(color);
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }
    void Burst(Vector3 p,int color,int count,float radius){
        var g=new GameObject("Impact fx");g.transform.position=p;
        var fx=g.AddComponent<ParticleSystem>();fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=fx.main;m.duration=.48f;m.loop=false;m.playOnAwake=false;m.startLifetime=new ParticleSystem.MinMaxCurve(.09f,.46f);
        m.startSize=new ParticleSystem.MinMaxCurve(radius*.13f,radius*.41f);
        m.startSpeed=new ParticleSystem.MinMaxCurve(1,radius*12);
        m.gravityModifier=.56f;m.startColor=(Color)RGB(color);
        var shape=fx.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.035f;
        var emit=fx.emission;emit.enabled=false;
        var ren=fx.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=sparkMat;
        ren.renderMode=ParticleSystemRenderMode.Stretch;ren.lengthScale=1.7f;ren.velocityScale=.033f;
        var curve=fx.sizeOverLifetime;curve.enabled=true;curve.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        fx.Play();fx.Emit(count);Destroy(g,1.12f);
    }
    void Shockwave(Vector3 p,int color,float radius){
        var g=new GameObject("Shockwave");g.transform.position=p;
        var fx=g.AddComponent<ParticleSystem>();fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=fx.main;m.duration=.36f;m.loop=false;m.playOnAwake=false;m.startLifetime=.34f;
        m.startSize=new ParticleSystem.MinMaxCurve(.18f,.35f);
        m.startSpeed=new ParticleSystem.MinMaxCurve(radius*3.8f,radius*4.4f);
        m.gravityModifier=0;m.startColor=(Color)RGB(color);
        var shape=fx.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=.15f;
        shape.rotation=V(90,0,0);
        var emit=fx.emission;emit.enabled=false;
        var ren=fx.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=sparkMat;
        var curve=fx.sizeOverLifetime;curve.enabled=true;curve.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        fx.Play();fx.Emit(26);Destroy(g,.7f);
    }
    void EjectShell(){
        if(shells.Count>18)return;
        Vector3 p=rifleShellEject?rifleShellEject.position:(Eye+cam.transform.right*.22f-cam.transform.up*.12f+Aim*.25f);
        var fg=new Forge();fg.Box(Vector3.zero,V(.012f,.012f,.045f),0xe3b856,4);
        var go=fg.Finish("Shell",null,false,false);
        go.transform.SetPositionAndRotation(p,cam.transform.rotation);
        Vector3 v=cam.transform.right*Random.Range(2.1f,3.2f)+U*Random.Range(1.2f,2.1f)+velocity*.45f;
        shells.Add(new ShellCasing{go=go,v=v,spin=V(Random.Range(260,540),Random.Range(180,420),Random.Range(-300,300)),ttl=.68f});
    }
    void StepShells(float dt){
        for(int i=shells.Count-1;i>=0;i--){
            var s=shells[i];
            s.ttl-=dt;
            if(s.ttl<=0||!s.go){if(s.go)Destroy(s.go);shells.RemoveAt(i);continue;}
            s.v.y-=15f*dt;
            s.go.transform.position+=s.v*dt;
            s.go.transform.Rotate(s.spin*dt);
        }
    }
    void Spawn(float x,float y,float z,int hpBot,bool keep=false,BotType kind=BotType.Patrol){
        var b=new Bot{home=V(x,y,z),id=++serial,hp=hpBot,max=hpBot,fixedPoint=keep,type=kind};
        var shell=new GameObject("UAV_"+kind+"_"+b.id);b.body=shell.transform;b.body.position=b.home;
        var col=shell.AddComponent<BoxCollider>();
        float sc=kind==BotType.Boss?1.6f:(kind==BotType.Heavy?1.15f:1f);
        col.size=V(3.56f*sc,1.55f*sc,1.84f*sc);b.hit=col;
        var moving=Hardware.Drone(b.body,(int)kind);
        b.anim=moving.AddComponent<Animator>();b.anim.runtimeAnimatorController=Resources.Load<RuntimeAnimatorController>("Rotor");
        b.anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        b.cd=(kind==BotType.Fast?1.8f:kind==BotType.Boss?2.4f:2.2f)+serial%3*1.1f;
        drones.Add(b);
    }
    void Wave(int id){
        wave=id;progressTime=1.35f;grenades=3;reserveAmmo=Max(reserveAmmo,112);
        hp=Min(riding?200:100,hp+40);
        if(fastDemo){
            // Condensed 3-wave classroom demo (2-3 min) & -airQA compatible!
            if(id==1){
                Spawn(-11,7,381,75,false,BotType.Patrol);
                Spawn(10,8,387,75,false,BotType.Patrol);
                Spawn(0,10,398,90,false,BotType.Fast);
                Tip("阶段 1/3 · 基础射击与高速靶机  |  左键射击 · V 开镜 · F 激光",4.2f);
            }else if(id==2){
                mechaUnlocked=true;
                Spawn(-3,1.65f,376,75,true,BotType.Patrol);
                Spawn(16,5,399,100,false,BotType.Fast);
                Spawn(-19,8,399,110,false,BotType.Heavy);
                Tip("阶段 2/3 · Q 榴弹反弹 + 右键抓钩 + 墙跑  |  机甲已解锁 (E)",5f);
            }else{
                mechaUnlocked=true;SetMusic("boss_bgm");
                Spawn(-22,16,414,140,false,BotType.Fast);
                Spawn(1,19,425,220,false,BotType.Boss);
                Spawn(23,13,418,150,false,BotType.Heavy);
                Spawn(37,17,403,140,false,BotType.Patrol);
                Tip(riding?"阶段 3/3 · 机甲决战精英目标  |  左键追踪导弹 · 右键重型机炮":"阶段 3/3 · 靠近橙色机甲按 E 登机，击毁精英 Boss",5f);
            }
        }else{
            // Full 5-stage progressive campus combat mission (5-10 min)
            if(id==1){
                Spawn(-11,7,381,75,false,BotType.Patrol);
                Spawn(10,8,387,75,false,BotType.Patrol);
                Spawn(0,10,398,90,false,BotType.Patrol);
                Tip("阶段 1/5 · 基础射击教学  |  左键射击 · V 开镜 · R 换弹",4.5f);
            }else if(id==2){
                Spawn(-15,12,386,85,false,BotType.Fast);
                Spawn(14,13,388,85,false,BotType.Fast);
                Spawn(0,15,402,95,false,BotType.Patrol);
                Tip("阶段 2/5 · 立体机动  |  右键抓钩摆荡 · 空中靠墙墙跑 · Ctrl 滑铲",5f);
            }else if(id==3){
                mechaUnlocked=true;
                Spawn(-3,1.65f,376,75,true,BotType.Patrol);
                Spawn(17,7,398,130,false,BotType.Heavy);
                Spawn(-18,9,400,130,false,BotType.Heavy);
                Tip("阶段 3/5 · 激光与榴弹清障  |  Q 预览反弹 · F 激光反射 · 机甲已解锁",5f);
            }else if(id==4){
                mechaUnlocked=true;
                Spawn(-22,14,412,120,false,BotType.Fast);
                Spawn(22,14,412,120,false,BotType.Fast);
                Spawn(-8,17,422,165,false,BotType.Heavy);
                Spawn(10,16,420,165,false,BotType.Heavy);
                Tip(riding?"阶段 4/5 · 机甲编队对抗  |  左键导弹锁定 · 右键双联机炮":"阶段 4/5 · 靠近停机坪机甲按 E 登机作战",5f);
            }else{
                mechaUnlocked=true;SetMusic("boss_bgm");
                Spawn(0,18,426,320,false,BotType.Boss);
                Spawn(-20,13,414,135,false,BotType.Fast);
                Spawn(22,13,414,155,false,BotType.Heavy);
                Tip("阶段 5/5 · 决战精英统帅机！注意躲避红色蓄能齐射",5f);
            }
        }
        Play("lock",.38f);
    }
    bool Visible(Bot b){
        var d=b.P-Eye;
        return Physics.Raycast(Eye,d.normalized,out var h,d.magnitude+1,mask)&&h.collider==b.hit;
    }
    void Think(float dt){
        foreach(var b in drones){
            if(b.fixedPoint&&riding)b.body.position=Vector3.MoveTowards(b.P,b.home+U*9,dt*4);
            if(!b.fixedPoint){
                float rate=b.type==BotType.Fast?1.52f:(b.type==BotType.Heavy?.58f:(b.type==BotType.Boss?.68f:.86f));
                float amp=b.type==BotType.Fast?6.4f:(b.type==BotType.Boss?5.2f:4.1f);
                float t=elapsed*rate+b.id*2.73f;
                b.dodgeOffset=Vector3.Lerp(b.dodgeOffset,Vector3.zero,dt*3.2f);
                b.body.position=b.home+V(Sin(t)*amp,Sin(t*1.43f)*1.35f,Cos(t)*2.2f)+b.dodgeOffset;
            }
            var delta=Eye-b.P;
            if(delta.sqrMagnitude>.01f)b.body.rotation=Quaternion.LookRotation(delta);
            b.flash-=dt;b.cd-=dt;b.dodgeCD-=dt;
            b.anim.SetInteger("Mode",(b.flash>0||b.telegraph>0)?1:0);

            // Attack telegraph warning before firing for Heavy & Boss
            if(b.telegraph>0){
                b.telegraph-=dt;
                if(b.telegraph<=0){
                    var f=delta.normalized;
                    int volley=b.type==BotType.Boss?3:(b.type==BotType.Heavy?2:1);
                    for(int k=0;k<volley;k++){
                        Vector3 spread=Quaternion.Euler(Random.Range(-2.5f,2.5f),(k-(volley-1)*.5f)*3.2f,0)*f;
                        Add(Kind.Incoming,b.P+spread*2f,spread*(24+wave*1.5f),5,null);
                    }
                    Burst(b.P+f*1.3f,b.type==BotType.Boss?0xf34d55:0xff5022,12,.45f);
                    b.flash=.45f;
                }
                continue;
            }
            if(b.cd<=0&&delta.magnitude<135&&Visible(b)){
                b.cd=(b.type==BotType.Fast?2.9f:b.type==BotType.Boss?3.1f:3.9f)+b.id%3*.48f;
                if(b.type==BotType.Heavy||b.type==BotType.Boss){
                    // Telegraph attack with warning spark before volley!
                    b.telegraph=.42f;
                    Burst(b.P+delta.normalized*1.4f,0x32e6dc,8,.4f);
                }else{
                    b.flash=.45f;
                    var f=delta.normalized;
                    Add(Kind.Incoming,b.P+f*1.8f,f*(22+wave*2),5,null);
                    Burst(b.P+f*1.15f,0xff5022,8,.38f);
                }
            }
        }
    }
    void AimLock(float dt){
        if(!riding)return;
        Bot best=null;float limit=.955f;
        foreach(var b in drones){
            var dot=Vector3.Dot(Aim,(b.P-Eye).normalized);
            if(dot>limit&&Visible(b)){limit=dot;best=b;}
        }
        if(best==null||locked!=best){locking=0;locked=best;lockId=best!=null?best.id:0;}
        if(locked!=null&&locking<1){
            locking=Min(1,locking+dt*2.85f);
            if(locking>=1){Play("lock",.36f);if(tip.StartsWith("保持准星对准"))tipTime=0;}
        }
    }
    void FireMechaCannon(){
        if(!riding||mechaCannonCD>0||done)return;
        mechaCannonCD=.14f;shots++;recoil=.38f;
        Play("pulse",.62f);AddTrauma(.06f);
        Vector3 sideOff=cam.transform.right*(shots%2==0?1.35f:-1.35f)-U*.45f;
        Vector3 origin=Eye+Aim*1.4f+sideOff;
        Burst(origin,0xff9e3d,10,.22f);
        var s=Add(Kind.MechaCannon,Eye+Aim*.3f,Aim*250,1.4f,null);
        s.line.SetPosition(0,origin);s.line.SetPosition(1,origin+Aim*2.4f);
    }
    void Fire(){
        if(cool>0||reload>0||done)return;
        if(riding){
            if(locked==null||locking<1||!drones.Contains(locked)){Tip("保持准星对准目标等待锁定（或右键机炮齐射）",.7f);return;}
            Play(sounds.ContainsKey("missile_fly")?"missile_fly":"whoosh",.72f);
            cool=.64f;AddTrauma(.16f);
            Add(Kind.Missile,Eye+Aim*1.5f+cam.transform.right*(shots%2==0?1:-1),Aim*36+U*15,5.5f,locked);
            shots++;recoil=.66f;return;
        }
        if(ammo<=0){Reload();return;}
        ammo--;shots++;cool=.102f;recoil=aiming?.68f:1f;
        Play("pulse",.46f);AddTrauma(aiming?.03f:.05f);
        var muzzle=rifleMuzzle?rifleMuzzle.position:rifle.transform.TransformPoint(V(0,0,.536f));
        Burst(muzzle,0xffba4d,12,.12f);
        EjectShell();
        // Dynamic spread (tightened during ADS)
        float spreadDeg=aiming?.15f:(.45f+recoil*.65f);
        Vector3 dir=Quaternion.Euler(Random.Range(-spreadDeg,spreadDeg),Random.Range(-spreadDeg,spreadDeg),0)*Aim;
        var s=Add(Kind.Rifle,Eye+Aim*.14f,dir*235,1.45f,null);
        s.line.SetPosition(0,muzzle);s.line.SetPosition(1,muzzle+dir*1.8f);
        if(ammo==0)Reload();
    }
    const float gravity=14;
    Vector3 Launch=>Aim*26f+U*3f;
    const float fuse=1.18f;
    void Grenade(){
        if(riding||cool>0||reload>0||done)return;
        if(grenades==0){Tip("榴弹补给中");return;}
        grenades--;cool=.58f;shots++;recoil=1.4f;
        Add(Kind.Grenade,Eye+Aim*.48f,Launch,fuse,null);Play("dock",.49f);
        Invoke(nameof(Refill),6);
    }
    void Refill(){grenades=Min(3,grenades+1);}
    // Share the integrator between trajectory preview and actual projectile substeps.
    bool ArcStep(ref Vector3 p,ref Vector3 v,float dt,out RaycastHit hit){
        Vector3 move=v*dt-U*(.5f*gravity*dt*dt);v.y-=gravity*dt;
        if(Physics.SphereCast(p,.145f,move.normalized,out hit,move.magnitude,mask)){
            p=hit.point+hit.normal*.165f;
            v=Vector3.Reflect(v,hit.normal)*.74f;return true;
        }
        p+=move;return false;
    }
    void Forecast(){
        if(!guide.enabled)guide.widthCurve=AnimationCurve.Linear(0,.025f,1,2.5f);
        guide.enabled=true;guide.positionCount=61;
        var p=Eye+Aim*.48f;var v=Launch;
        int b=0;guide.SetPosition(0,p+cam.transform.right*.21f-cam.transform.up*.16f);
        for(int j=1;j<=60;j++){
            bool touch=ArcStep(ref p,ref v,fuse/60,out var hit);guide.SetPosition(j,p+(cam.transform.right*.21f-cam.transform.up*.16f)*Max(0,1-j/18f));
            if(touch&&(++b==2||drones.Exists(x=>x.hit==hit.collider))){guide.positionCount=j+1;break;}
        }
    }
    Round Add(Kind k,Vector3 p,Vector3 v,float ttl,Bot target){
        var r=new Round{k=k,p=p,v=v,ttl=ttl,target=target};
        int col=k==Kind.Rifle?0xffe37b:k==Kind.MechaCannon?0xffa838:k==Kind.Incoming?0xf34d55:k==Kind.Missile?0x32e6dc:0xff8533;
        r.line=Line(k.ToString(),(k==Kind.Rifle||k==Kind.MechaCannon)?.045f:.13f,col);
        r.line.SetPosition(0,p);r.line.SetPosition(1,p);
        if(k!=Kind.Rifle&&k!=Kind.MechaCannon){
            var g=new Forge();
            g.Box(Vector3.zero,k==Kind.Missile?V(.24f,.24f,1.2f):Vector3.one*.27f,col,4);
            if(k==Kind.Missile){
                g.Box(-F*.38f,V(.64f,.048f,.35f),0x294359,6);
                g.Box(-F*.38f,V(.048f,.64f,.35f),0x294359,6);
            }
            r.body=g.Finish("Projectile",null,false,false);
            r.body.transform.position=p;
        }
        shotsInAir.Add(r);return r;
    }
    void StepShots(float dt){
        for(int j=shotsInAir.Count-1;j>=0;j--){
            var r=shotsInAir[j];
            float time=Min(dt,r.ttl);bool stop=false;
            while(time>0&&!stop){
                float step=Min(.01667f,time);time-=step;r.ttl-=step;
                if(r.k==Kind.Grenade){
                    if(ArcStep(ref r.p,ref r.v,step,out var contact)){
                        r.bounces++;bounceCount++;
                        stop=r.bounces>=2||drones.Exists(b=>b.hit==contact.collider);
                        if(!stop){Play("impact",.4f);Burst(r.p,0xffaa33,8,.27f);}
                    }
                    if(stop||r.ttl<=.0001f){Explosion(r);stop=true;}
                }else{
                    if(r.k==Kind.Missile){
                        // Graceful lost-target handling: re-acquire nearest drone or fly ballistic to impact!
                        if(r.target==null||!drones.Contains(r.target)){
                            Bot alt=null;float bestDist=90f;
                            foreach(var cand in drones){
                                float cd=Vector3.Distance(r.p,cand.P);
                                if(cd<bestDist&&Vector3.Dot(r.v.normalized,(cand.P-r.p).normalized)>.25f){bestDist=cd;alt=cand;}
                            }
                            r.target=alt;
                        }
                        if(r.target!=null){
                            r.v=Vector3.RotateTowards(r.v,(r.target.P-r.p).normalized*56,4.2f*step,42*step);
                        }else{
                            r.v.y-=4.5f*step; // gentle ballistic arc if no target remains
                        }
                    }
                    var d=r.v*step;
                    bool enemy=r.k==Kind.Incoming;
                    if(Physics.Raycast(r.p,d.normalized,out var h,d.magnitude,enemy?~0:mask)){
                        stop=true;r.p=h.point;
                        if(enemy){
                            if(h.collider==motor){
                                hp=Max(0,hp-(riding?8:7));damageFlash=.36f;Play("hit",.48f);AddTrauma(.22f);
                                if(hp<=0){
                                    if(riding)ExitMecha(true);
                                    else End(false);
                                }
                            }
                        }else if(r.k==Kind.Missile)Explosion(r);
                        else{
                            var b=drones.Find(x=>x.hit==h.collider);
                            if(b!=null){
                                hits++;
                                Damage(b,r.k==Kind.MechaCannon?34:26,r.k);
                                Burst(h.point,0x32e6dc,10,.34f);
                            }else{
                                // Surface-aware impact spark (dust vs metal spark)
                                bool isGround=h.collider.name.Contains("Ground");
                                Burst(h.point,isGround?0xcfc6b2:0xffad4a,10,.30f);
                            }
                        }
                    }else r.p+=d;
                }
                stop|=r.ttl<=.0001f;
            }
            if(stop){
                Destroy(r.line.gameObject);if(r.body)Destroy(r.body);
                shotsInAir.RemoveAt(j);continue;
            }
            r.line.SetPosition(0,r.p-r.v.normalized*(r.k==Kind.Rifle?2.75f:r.k==Kind.MechaCannon?3.6f:r.k==Kind.Missile?4.2f:1.1f));
            r.line.SetPosition(1,r.p);
            if(r.body&&r.v.sqrMagnitude>.01f)r.body.transform.SetPositionAndRotation(r.p,Quaternion.LookRotation(r.v));
        }
    }
    void Explosion(Round r){
        Burst(r.p,0xff672f,58,1.95f);Burst(r.p,0xffeb85,26,1.2f);Shockwave(r.p,0xff8533,3.2f);
        Play("blast",.78f);
        float distToPlayer=Vector3.Distance(r.p,Pos);
        if(distToPlayer<35f)AddTrauma(Clamp01(1-distToPlayer/35f)*.55f);
        bool hit=false;
        for(int j=drones.Count-1;j>=0;j--){
            var b=drones[j];var d=b.P-r.p;
            if(d.magnitude>6.6f)continue;
            if(Physics.Raycast(r.p,d.normalized,out var block,d.magnitude,mask)&&block.collider!=b.hit)continue;
            Damage(b,r.k==Kind.Missile?185:130,r.k);hit=true;
        }
        if(hit)hits++;
    }
    void Damage(Bot b,int amount,Kind k){
        b.hp-=amount;confirm=.18f;Play("impact",.37f);
        // Fast interceptor drone executes evasive dodge sidestep when hit!
        if(b.type==BotType.Fast&&b.hp>0&&b.dodgeCD<=0&&!b.fixedPoint){
            b.dodgeCD=1.8f;
            b.dodgeOffset=Quaternion.Euler(0,yaw,0)*R*(Random.value>.5f?4.2f:-4.2f);
        }
        if(b.hp>0)return;
        kills++;if(k==Kind.Grenade)grenadeKills++;if(k==Kind.Missile)rocketKills++;
        b.hit.enabled=false;drones.Remove(b);b.anim.SetInteger("Mode",2);
        bool isBoss=b.type==BotType.Boss;
        Burst(b.P,isBoss?0xf34d55:0xff8233,isBoss?72:36,isBoss?2.2f:1.12f);
        if(isBoss)Shockwave(b.P,0x32e6dc,4.8f);
        Play(isBoss?"blast":"down",isBoss?.88f:.46f);
        Destroy(b.body.gameObject,.43f);
        if(locked==b){locked=null;locking=0;}
    }
}
