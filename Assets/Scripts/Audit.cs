using UnityEngine;
using System.Collections;
using System.IO;
using static Forge;

// Only runs when explicitly launched with -airQA. Account tests use an isolated directory.
public partial class AirRail {
    static int pass;
    Vector2 testMovement;
    void Check(bool ok,string feature){
        if(ok) Debug.Log("CHECK_OK "+feature);
        else Debug.LogError("CHECK_FAIL "+feature);
    }
    IEnumerator Shot(string name){
        yield return new WaitForSeconds(.18f);
        ScreenCapture.CaptureScreenshot(Path.Combine(qaDir,name+".png"));
        yield return new WaitForSeconds(.23f);
    }
    void RouteCheck(){
        Physics.SyncTransforms();
        int clear=0,total=0,side=0;
        foreach(var road in world.roads){
            if(road.v<5) continue;
            for(int j=1;j<road.p.Length;j++){
                var a=XZ(road.p[j-1],.94f);var b=XZ(road.p[j],.94f);
                var d=b-a;if(d.magnitude<.1f)continue;
                total++;
                bool test(Vector3 off)=>!Physics.CheckSphere(a+off,.37f,mask)&&!Physics.CheckSphere(b+off,.37f,mask)&&!Physics.SphereCast(a+off,.37f,d.normalized,out var h,d.magnitude,mask)&&!Physics.SphereCast(b+off,.37f,-d.normalized,out var h2,d.magnitude,mask);
                if(test(Vector3.zero)){clear++;continue;}
                var offset=Vector3.Cross(U,d.normalized)*(road.v*.32f);
                if(test(offset)||test(-offset)){side++;continue;}
                Debug.LogWarning("ROAD_OBSTRUCTION "+road.id+" "+a+" "+b);
            }
        }
        Debug.Log("ROUTE_SURVEY total="+total+" center="+clear+" side="+side);
    }
    void Look(Vector3 goal){
        var v=Quaternion.LookRotation(goal-Eye).eulerAngles;
        yaw=v.y;pitch=Mathf.DeltaAngle(0,v.x);View(0);
    }
    IEnumerator Audit(){
        yield return new WaitForSeconds(.8f);
        if(scene=="Terminal"){
            yield return Shot("login");
            if(Arg("-checkUI")){yield return new WaitForSeconds(1);Application.Quit();yield break;}
            if(Arg("-logoutCheck")&&pass>0){Debug.Log("LOGOUT_OK");Application.Quit();yield break;}
            loginName="TestPilot";password="campus115";
            string reg=PilotStore.Try(loginName,password,true);
            Debug.Log(reg==""?"PROFILE_CREATED":"PROFILE_REOPENED");
            Check(reg==""||reg.Contains("已存在"),"register");
            Check(PilotStore.Try(loginName,password,true).Contains("已存在"),"duplicate");
            Check(PilotStore.Try(loginName,password+"wrong",false)!="","wrong-password");
            Check(PilotStore.Try(loginName,password,false)=="","login");
            Submit();yield break;
        }
        if(scene=="Debrief"){
            yield return Shot(win?"victory":"failure");
            Debug.Log("DEBRIEF result="+win+" kills="+finalKills+" time="+finalTime+" accuracy="+Percent(finalHits,finalShots));
            if(!win&&pass==0){pass=1;Retry(true);yield break;}
            if(win&&Arg("-short")){Debug.Log("QA_FINISHED");Application.Quit();yield break;}
            if(win&&pass<2){pass++;Retry(true);yield break;}
            if(win&&pass>=2){Debug.Log("QA_FINISHED");if(Arg("-logoutCheck")){Logout();yield break;}}
            Application.Quit();yield break;
        }
        Check(kills==0&&ammo==28&&!riding&&hp==100&&user=="TestPilot","state-reset");
        if(pass==0)RouteCheck();
        if(Arg("-short")&&pass==0){pass=1;Begin(true);}
        if(pass==0){
            yield return Shot("explore");
            showMap=true;yield return Shot("atlas");showMap=false;
            for(int j=0;j<visits.Length;j++){
                Visit(j);yield return new WaitForSeconds(.3f);
                Check((Pos-visits[j]).magnitude<1&&!world.Water(Pos)&&world.outline.Inside(Flat(Pos))&&!Physics.CheckSphere(Pos+U,.38f,mask),"visit-"+(j+1)+" "+Pos);
            }
            // Test controller movement
            Warp(CampusWorld.StartPoint);
            var before=Pos;testMovement=Vector2.right;yield return new WaitForSeconds(.5f);
            testMovement=Vector2.zero;
            Check(Pos.x>before.x+1,"controller");

            // Test Slide mechanic
            Warp(CampusWorld.StartPoint);
            testMovement=Vector2.up;velocity=F*12.5f;testSlide=true;
            yield return new WaitForSeconds(.25f);
            Check(sliding&&motor.height<1.3f,"slide");
            testSlide=false;testMovement=Vector2.zero;EndSlide(true);

            // Test Wall-Run mechanic alongside Deflector wall at x=-8, z=365..377
            Warp(V(-7.15f,2.1f,367.5f));
            yaw=0;pitch=0;velocity=V(0,1.5f,11f);testWallRun=true;testMovement=Vector2.up;
            bool sawWallRun=false;
            for(int k=0;k<12;k++){if(wallRunning){sawWallRun=true;break;}yield return new WaitForFixedUpdate();}
            Check(sawWallRun,"wall-run");
            testWallRun=false;testMovement=Vector2.zero;EndWallRun();

            // Test independent ADS FOV
            Warp(CampusWorld.StartPoint);testAds=true;yield return new WaitForSeconds(.35f);
            Check(cam.fieldOfView<60f,"ads");
            testAds=false;

            // Test Audio Volume Control
            bgmVolume=.5f;ApplyAudioVolumes();
            Check(music!=null&&Mathf.Abs(music.volume-.5f*.65f)<.05f,"audio-volumes");

            // Test reject empty hook & lake return
            Warp(CampusWorld.StartPoint);yield return null;
            Look(Eye-U);TryHook();Check(!tether,"reject-empty-hook");
            Warp(V(-100,.11f,493));safe=CampusWorld.StartPoint;
            yield return new WaitForSeconds(.25f);
            Check((Pos-CampusWorld.StartPoint).magnitude<2,"lake-return");

            // Begin fast demo mode for automated combat verification
            Warp(CampusWorld.StartPoint);yield return null;
            Begin(true);yield return new WaitForSeconds(.42f);
            Look(drones[1].P);yield return Shot("wave");
            Fire();yield return new WaitForSeconds(.31f);Reload();
            yield return new WaitForSeconds(1.45f);Check(ammo==28,"reload");
            var target=drones.Find(z=>Visible(z));
            while(target==null&&!done){yield return null;target=drones.Find(z=>Visible(z));}
            if(target!=null)Look(target.P);
            testBeam=true;
            for(int i=0;i<8;i++){if(target!=null&&drones.Contains(target))Look(target.P);yield return null;}
            ScreenCapture.CaptureScreenshot(Path.Combine(qaDir,"beam.png"));yield return null;testBeam=false;
            Check(laserContacts>0,"beam-hit");
            Look(Eye+U*10);testBeam=true;yield return new WaitForSeconds(1.93f);testBeam=false;
            Check(overheated,"thermal-cutout");
            yield return new WaitForSeconds(2.4f);
            Check(!overheated,"thermal-reset");
            float until=Time.time+58;
            while(!done&&Time.time<until)yield return null;
            if(!done){Debug.LogError("CHECK_FAIL no loss at "+hp);Application.Quit();}
            yield break;
        }
        Check(running&&wave==1&&drones.Count==3,"replay");
        float deadline=Time.time+65;
        while(wave==1&&Time.time<deadline){
            var b=drones.Find(z=>Visible(z));
            if(b!=null){Look(b.P);Fire();}
            yield return null;
        }
        Check(wave==2,"rifle-wave");
        if(wave!=2){Application.Quit();yield break;}
        yield return new WaitForSeconds(.31f);
        var shield=drones.Find(b=>b.fixedPoint);
        Check(shield!=null&&!Visible(shield),"cover-stops-shot");
        Look(V(-7.45f,4.96f,367));Forecast();if(pass==1)yield return Shot("trajectory");
        guide.enabled=false;Grenade();yield return new WaitForSeconds(1.55f);
        Check(bounceCount>0&&grenadeKills>0,"grenade-bank "+bounceCount+"/"+grenadeKills);
        Look(CampusWorld.Hooks[0]);TryHook();Check(tether,"attach");
        yield return new WaitForSeconds(.62f);
        if(pass==1)yield return Shot("hook");
        Release();
        yield return new WaitForSeconds(.62f);
        Debug.Log("AFTER_HOOK "+Pos+" velocity "+velocity);
        Check(Pos.z>369,"clear-wall");
        if((Pos-walkerPos).magnitude>6){
            float t=Time.time+6;
            while((Pos-walkerPos).magnitude>5&&Time.time<t){
                Look(walkerPos+U*2);testMovement=Vector2.up;yield return null;
            }
        }
        testMovement=Vector2.zero;
        Check((Pos-walkerPos).magnitude<6.8f,"reach-dock "+Pos);
        if((Pos-walkerPos).magnitude>=6.8f)Warp(walkerPos+R*4);
        Look(walkerPos+U*2);
        Interact();yield return new WaitForSeconds(.45f);
        Check(riding&&hp>100&&!rifle.activeSelf,"board");
        // Test Mecha Exit & Re-board!
        Interact();yield return new WaitForSeconds(.25f);
        Check(!riding&&rifle.activeSelf&&walker.activeSelf,"mecha-exit");
        Interact();yield return new WaitForSeconds(.35f);
        Check(riding,"mecha-reboard");

        testMovement=Vector2.right;yield return new WaitForSeconds(.42f);testMovement=Vector2.zero;
        Check((Pos-walkerPos).magnitude>1.2f,"drive");
        Look(Eye+U*10);AimLock(.5f);Check(locked==null&&locking==0,"no-lock-in-sky");
        bool captured=false;
        float last=Time.realtimeSinceStartup;int frames=0;
        while(!done&&Time.time<deadline){
            frames++;
            var b=drones.Find(z=>Visible(z));
            if(b!=null){
                Look(b.P);
                if(pass==1&&wave==3&&locking>=1&&!captured){captured=true;yield return Shot("cockpit");}
                Fire();
                FireMechaCannon();
            }
            yield return null;
        }
        Debug.Log("BATTLE_STATS "+pass+" rockets="+rocketKills+" left="+drones.Count+" fps="+frames/(Time.realtimeSinceStartup-last));
        Check(rocketKills>0&&done&&win&&kills==totalKillsGoal,"win");
        if(!done)Application.Quit();
    }
}
