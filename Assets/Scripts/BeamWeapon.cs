using UnityEngine;
using static UnityEngine.Mathf;
using static Forge;

public partial class AirRail {
    LineRenderer coreBeam,haloBeam,refCoreBeam,refHaloBeam;
    float heat,pulseIn;
    bool overheated,testBeam,laserReflecting;
    int laserContacts;
    void MountEmitter(){
        haloBeam=Line("Emitter / halo",.077f,0xe32647);
        coreBeam=Line("Emitter / core",.024f,0xfff7c2);
        refHaloBeam=Line("Emitter / reflectHalo",.062f,0x32e6dc);
        refCoreBeam=Line("Emitter / reflectCore",.020f,0xffffff);
        var tint=new Color(1,.035f,.07f,.54f);
        var refTint=new Color(.2f,.9f,.86f,.58f);
        haloBeam.startColor=haloBeam.endColor=tint;
        refHaloBeam.startColor=refHaloBeam.endColor=refTint;
        coreBeam.sortingOrder=1;refCoreBeam.sortingOrder=1;
        coreBeam.enabled=haloBeam.enabled=refCoreBeam.enabled=refHaloBeam.enabled=false;
    }
    void BeamTick(float dt,bool firing){
        bool active=firing&&!riding&&!overheated&&cool<=0&&reload<=0&&!done;
        coreBeam.enabled=haloBeam.enabled=active;
        laserReflecting=false;
        pulseIn-=dt;
        if(!active){
            refCoreBeam.enabled=refHaloBeam.enabled=false;
            heat=MoveTowards(heat,0,dt*.41f);
            if(heat<.18f)overheated=false;
            return;
        }
        heat=Min(1,heat+dt*.56f);
        if(heat>=1){overheated=true;Tip("激光过热    /    正在散热，可切换步枪",1.9f);}
        Vector3 origin=rifleMuzzle?rifleMuzzle.position:rifle.transform.TransformPoint(V(-.042f,-.035f,.451f));
        bool contact=Physics.Raycast(Eye,Aim,out var h,155,mask);
        var end=contact?h.point:Eye+Aim*155;
        coreBeam.SetPosition(0,origin);haloBeam.SetPosition(0,origin);
        coreBeam.SetPosition(1,end);haloBeam.SetPosition(1,end);
        haloBeam.widthMultiplier=.073f+.017f*Sin(Time.time*49);

        // Reflective surface bounce off angled metallic Deflector walls or reflective architecture!
        RaycastHit refHit=default;
        bool refContact=false;
        if(contact&&h.collider&&h.collider.name.Contains("Deflector")&&Abs(h.normal.y)<.3f){
            Vector3 refDir=Vector3.Reflect(Aim,h.normal);
            Vector3 refStart=h.point+h.normal*.04f;
            refContact=Physics.Raycast(refStart,refDir,out refHit,95,mask);
            Vector3 refEnd=refContact?refHit.point:refStart+refDir*95;
            refCoreBeam.SetPosition(0,refStart);refHaloBeam.SetPosition(0,refStart);
            refCoreBeam.SetPosition(1,refEnd);refHaloBeam.SetPosition(1,refEnd);
            refCoreBeam.enabled=refHaloBeam.enabled=true;
            laserReflecting=true;
        }else{
            refCoreBeam.enabled=refHaloBeam.enabled=false;
        }

        if(pulseIn>0)return;
        pulseIn=.10f;shots++;Play("beam",.42f);
        if(contact){
            Burst(end,0xff6058,7,.25f);
            var b=drones.Find(z=>z.hit==h.collider);
            if(b!=null){hits++;laserContacts++;Damage(b,18,Kind.Laser);}
        }
        if(laserReflecting&&refContact){
            Burst(refHit.point,0x32e6dc,7,.24f);
            var rb=drones.Find(z=>z.hit==refHit.collider);
            if(rb!=null){hits++;laserContacts++;Damage(rb,22,Kind.Laser);}
        }
    }
}
