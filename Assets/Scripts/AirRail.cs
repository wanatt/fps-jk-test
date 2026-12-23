using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Forge;

public partial class AirRail:MonoBehaviour {
    public static Font font;
    public static string user="";
    public static bool again,win,fastDemoNext;
    public static int finalKills,finalShots,finalHits,finalTotalGoal=10;
    public static float finalTime;
    public static string qaDir;
    public static bool auto;

    [Header("Movement & Parkour Tuning")]
    public float walkSpeed=7.6f;
    public float sprintSpeed=13.2f;
    public float jumpSpeed=8.4f;
    public float gravityAccel=21f;
    public float slideBoostSpeed=16.8f;
    public float slideMinSpeed=8.2f;
    public float slideFriction=11.5f;
    public float wallRunSpeed=14.4f;
    public float wallRunGravity=3.2f;
    public float wallRunMaxTime=2.2f;
    public float wallRunTiltDeg=11.5f;
    public float wallJumpAway=10.2f;
    public float wallJumpUp=9.1f;
    public float grapplePullSpeed=29.5f;
    public float grappleSwingForce=16f;
    public float freeGrappleRange=58f;

    [Header("Camera & Audio Tuning")]
    public float sensitivity=2.25f;
    public float shakeIntensity=1f;
    public float masterVolume=.78f;
    public float sfxVolume=.92f;
    public float bgmVolume=.34f;

