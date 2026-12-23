using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using static Forge;

[System.Serializable]
public class Site {
    public int id,v;
    public string k,n;
    public Vector2[] p;
    public bool Inside(Vector2 a){
        bool r=false;
        for(int j=0,h=p.Length-1;j<p.Length;h=j++)
            if((p[j].y>a.y)!=(p[h].y>a.y)&&a.x<(p[h].x-p[j].x)*(a.y-p[j].y)/(p[h].y-p[j].y)+p[j].x)r=!r;
        return r;
    }
    public Vector2 Center(){
        Vector2 lo=p[0],hi=lo;
        foreach(var a in p){lo=Vector2.Min(lo,a);hi=Vector2.Max(hi,a);}
        return (lo+hi)/2;
    }
}
[System.Serializable]
public class Survey {
    public Site[] items;
    public static Survey Load()=>JsonUtility.FromJson<Survey>(Resources.Load<TextAsset>("Campus").text);
}
public partial class CampusWorld {
    public Site outline,lake,plaza;
    public readonly List<Site> sports=new List<Site>(), roads=new List<Site>(), islands=new List<Site>(), buildings=new List<Site>();
    readonly Transform root;
    readonly bool full;
    readonly System.Random random=new System.Random(115);
    float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
    const int stone=0xeee1c8,red=0xa94e3d,brick=0xb86248,slate=0x374956,ink=0x253648;
    public static readonly Vector3 StartPoint=V(0,.18f,352),Dock=V(14,0,390);
    public static readonly Vector3[] Hooks={V(0,13,382),V(-21,11,368),V(26,15,373),V(-32,16,389)};
    public bool externalSceneActive;
    public CampusWorld(Transform t,bool interactive){
        root=t;full=interactive;
        var all=Survey.Load().items;
        foreach(var s in all){
            switch(s.k){
                case "campus":outline=s;break;
                case "lake":lake=s;break;
                case "island":islands.Add(s);break;
                case "plaza":plaza=s;break;
                case "block":buildings.Add(s);break;
                case "road":roads.Add(s);break;
                case "sport":sports.Add(s);break;
            }
        }
        // If Codex provides an external campus scene prefab or CodexCampusRoot, skip procedural geometry to avoid duplicates.
        var extRoot=GameObject.Find("CodexCampusRoot");
        if(!extRoot){
            var extPrefab=Resources.Load<GameObject>("Prefabs/CampusSceneOverride");
            if(extPrefab){extRoot=Object.Instantiate(extPrefab,root,false);extRoot.name="CodexCampusRoot";}
        }
        if(extRoot){
            externalSceneActive=true;
            Solid(root,"GroundSafety",V(0,-.6f,600),V(2200,1,2200));
            Debug.Log("CAMPUS_EXTERNAL_OVERRIDE active=true");
            return;
        }
        var geo=new Forge();
        geo.Face(V(0,-.085f,620),R*3400,-F*3200,0x799164,5);
        var land=new Forge();
        foreach(var s in all) {
            switch(s.k){
                case "campus":geo.Cap(s.p,-.028f,0x7ca04b,5);break;
                case "lake":geo.Cap(s.p,.009f,0x3ca4aa,2);break;
                case "island":geo.Cap(s.p,.036f,0x719c53,5);break;
                case "plaza":geo.Cap(s.p,.062f,0xd9d3c6,1);break;
                case "lot":geo.Cap(s.p,-.009f,0x93989c);break;
                case "sport":geo.Cap(s.p,-.006f,0xc47159);break;
            }
        }
        geo.Finish("01 · Shore / 6 islands / field",root,false,false).layer=9;
        Solid(root,"Ground",V(0,-.5f,600),V(2200,1,2200));
        foreach(var s in roads)Road(s,land);
        land.Finish("02 · Streets and paths",root,false,false).layer=9;
        foreach(var b in buildings){
            if(b.id==295276940)Pavilion(b);
            else if(b.id==295500365)Library(b);
            else if(b.id==295507413)Portal();
            else Block(b);
        }
        Athletics(all);Landscape();Lakeside();Arena();
        Debug.Log($"CAMPUS_READY blocks={buildings.Count} paths={roads.Count} islands={islands.Count}");
    }
    public bool Water(Vector3 pos){
        var p=Flat(pos);if(!lake.Inside(p)||plaza.Inside(p))return false;
        foreach(var a in islands)if(a.Inside(p))return false;
        foreach(var r in roads)if(OnRoad(p,r,.25f))return false;
        return true;
    }
    public static bool OnRoad(Vector2 p,Site r,float margin){
        float width=r.v*.5f+margin;
        for(int j=1;j<r.p.Length;j++){
            var d=r.p[j]-r.p[j-1];var a=p-r.p[j-1];
            if((a-d*Clamp01(Vector2.Dot(a,d)/Max(.001f,d.sqrMagnitude))).sqrMagnitude<width*width)return true;
        }
        return false;
    }
    void Road(Site r,Forge g){
        bool car=r.v>=5;float y=car?.047f:.028f;
        for(int j=1;j<r.p.Length;j++){
            var a=XZ(r.p[j-1],y);var b=XZ(r.p[j],y);
            var f=(b-a).normalized;var right=Vector3.Cross(U,f);
            var p=(a+b)*.5f;float span=(b-a).magnitude;
            if(span<.1f)continue;
            g.Face(p,right*r.v,-f*(span+.48f),car?0x596069:0xd1c5ae,car?0:1);
            if(car){
                for(int k=-1;k<=1;k+=2)g.Face(p+right*k*(r.v*.5f-.3f)+U*.007f,right*.115f,-f*span,0xe6dac2);
                if(span>12)for(float s=3;s<span-2;s+=6)
                    g.Face(a+f*s+U*.008f,right*.14f,-f*2.75f,0xe2bc64);
            }
            if(lake.Inside(Flat(p))&&!plaza.Inside(Flat(p))) {
                g.Face(p+U*.011f,right*r.v,-f*(span+.45f),0xc8aa83,1);
            }
        }
    }
    void Block(Site s){
        // Keep a usable lane where survey road nodes coincide with building walls.
        for(int i=0;i<s.p.Length;i++){
            if(s.id==850827667)s.p[i].x=Max(118,s.p[i].x);
            if(s.id==850827669)s.p[i].x=Min(108,s.p[i].x);
            if(s.id==936996488)s.p[i].x=Max(-19,s.p[i].x);
        }
        bool lib=s.id==295500365;
        bool dorm=s.n.StartsWith("宿舍");
        bool elevated=s.id==971945436||s.id==971945437||s.id==939981694||s.id==845003480;
        var shell=new Forge();var trim=new Forge();
        float low=elevated?5:0,level=lib?5.5f:dorm?3.1f:3.85f;
        float h=level*s.v;
        int wall=lib?0xf2ddbb:dorm?0xd6c9b9:(s.id%2==0?0xdeddd2:0xc9b19a);
        if(s.id==295503724||s.id==295503718)wall=0xd0dae1;
        var p=s.p;var sign=Sign(Area(p));
        shell.Cap(p,h,0x66737b);
        bool detailed=full && (s.Center().y<685||dorm);
        if(s.v>=3){
            var top=XZ(s.Center(),h);
            if(s.Inside(Flat(top))){trim.Box(top+U*1.34f,V(5.8f,2.68f,6.5f),0xc2bbac,8);trim.Box(top+U*2.72f,V(6.33f,.26f,7.05f),slate);}
        }
        for(int j=0;j<p.Length;j++){
            var a=XZ(p[j]);var b=XZ(p[(j+1)%p.Length]);
            float L=Vector3.Distance(a,b); if(L<.05f)continue;
            var t=(b-a)/L;var outDir=Vector3.Cross(U,t)*sign;
            Vector3 mid=(a+b)*.5f;
            shell.Face(mid+U*((h+low)*.5f),t*(L*sign),U*(h-low),wall,8);
            // Thin visual layers on the outward side, simple collision shell underneath.
            trim.Face(mid+outDir*.08f+U*(low+.55f),t*L,U*1.1f,slate);
            float yaw=Atan2(-t.z,t.x)*Rad2Deg;
            if(detailed)trim.Box(mid+U*h,V(L+.35f,.58f,1.2f),lib?red:stone,0,yaw);
            if(detailed&&L>25){
                var wing=a+t*3+outDir*.5f;
                trim.Box(wing+U*h*.5f,V(6.23f,h+1.2f,1.07f),0xe3dfd6,8,yaw);
                trim.Box(wing+outDir*.59f+U*h*.51f,V(1.37f,h*.949f,.3f),0x29465d,3,yaw);
                for(int kk=0;kk<s.v;kk++)trim.Box(wing+outDir*.8f+U*level*kk,V(1.49f,.18f,.28f),0x96a5ab,0,yaw);
                for(int kk=0;kk<4;kk++)trim.Box(wing+t*(8+kk*4)+U*(h+.96f),V(3,1.92f,2),0xa7a6a0,0,yaw);
            }
            if(L<2.3f)continue;
            int bays=Max(1,RoundToInt(L/(lib?4:3.45f)));
            float step=L/bays;
            for(int fl=elevated?2:0;fl<s.v;fl++){
                float y=level*(fl+.51f);
                var strip=mid+outDir*.044f+U*y;
                trim.Face(strip,t*(L-.25f),U*(level*.59f),lib?0x316079:0x375263,3);
                trim.Face(mid+outDir*.14f+U*(y-level*.34f),t*L,U*.27f,stone);
                for(int k=0;k<bays;k++){
                    var q=a+t*((k+.5f)*step)+U*y+outDir*.093f;
                    if(detailed){
                        trim.Face(q,t*.09f,U*(level*.6f),0xc4d6d2);
                        trim.Face(q+U*.51f,t*step,U*.075f,0xd1d6cd);
                    }
                    if(dorm&&detailed&&L>12&&fl>0){
                        trim.Box(q+outDir*.37f-U*.93f,V(step-.09f,.16f,.91f),0xe5ddc8,0,yaw);
                        trim.Face(q+outDir*.8f-U*.13f,t*step,U*.071f,ink);
                        trim.Face(q+outDir*.8f-U*.58f,t*step,U*.045f,ink);
                        for(int bar=-3;bar<=3;bar++)trim.Face(q+outDir*.81f+t*(step*bar/7f)-U*.54f,t*.045f,U*.84f,slate);
                        if(k%2==0){
                            var ac=q+t*step*.34f+outDir*.42f-U*.49f;
                            trim.Box(ac,V(.81f,.64f,.43f),stone,0,yaw);
                            for(int row=0;row<6;row++)trim.Face(ac+outDir*.22f+U*(row-2.5f)*.074f,t*.66f,U*.029f,slate);
                        }
                    }
                    if(fl==0&&k==bays/2&&L>16&&!elevated){
                        trim.Face(q+outDir*.17f-.27f*U,t*step,U*3.36f,ink);
                        trim.Box(q+outDir*1.5f+U*1.4f,V(step*1.6f,.3f,3.5f),red,0,yaw);
                    }
                }
            }
            for(int k=0;k<=bays;k++){
                var q=a+t*(k*step)+outDir*.12f+U*((h+low)*.5f);
                float wide=lib?.65f:(k%4==0?.83f:.48f);
                if(detailed)trim.Box(q,V(wide,h-low,lib?1.24f:.42f),k%4==0?0xb4a491:0xe3ded5,8,yaw);
                else trim.Face(q,t*wide,U*(h-low),wall);
            }
        }
        shell.Finish(s.n!=""?s.n:"Building "+s.id,root,full);
        trim.Finish("Facade "+s.id,root,false,detailed);
    }
    void Landscape(){
        var g=new Forge();
        void Tree(Vector3 p){
            var local=(p-V(0,0,392)).sqrMagnitude<330*330 || p.z<175&&Abs(p.x)<155;
            float h=local?Rand(7,13):Rand(6.5f,10);
            Crown(g,p,h,local);
        }
        int tile=0;
        foreach(var r in roads){
            if(r.v<5)continue;
            for(int j=1;j<r.p.Length;j++){
                var a=XZ(r.p[j-1]);var b=XZ(r.p[j]);var f=(b-a).normalized;var right=Vector3.Cross(U,f);
                for(float s=5;s<(b-a).magnitude-4;s+=8.5f)for(int side=-1;side<=1;side+=2){
                    Vector3 p=a+s*f+right*side*(r.v*.5f+2);
                    if(buildings.Exists(b=>b.Inside(Flat(p)))||sports.Exists(c=>c.Inside(Flat(p)))||(Abs(p.x-315)<47&&Abs(p.z-987)<94))continue;
                    if((Abs(p.x)<14&&p.z<86)||lake.Inside(Flat(p))||plaza.Inside(Flat(p))||roads.Exists(o=>o!=r&&OnRoad(Flat(p),o,1)))continue;
                    Tree(p);
                    if(g.Count>53000){g.Finish("Avenue "+tile++,root);g=new Forge();}
                }
            }
        }
        foreach(var island in islands){
            var p=island.Center();
            for(int j=0;j<102;j++){
                var a=p+new Vector2(Rand(-28,28),Rand(-26,26));
                if(island.Inside(a)&&Abs(a.x)>9&&!roads.Exists(r=>OnRoad(a,r,.3f)))Tree(XZ(a));
                if(g.Count>55000){g.Finish("Island "+tile++,root);g=new Forge();}
            }
        }
        for(int j=0;j<2100;j++){
            var p=new Vector2(Rand(-540,540),Rand(-70,1470));
            if(plaza.Inside(p)||lake.Inside(p)||sports.Exists(s=>s.Inside(p))||(Abs(p.x-315)<47&&Abs(p.y-987)<94)||roads.Exists(r=>OnRoad(p,r,1.65f))||buildings.Exists(b=>b.Inside(p)))continue;
            if(Abs(p.x)<30 && p.y<420)continue;
            Tree(XZ(p));
            if(g.Count>53000){g.Finish("Canopy "+tile++,root);g=new Forge();}
        }
        if(g.Count>0)g.Finish("Canopy "+tile,root);
    }
    public const int cyan=0x40ecff,orange=0xff6426;
    void Arena(){
        var g=new Forge();
        // Recessed plaza inlays, docking pad and wayfinding
        g.Ring(Dock+U*.085f,5.6f,5.6f,.038f,32,ink);
        g.Ring(Dock+U*.13f,5.1f,5.1f,.018f,32,cyan,4);
        g.Ring(Dock+U*.15f,4.98f,4.98f,.01f,32,slate);
        for(int j=0;j<12;j++)g.Box(V(0,.086f,348+j*4),V(.18f,.02f,1.8f),0xffaa34);
        for(int k=-1;k<=1;k+=2){
            g.Box(V(k*8,.08f,365),V(.12f,.02f,43),slate);
            for(int j=0;j<7;j++){
                var p=V(k*(37+j*5),0,358+j*3);
                g.Box(p+U*.35f,V(4,.7f,2),stone);
                g.Box(p+U*.94f,V(3.84f,.49f,1.88f),0x548451);
                if(full)Solid(root,"Planter",p+U*.55f,V(4,1.1f,2));
                if(j%2==0){
                    g.Ring(p,.11f,.08f,6,8,slate);
                    g.Box(p+6*U,V(1.4f,.25f,.36f),slate);
                    g.Box(p+5.85f*U,V(1.25f,.08f,.3f),0xffeba8,4);
                }
            }
        }
        for(int j=0;j<Hooks.Length;j++){
            var a=Hooks[j];float width=j==0?12:5.4f;
            for(int k=-1;k<=1;k+=2){
                var p=V(a.x+k*width*.5f,0,a.z);
                g.Box(p+U*a.y*.5f,V(.64f,a.y,.72f),ink,6);
                g.Box(p+U*1.25f,V(1.35f,2.5f,1.4f),slate);
                g.Box(p+U*2,V(1.39f,.25f,1.5f),orange);
                g.Beam(p+U*(a.y-2),p-R*k*2+U*a.y,.37f,.37f,stone);
                if(full)Solid(root,"Anchor post",p+U*a.y*.5f,V(.82f,a.y,.86f));
            }
            g.Box(a,V(width+1,.8f,1),slate,6);
            g.Box(a-F*.51f,V(width,.12f,.06f),cyan,4);
            g.Box(a,V(1.4f,1.4f,1.4f),ink,6,0,0,45);
            g.Box(a,V(.86f,.86f,1.46f),cyan,4,0,0,45);
            if(full)Solid(root,"Anchor beam",a,V(width+1,.82f,1));
        }
        void Cover(Vector3 p,float w,float h,float angle){
            Quaternion q=Quaternion.Euler(0,angle,0);
            var o=p+U*h/2;
            g.Box(o,V(w,h,.85f),ink,6,angle);
            for(int j=0;j<4;j++){
                var t=o+q*R*((j-1.5f)*w/4);
                g.Box(t,V(w/4-.09f,h-.46f,.91f),0x60717b,6,angle);
                g.Box(t+U*(h*.5f-.46f),V(w/4-.1f,.17f,.95f),orange,4,angle);
                g.Box(t-U*(h*.5f-.49f),V(w/4-.1f,.27f,.95f),stone,0,angle);
            }
            for(int face=-1;face<=1;face+=2){
                var n=q*F*face;var d=q*R;
                for(int j=0;j<4;j++){
                    float panel=w/4;var baseP=o+n*.466f+d*((j-1.5f)*panel);
                    g.Box(baseP-U*h*.34f,V(panel-.22f,.24f,.06f),ink,6,angle);
                    for(int k=-2;k<=2;k++)g.Box(baseP-U*h*.34f+n*.04f+d*k*.124f,V(.06f,.16f,.02f),orange,0,angle,0,25);
                    for(int side=-1;side<=1;side+=2){
                        var loc=baseP+d*side*(panel*.5f-.19f);
                        g.Box(loc,V(.077f,h*.61f,.055f),slate,6,angle);
                        for(int direction=-1;direction<=1;direction+=2)
                            g.Box(loc+U*direction*h*.266f+n*.044f,V(.112f,.112f,.052f),stone,6,angle,0,45);
                    }
                    for(int m=0;m<3;m++)g.Box(baseP+U*(h*.268f-.095f*m),V(panel*.53f,.041f,.05f),ink,6,angle);
                }
            }
            Solid(root,"Deflector",o,V(w,h,.96f),angle);
        }
        Cover(V(0,0,369),9,4.5f,0);
        Cover(V(-8,0,371),12,5,90);
        Cover(V(10.5f,0,373),12,5,90);
        Cover(V(18,0,361),6,2,16);
        Cover(V(-17,0,389),7,2,-20);
        g.Finish("03 · Skyhook training range",root);
        AirRail.Signboard("01   /   临 水 广 场",V(0,2.25f,368.42f),0,.56f,0xffffff);
    }
}