    string scene;
    Camera cam;
    CampusWorld world;
    GameObject sky;
    static bool Arg(string key)=>Array.IndexOf(Environment.GetCommandLineArgs(),key)>=0;
    static void FontSetup(){
        if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","DengXian","SimHei","Arial"},32);
    }
    public static void Signboard(string text,Vector3 pos,float yaw,float size,int col){
        FontSetup();
        var g=new GameObject(text);g.layer=9;g.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
        var m=g.AddComponent<TextMesh>();
        m.font=font;m.fontSize=96;m.characterSize=size*.1f;m.anchor=TextAnchor.MiddleCenter;
        m.text=text;m.color=RGB(col);var mr=g.GetComponent<MeshRenderer>();
        var signMat=new Material(Resources.Load<Shader>("Sign"));
        signMat.mainTexture=font.material.mainTexture;
        mr.sharedMaterial=signMat;
        g.AddComponent<Lettering>().Init(font,signMat);mr.shadowCastingMode=ShadowCastingMode.Off;
    }
    void Start(){
        scene=SceneManager.GetActiveScene().name;
        FontSetup();
        auto=Arg("-airQA");if(auto){qaDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../QA"));Directory.CreateDirectory(qaDir);}
        Application.runInBackground=auto;
        Application.targetFrameRate=auto?60:120;QualitySettings.vSyncCount=0;
        cam=new GameObject("Survey Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        cam.tag="MainCamera";cam.nearClipPlane=.075f;cam.farClipPlane=3300;cam.fieldOfView=68;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.6f,.79f,.9f);
        var light=new GameObject("Sun").AddComponent<Light>();
        light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(42,-38,0);
        light.shadows=LightShadows.Soft;light.shadowStrength=.84f;light.shadowBias=.09f;light.shadowNormalBias=.22f;
        RenderSettings.sun=light;
        var sk=new Forge();sk.Box(Vector3.zero,V(3500,3500,3500),0xffffff,7);
        sky=sk.Finish("Sky",cam.transform,false,false);
        world=new CampusWorld(transform,scene=="Campus"||Arg("-survey"));
        Flyover();
        gameObject.AddComponent<LakeLight>().Prepare(cam);
        Debug.Log("AIRRAIL_READY "+scene+" "+Screen.width+"x"+Screen.height);
        if(Arg("-survey")){StartCoroutine(SurveyCheck());return;}
        InitPlay();
    }
    void Flyover(){
        cam.transform.position=V(-140,128,174);
        cam.transform.LookAt(V(-12,9,492));cam.fieldOfView=52;
    }
    IEnumerator SurveyCheck(){
        Vector3[] eyes={cam.transform.position,V(0,1.8f,352),V(13,19,384),V(13,3,-49),V(120,630,40),V(226,5,398),V(70,8,546),V(0,4,407),V(5,23,468),V(243,45,918),V(113,2,1090),V(56,880,-209)};
        Vector3[] goals={V(-12,9,492),V(0,4,375),V(0,16,525),V(0,6,0),V(0,0,585),V(195,12,417),V(136,10,481),V(0,18,527),V(0,24,527),V(317,0,975),V(112,5,1128),V(0,0,518)};
        yield return new WaitForSeconds(.8f);
        for(int j=0;j<eyes.Length;j++){
            cam.transform.position=eyes[j];cam.transform.LookAt(goals[j]);cam.fieldOfView=j==11?85:j==1?68:j==7?33:j==8?37:50;
            yield return new WaitForSeconds(.28f); CaptureCamera("view"+j);
        }
        Application.Quit();
    }
    void CaptureCamera(string label){
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var mirror=GetComponent<LakeLight>();mirror.RenderSurvey();
        cam.targetTexture=rt;cam.Render();
        var old=RenderTexture.active; RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(qaDir,label+".png"),tex.EncodeToPNG());
        RenderTexture.active=old;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
        Debug.Log("SAVED "+label);
    }

    CharacterController motor;
    GameObject rifle,walker;
    Transform rifleMuzzle,rifleShellEject,rifleHookOrigin,walkerExitPoint;
    Vector3 velocity,anchor,safe,walkerPos;
    float yaw,pitch,hp=100,hookCD,reload,cool,mechaCannonCD,recoil,damageFlash,confirm,elapsed,tipTime,locking,progressTime,finishDelay;
    float pace,sway,scope,camRoll,eyeHeight=1.67f,landDip,trauma,stepTimer,boardBlend,grappleAnim;
    // Parkour states
    bool sliding,wallRunning,aiming,wasGrounded,fastDemo;
    bool testSlide,testWallRun,testAds;
    float slideTimer,wallRunTimer,sameWallCD,wallSide;
    Vector3 wallNormal,wallTangent;
    Collider lastWallCol;
    Vector2 lookDeltaSmooth;
    int ammo=28,reserveAmmo=140,kills,shots,hits,wave,totalWaves=5,totalKillsGoal=16,lockId,grenades=3;
    bool paused,running,riding,tether,done,mechaUnlocked;
    string tip="";
    Vector3 Pos=>motor.transform.position;
    Vector3 Eye=>cam.transform.position;
    Vector3 Aim=>cam.transform.forward;
    const int mask=~(1<<8);
    bool IsGame=>scene=="Campus";
    static bool mute;
    AudioSource audioFx,music;
    Material sparkMat;
    readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
    string currentTrack="";

    void ApplyAudioVolumes(){
        AudioListener.volume=(mute||auto)?0:masterVolume;
        if(music)music.volume=bgmVolume*(IsGame?.65f:.85f);
    }
    void SetMusic(string trackKey){
        if(!music||currentTrack==trackKey)return;
        if(!sounds.TryGetValue(trackKey,out var clip))sounds.TryGetValue("horizon",out clip);
        if(!clip)return;
        currentTrack=trackKey;
        music.clip=clip;music.loop=true;ApplyAudioVolumes();music.Play();
    }
    void InitPlay(){
        Time.timeScale=1;
        audioFx=gameObject.AddComponent<AudioSource>();
        music=gameObject.AddComponent<AudioSource>();
        foreach(var c in Resources.LoadAll<AudioClip>("Sounds"))sounds[c.name]=c;
        ApplyAudioVolumes();
        SetMusic("horizon");
        sparkMat=new Material(Resources.Load<Shader>("Glow"));
        if(IsGame){
            var go=new GameObject("Pilot");go.layer=8;
            go.transform.position=CampusWorld.StartPoint;
            safe=go.transform.position;
            motor=go.AddComponent<CharacterController>();motor.height=1.84f;motor.center=U*.94f;motor.radius=.36f;
            motor.stepOffset=.35f;motor.skinWidth=.035f;motor.minMoveDistance=0;
            walkerPos=CampusWorld.Dock;
            walker=Hardware.Walker(transform);walker.transform.position=walkerPos;
            walkerExitPoint=walker.transform.Find("ExitPoint");
            var c=walker.AddComponent<BoxCollider>();c.center=U*2.2f;c.size=V(3.75f,4.4f,3.3f);
            rifle=Hardware.Carbine(cam.transform);rifle.layer=9;
            rifleMuzzle=rifle.transform.Find("Muzzle");
            rifleShellEject=rifle.transform.Find("ShellEject");
            rifleHookOrigin=rifle.transform.Find("HookOrigin");
            cable=Line("Cable",.055f,0x32e6dc);cable.enabled=false;
            guide=Line("Grenade forecast",.045f,0xff8533);guide.enabled=false;
            MountEmitter();pitch=-5;eyeHeight=1.67f;
            View(0);
            if(again){again=false;Begin(fastDemoNext);fastDemoNext=false;}
        }
        if(scene=="Debrief")Play(win?"won":"lost",.8f);
        Pointer();
        if(auto)StartCoroutine(Audit());
    }
    void OnDestroy(){AudioListener.pause=false;if(atlas)Destroy(atlas);if(shade)Destroy(shade);if(sparkMat)Destroy(sparkMat);Time.timeScale=1;}
    void Pointer(){
        bool grab=IsGame&&!paused&&!auto;
        Cursor.lockState=grab?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!grab;
    }
    void OnApplicationFocus(bool focus){
        if(!focus&&!auto&&motor&&!paused&&!done){Pause(true);}
    }
    void Play(string key,float gain=.7f){
        if(sounds.TryGetValue(key,out var clip))audioFx.PlayOneShot(clip,gain*sfxVolume);
    }
    void AddTrauma(float amount){trauma=Clamp01(trauma+amount*shakeIntensity);}
    void Tip(string t,float time=2.4f){tip=t;tipTime=time;}
    void Pause(bool state){paused=state;AudioListener.pause=state;Time.timeScale=state?0:1;Pointer();}
    void Change(string id){
        Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        SceneManager.LoadScene(id);
    }
    void Begin(bool fastMode=false){
        if(running||done)return;
        fastDemo=fastMode;
        totalWaves=fastDemo?3:5;
        totalKillsGoal=fastDemo?10:16;
        finalTotalGoal=totalKillsGoal;
        Warp(CampusWorld.StartPoint);hookCD=0;
        velocity=Vector3.zero;
        running=true;heat=pulseIn=0;overheated=false;hp=100;ammo=28;reserveAmmo=140;grenades=3;cool=reload=0;
        mechaUnlocked=false;
        SetMusic("combat_bgm");
        Wave(1);
    }
    void Warp(Vector3 p){
        motor.enabled=false;motor.transform.position=p;motor.enabled=true;
        velocity=Vector3.zero;Release();EndSlide(true);EndWallRun();safe=p;pitch=-5;yaw=0;
    }
    void End(bool success){
        if(done)return;done=true;win=success;finalKills=kills;finalShots=shots;finalHits=hits;finalTime=elapsed;finalTotalGoal=totalKillsGoal;
        finishDelay=.78f;BeamTick(0,false);Release();guide.enabled=false;
        Tip(success?"演练通过":"信号中断");
    }
    static readonly Vector3[] visits={V(6,.18f,-26),V(0,.18f,404),V(314,.18f,941),V(128,.18f,390),V(113,.18f,1090)};
    void Visit(int j){
        Warp(visits[j]);yaw=j==0?-12:0;pitch=j==0?-11:j==1?-8:j==3?-16:-4;
        Tip(new[]{"正门","求真湖 · 蓝天阁","运动场","图书馆","学生公寓"}[j]+"    /    T 返回广场",2);
    }
    void Update(){
        if(Arg("-survey"))return;
        if(!auto&&Input.GetKeyDown(KeyCode.M)){mute=!mute;ApplyAudioVolumes();}
        if(!IsGame){
            float t=Time.timeSinceLevelLoad;
            cam.transform.position=V(-140+Sin(t*.074f)*42,128+Sin(t*.13f)*5,174);
            cam.transform.LookAt(V(-12,9,492));
            if(!auto&&scene=="Debrief"&&Input.GetKeyDown(KeyCode.R))Retry();
            return;
        }
        if(!auto&&Input.GetKeyDown(KeyCode.Escape)&&!done){Pause(!paused);Play("ui_click",.5f);}
        if(paused)return;
        float dt=Min(Time.deltaTime,.05f);
        if(done){finishDelay-=dt;if(finishDelay<=0)Change("Debrief");return;}
        tipTime-=dt;damageFlash-=dt;confirm-=dt;cool-=dt;mechaCannonCD-=dt;hookCD-=dt;sameWallCD-=dt;
        grappleAnim=MoveTowards(grappleAnim,0,dt*4.5f);
        trauma=MoveTowards(trauma,0,dt*2.4f);
        landDip=MoveTowards(landDip,0,dt*4.2f);
        boardBlend=MoveTowards(boardBlend,riding?1:0,dt*2.6f);
        if(reload>0){
            reload-=dt;
            if(reload<=0){
                int need=28-ammo;
                int take=Min(need,reserveAmmo);
                ammo+=take;reserveAmmo-=take;
                if(reserveAmmo<28)reserveAmmo=56; // tactical auto-resupply for classroom flow
            }
        }
        recoil=MoveTowards(recoil,0,dt*6.8f);
        if(!auto){
            float adsScale=aiming?.62f:1f;
            float mx=Input.GetAxisRaw("Mouse X")*sensitivity*adsScale;
            float my=Input.GetAxisRaw("Mouse Y")*sensitivity*adsScale;
            lookDeltaSmooth=Vector2.Lerp(lookDeltaSmooth,new Vector2(mx,my),dt*14f);
            yaw+=mx;
            pitch=Clamp(pitch-my,-82,84);
            if(Input.GetKeyDown(KeyCode.E))Interact();
            if(!running&&Input.GetKeyDown(KeyCode.K))Begin(true);
            if(!running){
                if(Input.GetKeyDown(KeyCode.T)){Warp(CampusWorld.StartPoint);tipTime=0;}
                for(int i=0;i<visits.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Visit(i);
            }
            // Independent ADS key (V toggle or Middle Mouse hold) — zero conflict with Right-Click Grapple!
            if(!riding&&!tether&&reload<=0){
                if(Input.GetKeyDown(KeyCode.V))aiming=!aiming;
                if(Input.GetMouseButtonDown(2))aiming=true;
                if(Input.GetMouseButtonUp(2))aiming=false;
            }else aiming=false;
        }else{
            aiming=testAds&&!riding;
        }
        Vector2 move=auto?testMovement:new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        Move(dt,Vector2.ClampMagnitude(move,1));
        View(dt);
        if(!auto&&!riding&&Input.GetMouseButtonDown(1))TryHook();
        if(!auto&&tether&&Input.GetMouseButtonUp(1))Release();
        if(!auto&&riding&&(Input.GetMouseButton(1)||Input.GetKey(KeyCode.F)))FireMechaCannon();
        if(tether){
            Vector3 hookStart=rifleHookOrigin?rifleHookOrigin.position:(Eye+cam.transform.right*.23f-U*.19f);
            cable.SetPosition(0,hookStart);cable.SetPosition(1,anchor);
        }
        AimLock(dt);
        BeamTick(dt,auto?testBeam:(!riding&&Input.GetKey(KeyCode.F)&&!Input.GetKey(KeyCode.Q)));
        if(!auto){
            if(Input.GetMouseButton(0)&&!coreBeam.enabled)Fire();
            if(!riding&&!coreBeam.enabled&&Input.GetKeyDown(KeyCode.R))Reload();
            if(!riding&&Input.GetKeyUp(KeyCode.Q))Grenade();
            if(!riding&&Input.GetKey(KeyCode.Q)&&grenades>0)Forecast();else guide.enabled=false;
        }
        if(running){
            elapsed+=dt;Think(dt);
            if(drones.Count==0&&!done){
                progressTime-=dt;
                if(progressTime<=0){
                    if(wave>=totalWaves)End(true);
                    else Wave(wave+1);
                }
            }
        }
        StepShots(dt);
        StepShells(dt);
    }
    void Interact(){
        if(!running){Begin(false);return;}
        if(riding){ExitMecha();return;}
        if(mechaUnlocked&&Vector3.Distance(Pos,walkerPos)<6.8f)Board();
        else Tip(mechaUnlocked?"靠近橙色机甲，按 E 驾驶":"推进演练波次以解锁机甲");
    }
    void Board(){
        Release();EndSlide(true);EndWallRun();aiming=false;
        riding=true;walker.SetActive(false);rifle.SetActive(false);
        motor.enabled=false;motor.height=4.6f;motor.radius=1.33f;motor.center=U*2.34f;motor.stepOffset=.48f;
        motor.transform.position=walkerPos+U*.25f;motor.enabled=true;
        velocity=Vector3.zero;safe=Pos;
        cooldownReset();Play("dock",.85f);AddTrauma(.32f);
        Tip("M-03 岩隼上线  /  左键追踪导弹 · 右键双联机炮 · E 退出机甲",4.2f);
    }
    void ExitMecha(bool destroyed=false){
        if(!riding)return;
        riding=false;
        Vector3 mechSpot=Pos;
        Vector3 exitSpot=mechSpot+Quaternion.Euler(0,yaw,0)*V(-2.8f,.25f,1.8f);
        if(Physics.CheckSphere(exitSpot+U,.45f,mask)||world.Water(exitSpot))exitSpot=mechSpot+U*.5f;
        motor.enabled=false;motor.height=1.84f;motor.radius=.36f;motor.center=U*.94f;motor.stepOffset=.35f;
        motor.transform.position=exitSpot;motor.enabled=true;
        rifle.SetActive(true);
        if(!destroyed){
            walkerPos=V(mechSpot.x,0,mechSpot.z);
            walker.transform.SetPositionAndRotation(walkerPos,Quaternion.Euler(0,yaw+180,0));
            walker.SetActive(true);
            hp=Clamp(hp*.6f,55,100);
            Play("dock",.6f);
            Tip("已退出机甲  /  靠近后可按 E 再次登机",2.5f);
        }else{
            // Emergency pilot ejection on mecha destruction!
            Burst(mechSpot+U*2.5f,0xff672f,64,2.4f);Play("blast",.9f);AddTrauma(.75f);
            walkerPos=CampusWorld.Dock;
            walker.transform.position=walkerPos;
            walker.SetActive(false);
            velocity=U*11f+Quaternion.Euler(0,yaw,0)*(-F*6f);
            hp=60;
            Tip("机甲严重受损！已紧急弹射，继续步兵作战",3.5f);
        }
        locking=0;locked=null;lockId=0;
    }
    void cooldownReset(){hp=200;cool=.4f;mechaCannonCD=.2f;reload=0;locking=0;lockId=0;}
    void Reload(){
        if(reload>0||ammo>=28||riding||reserveAmmo<=0)return;
        aiming=false;Play("reload");reload=1.32f;
    }
    Vector3? ClosestHook(out bool isAnchor){
        isAnchor=true;
        float score=.865f;Vector3? best=null;
        foreach(var h in CampusWorld.Hooks){
            var d=h-Eye;float a=Vector3.Dot(d.normalized,Aim);
            if(d.magnitude<3||d.magnitude>75||a<score)continue;
            if(Physics.Raycast(Eye,d.normalized,d.magnitude-1,mask))continue;
            score=a;best=h;
        }
        if(best.HasValue)return best;
        // Free-aim surface grapple onto walls/buildings (must be above waist height)
        isAnchor=false;
        if(Physics.Raycast(Eye,Aim,out var hit,freeGrappleRange,mask)){
            if(hit.distance>=4.5f&&hit.point.y>Pos.y+1.4f&&!drones.Exists(b=>b.hit==hit.collider)){
                return hit.point;
            }
        }
        return null;
    }
    Vector3? ClosestHook()=>ClosestHook(out _);
    void TryHook(){
        if(tether||hookCD>0||riding)return;
        var h=ClosestHook(out _);
        if(!h.HasValue){Tip("瞄准青色锚点或高处墙体，再按住右键抓钩",1.8f);return;}
        EndSlide(true);EndWallRun();aiming=false;
        anchor=h.Value;velocity.y=Max(8.2f,velocity.y);
        tether=true;grappleAnim=1f;cable.enabled=true;Play("whoosh",.8f);tipTime=0;
    }
    void Release(){if(tether)hookCD=.45f;tether=false;if(cable)cable.enabled=false;}
    void StartSlide(Vector3 moveDir){
        sliding=true;slideTimer=.85f;
        motor.height=1.02f;motor.center=U*.52f;
        Vector3 dir=moveDir.sqrMagnitude>.01f?moveDir.normalized:(Quaternion.Euler(0,yaw,0)*F);
        Vector3 horiz=Vector3.ProjectOnPlane(velocity,U);
        float targetSpd=Max(horiz.magnitude+3.2f,slideBoostSpeed);
        velocity=dir*targetSpd+U*velocity.y;
        Play("whoosh",.42f);
    }
    bool CanStandUp()=>!Physics.CheckSphere(Pos+U*1.48f,.32f,mask);
    void EndSlide(bool force=false){
        if(!sliding)return;
        if(!force&&!CanStandUp())return;
        sliding=false;
        motor.height=1.84f;motor.center=U*.94f;
    }
    void EndWallRun(){
        if(!wallRunning)return;
        wallRunning=false;wallSide=0;sameWallCD=.58f;
    }
    bool DetectWall(Vector3 fwd,out RaycastHit hit,out float side){
        Vector3 right=Quaternion.Euler(0,yaw,0)*R;
        Vector3 origin=Pos+U*1.05f;
        foreach(float s in new[]{1f,-1f}){
            if(Physics.Raycast(origin,right*s,out hit,.82f,mask)){
                if(Abs(hit.normal.y)<.25f&&!(hit.collider==lastWallCol&&sameWallCD>0)){
                    side=s;return true;
                }
            }
        }
        hit=default;side=0;return false;
    }
    void Move(float dt,Vector2 input){
        var heading=Quaternion.Euler(0,yaw,0);
        var direction=heading*V(input.x,0,input.y);
        bool sprint=(!auto&&Input.GetKey(KeyCode.LeftShift)&&!aiming)||(auto&&testSlide);
        bool wantSlide=(!auto&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.C)))||(auto&&testSlide);
        bool wantJump=(!auto&&Input.GetKeyDown(KeyCode.Space));
        float speed=riding?11.2f:(aiming?walkSpeed*.65f:(sprint?sprintSpeed:walkSpeed));
        float prevY=velocity.y;

        if(tether){
            // Spring-assisted grapple pull + tangential pendulum swing control!
            var toAnchor=anchor-(Pos+U);
            float dist=toAnchor.magnitude;
            Vector3 pullDir=toAnchor/Max(.01f,dist);
            Vector3 swingDir=Vector3.ProjectOnPlane(direction,pullDir);
            Vector3 desiredVel=pullDir*grapplePullSpeed+U*2.2f+swingDir*grappleSwingForce;
            velocity=Vector3.MoveTowards(velocity,desiredVel,68*dt);
            if(dist<3.4f){Release();velocity=velocity*.72f+U*3.8f;}
        }else if(!riding&&!motor.isGrounded&&!sliding&&((input.y>.2f)||testWallRun)&&DetectWall(heading*F,out var wHit,out float side)){
            // Enter or maintain Wall-Run!
            if(!wallRunning){
                wallRunning=true;wallRunTimer=wallRunMaxTime;wallSide=side;lastWallCol=wHit.collider;
                Play("step_foot",.65f);
            }
            wallNormal=wHit.normal;
            wallTangent=Vector3.Cross(wallNormal,U);
            if(Vector3.Dot(wallTangent,heading*F)<0)wallTangent=-wallTangent;
            wallRunTimer-=dt;
            velocity=wallTangent*wallRunSpeed+U*Max(-2.5f,velocity.y-wallRunGravity*dt);
            if(velocity.y<0&&wallRunTimer>wallRunMaxTime*.5f)velocity.y=Lerp(velocity.y,.4f,dt*8);
            if(wantJump){
                // Wall-Jump launch!
                velocity=wallNormal*wallJumpAway+wallTangent*(wallRunSpeed*.65f)+U*wallJumpUp;
                EndWallRun();Play("whoosh",.55f);
            }else if(wallRunTimer<=0){
                velocity+=wallNormal*3.5f;
                EndWallRun();
            }
        }else{
            if(wallRunning)EndWallRun();
            var h=Vector3.ProjectOnPlane(velocity,U);
            if(!riding&&motor.isGrounded&&wantSlide&&!sliding&&h.magnitude>slideMinSpeed){
                StartSlide(direction);
            }
            if(sliding){
                slideTimer-=dt;
                float decel=motor.isGrounded?slideFriction:2.2f;
                h=Vector3.MoveTowards(h,Vector3.zero,decel*dt);
                velocity=h+U*velocity.y;
                if(wantJump&&motor.isGrounded){
                    // Slide-Jump preserves momentum boost!
                    EndSlide(false);
                    velocity=h*1.08f+U*(jumpSpeed*1.06f);
                    Play("whoosh",.38f);
                }else if((!wantSlide||slideTimer<=0||h.magnitude<4.2f)&&CanStandUp()){
                    EndSlide(false);
                }
            }else{
                float accel=motor.isGrounded?72f:(direction.sqrMagnitude>0?18f:3.5f);
                velocity=Vector3.MoveTowards(h,direction*speed,accel*dt)+U*velocity.y;
                if(motor.isGrounded&&velocity.y<=0){
                    if(wantJump&&!riding){velocity.y=jumpSpeed;Play("step_foot",.45f);}
                    else velocity.y=-3f;
                }
            }
            velocity.y=Max(-39f,velocity.y-gravityAccel*dt);
        }

        var flags=motor.Move(velocity*dt);
        if((flags&CollisionFlags.Above)!=0){velocity.y=Min(velocity.y,0);Release();}
        if(tether&&(flags&CollisionFlags.Sides)!=0){
            // Gently detach without clipping into wall
            velocity=Vector3.ProjectOnPlane(velocity,Aim)*.5f+U*2f;
            Release();
        }
        // Landing buffer & impact feedback
        if(motor.isGrounded&&!wasGrounded&&prevY<-6.5f){
            float impact=Clamp01((-prevY-6.5f)/18f);
            landDip=-.18f*impact;
            AddTrauma(.18f*impact);
            Play(riding?"mecha_step":"step_foot",.5f+.4f*impact);
        }
        wasGrounded=motor.isGrounded;

        bool wet=Pos.y<.25f&&world.Water(Pos);
        if(wet||Pos.y<-2||!world.outline.Inside(Flat(Pos))){
            Warp(safe);Tip(wet?"落水保护  ·  已返回岸边":"已返回安全路面");
        }else if(motor.isGrounded&&Pos.y<.25f&&Vector3.Distance(safe,Pos)>5){
            safe=Pos+U*.21f;
        }

        float horizSpd=Vector3.ProjectOnPlane(velocity,U).magnitude;
        pace+=dt*Min(horizSpd,16f)*(riding?.85f:1.28f);
        sway=MoveTowards(sway,(motor.isGrounded&&!sliding&&horizSpd>.8f)?Clamp01(horizSpd/walkSpeed):0,dt*6);

        // Rhythmic footstep / mecha stomp SFX
        if((motor.isGrounded||wallRunning)&&!sliding&&horizSpd>2.2f){
            stepTimer-=dt*(horizSpd/(riding?6.5f:5.2f));
            if(stepTimer<=0){
                stepTimer=riding?.95f:(wallRunning?.34f:.68f);
                Play(riding?"mecha_step":"step_foot",riding?.68f:.34f);
                if(riding)AddTrauma(.08f);
            }
        }
    }
    void View(float dt){
        float targetEye=riding?3.58f:(sliding?.92f:1.67f);
        eyeHeight=dt>0?Lerp(eyeHeight,targetEye,dt*12f):targetEye;
        float bob=riding?Sin(pace)*.065f*sway:Sin(pace)*.032f*sway;
        float shakeX=(PerlinNoise(Time.time*26f,0)-.5f)*trauma*trauma*.14f;
        float shakeY=(PerlinNoise(0,Time.time*26f)-.5f)*trauma*trauma*.14f;
        cam.transform.position=Pos+U*(eyeHeight+bob+landDip)+cam.transform.right*shakeX+U*shakeY;

        float targetRoll=wallRunning?(wallSide*wallRunTiltDeg):(sliding?-3.5f:Clamp(-lookDeltaSmooth.x*.45f,-3f,3f));
        camRoll=dt>0?Lerp(camRoll,targetRoll,dt*10f):targetRoll;
        cam.transform.rotation=Quaternion.Euler(pitch-recoil*(aiming?.36f:.62f)+shakeY*8f,yaw+shakeX*8f,camRoll);

        float horizSpd=motor?Vector3.ProjectOnPlane(velocity,U).magnitude:0;
        float targetFov=riding?73f:(aiming?54f:(tether?84f:(wallRunning||sliding?78f:(horizSpd>10.5f?75f:68f))));
        cam.fieldOfView=dt>0?Lerp(cam.fieldOfView,targetFov,dt*8f):targetFov;

        if(!riding&&rifle){
            scope=dt>0?Lerp(scope,aiming?1f:0f,dt*14f):(aiming?1f:0f);
            float idleBreath=Sin(Time.time*1.9f)*.0035f*(1-scope*.7f);
            float relPhase=reload>0?Sin(reload/1.32f*PI):0;
            float sprintLower=(!aiming&&horizSpd>10.5f&&motor.isGrounded&&!sliding)?1f:0f;
            Vector3 hipPos=V(.237f+Sin(.5f*pace)*.012f*sway-lookDeltaSmooth.x*.004f,
                             -.221f+idleBreath-.13f*relPhase+landDip*.18f+Sin(pace)*.009f*sway-.035f*sprintLower-lookDeltaSmooth.y*.003f,
                             .495f-.065f*recoil-.04f*grappleAnim);
            Vector3 adsPos=V(0f,-.118f+idleBreath*.25f,.39f-.028f*recoil);
            rifle.transform.localPosition=Vector3.Lerp(hipPos,adsPos,scope);

            Quaternion hipRot=Quaternion.Euler(-3f-4.5f*recoil-24f*relPhase+12f*sprintLower+grappleAnim*10f,
                                               -7f+15f*relPhase-18f*sprintLower-lookDeltaSmooth.x*1.1f,
                                               1f+48f*relPhase+8f*sprintLower+(wallRunning?-wallSide*6f:0));
            Quaternion adsRot=Quaternion.Euler(-1.2f*recoil,0,0);
            rifle.transform.localRotation=Quaternion.Slerp(hipRot,adsRot,scope);
        }
    }
    void Retry(bool fastMode=false){again=true;fastDemoNext=fastMode;Change("Campus");}
}
