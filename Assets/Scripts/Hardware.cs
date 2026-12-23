using UnityEngine;
using static Forge;
using static UnityEngine.Mathf;

public static class Hardware {
    const int carbon=0x162938,gun=0x324453,edge=0x688095,white=0xf0efdd,signal=0xff632c,ice=0x4af6ff,black=0x091723;
    static void Tube(Forge g,Vector3 pivot,Vector3 axis,float r,float length,int col,int n=16,float r2=-1){
        var q=Quaternion.LookRotation(axis);var front=pivot+axis.normalized*length;
        if(r2<0)r2=r;
        Vector3 Rad(int i)=>q*V(Cos(i*PI*2/n),Sin(i*PI*2/n),0);
        for(int j=0;j<n;j++){
            var a=Rad(j);var b=Rad(j+1);
            g.Quad(pivot+a*r,pivot+b*r,front+b*r2,front+a*r2,col,6);
            g.Tri(front,front+a*r2,front+b*r2,col,6);
        }
    }
    static Transform Mount(Transform parent,string name,Vector3 localPos,Vector3? localEuler=null){
        var existing=parent.Find(name);
        if(existing)return existing;
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.localPosition=localPos;
        if(localEuler.HasValue)go.transform.localEulerAngles=localEuler.Value;
        return go.transform;
    }
    static GameObject TryPrefab(string resourcePath,Transform parent){
        var prefab=Resources.Load<GameObject>(resourcePath);
        if(!prefab)return null;
        var inst=Object.Instantiate(prefab,parent,false);
        inst.name=prefab.name;
        return inst;
    }
    public static GameObject Carbine(Transform parent){
        var ext=TryPrefab("Prefabs/R07_Weapon",parent);
        if(ext){
            Mount(ext.transform,"Muzzle",V(0,0,.56f));
            Mount(ext.transform,"ShellEject",V(.068f,.025f,.06f));
            Mount(ext.transform,"Sight",V(0,.115f,.058f));
            Mount(ext.transform,"HookOrigin",V(-.08f,-.05f,.35f));
            return ext;
        }
        var g=new Forge();
        // Bullpup chassis, sight hood and lower launcher. Local +Z is bore.
        g.Box(V(0,0,.1f),V(.116f,.127f,.48f),carbon,6);
        g.Box(V(0,.012f,.015f),V(.127f,.082f,.285f),white,6);
        g.Box(V(0,.032f,.19f),V(.13f,.089f,.115f),signal,6);
        g.Box(V(0,.014f,.318f),V(.122f,.115f,.153f),gun,6);
        g.Box(V(0,-.075f,.235f),V(.102f,.077f,.342f),black,6);
        for(int i=0;i<7;i++){
            g.Box(V(0,-.075f,.31f+.014f*i),V(.108f,.085f,.009f),edge,6);
            g.Box(V(0,.078f,.18f+.027f*i),V(.078f,.019f,.013f),black,6);
        }
        g.Box(V(0,0,.444f),V(.071f,.069f,.155f),black,6);
        g.Box(V(0,0,.495f),V(.083f,.081f,.075f),gun,6);
        g.Box(V(0,0,.464f),V(.086f,.083f,.008f),ice,4);
        g.Box(V(0,.077f,.05f),V(.098f,.043f,.148f),gun,6);
        g.Box(V(0,.136f,.058f),V(.108f,.016f,.069f),carbon,6);
        foreach(int k in new[]{-1,1}){
            g.Box(V(k*.046f,.11f,.058f),V(.016f,.059f,.069f),black,6);
            g.Box(V(k*.045f,.111f,.022f),V(.007f,.024f,.004f),ice,4);
            g.Box(V(k*.065f,.014f,.012f),V(.013f,.047f,.179f),gun,6);
            for(int j=0;j<5;j++)g.Box(V(k*.073f,.014f,-.05f+.026f*j),V(.006f,.021f,.011f),j<3?ice:black,j<3?4:0,0,-18);
            for(int j=0;j<4;j++)g.Box(V(k*.061f,.018f,.264f+.028f*j),V(.008f,.044f,.015f),black,6,0,25);
        }
        g.Box(V(0,.036f,-.128f),V(.108f,.06f,.045f),gun,6);
        g.Box(V(0,.04f,-.152f),V(.074f,.022f,.006f),black);
        g.Box(V(0,.04f,-.157f),V(.055f,.006f,.004f),ice,4);
        g.Box(V(-.027f,-.147f,.245f),V(.107f,.102f,.135f),carbon,6);
        for(int j=0;j<4;j++)g.Box(V(-.077f,-.1f,.191f+.03f*j),V(.04f,.08f,.026f),gun,6);
        g.Beam(V(-.32f,-.38f,-.1f),V(-.05f,-.15f,.24f),.13f,.115f,carbon,6);
        g.Beam(V(-.127f,-.216f,.14f),V(-.087f,-.18f,.19f),.137f,.129f,signal,6);
        for(int j=0;j<8;j++){
            float z=-.113f+j*.0155f;
            g.Box(V(0,.066f,z),V(.075f,.009f,.009f),edge,6);
        }
        foreach(int k in new[]{-1,1}){
            Tube(g,V(k*.048f,.088f,.056f),R*k,.019f,.012f,edge);
            Tube(g,V(k*.06f,.088f,.056f),R*k,.015f,.004f,black,10);
            for(int i=0;i<4;i++){
                var p=V(k*.07f,i%2==0?.035f:-.007f,i<2?-.069f:.094f);
                Tube(g,p,R*k,.0041f,.0035f,edge,8);
                Tube(g,p+R*k*.0035f,R*k,.0021f,.0007f,black,6);
            }
            for(int i=0;i<5;i++)g.Box(V(k*.067f,.025f,.145f+.017f*i),V(.005f,.056f,.009f),black,6,0,-28);
            g.Box(V(k*.057f,.115f,.058f),V(.005f,.01f,.048f),signal,6);
        }
        g.Box(V(0,.069f,-.127f),V(.099f,.005f,.016f),signal,6);
        for(int i=0;i<3;i++)g.Box(V(-.049f+i*.045f,-.012f,-.142f),V(.012f,.043f,.02f),edge,6);
        Tube(g,V(0,0,.52f),F,.041f,.066f,carbon,12,.034f);
        var root=g.Finish("WeaponRoot",parent,false,false);
        // Standardized mount nodes per IntegrationContract.md
        Mount(root.transform,"Grip_R",V(0,-.09f,-.04f));
        Mount(root.transform,"Grip_L",V(-.03f,-.12f,.22f));
        Mount(root.transform,"Muzzle",V(0,0,.56f));
        Mount(root.transform,"Magazine",V(0,-.095f,-.09f));
        Mount(root.transform,"Sight",V(0,.115f,.058f));
        Mount(root.transform,"ShellEject",V(.068f,.025f,.06f));
        Mount(root.transform,"HookOrigin",V(-.08f,-.05f,.35f));
        return root;
    }
    public static GameObject Walker(Transform t){
        var ext=TryPrefab("Prefabs/M03_Mecha",t);
        if(ext){
            Mount(ext.transform,"CameraMount",V(0,3.58f,0));
            Mount(ext.transform,"ExitPoint",V(-2.6f,.2f,1.8f));
            return ext;
        }
        var g=new Forge();
        g.Box(V(0,2.1f,0),V(2.65f,1.45f,2.45f),carbon,6);
        g.Box(V(0,3.54f,0),V(3.44f,2.26f,2.35f),white,6);
        g.Box(V(0,3.5f,-1),V(2.79f,1.82f,1.4f),black,6,0,14);
        g.Box(V(0,3.85f,-1.59f),V(2.38f,.85f,.38f),0x135778,3,0,14);
        g.Box(V(0,3.62f,-1.86f),V(2.13f,.14f,.09f),ice,4);
        g.Box(V(0,2.85f,-1.35f),V(2.25f,.59f,.81f),signal,6);
        for(int s=-1;s<=1;s+=2){
            g.Box(V(s*1.13f,.42f,0),V(1.43f,.81f,3.4f),gun,6);
            g.Box(V(s*1.13f,1.26f,0),V(1.1f,1.09f,2.92f),carbon,6);
            g.Box(V(s*1.13f,1.41f,-1.13f),V(.97f,1.27f,1.02f),white,6,0,18);
            g.Box(V(s*1.13f,1.01f,-1.83f),V(.63f,.11f,.04f),ice,4);
            g.Box(V(s*2.04f,3.68f,0),V(1.17f,1.45f,2.3f),signal,6);
            g.Box(V(s*2.18f,4.4f,0),V(1.34f,.16f,2.45f),white,6);
            g.Box(V(s*2.04f,3.68f,-1.19f),V(1.03f,1.17f,.28f),gun,6);
            for(int j=0;j<4;j++){
                var p=V(s*2.04f+(j%2-.5f)*.46f,3.68f+(j/2-.5f)*.51f,-1.4f);
                g.Box(p,V(.305f,.305f,.32f),black,6,0,0,45);
                g.Box(p-.17f*F,V(.145f,.145f,.1f),signal,4);
            }
            for(int j=0;j<7;j++)g.Box(V(s*1.84f,.48f,-1.35f+j*.45f),V(.14f,.71f,.29f),black,6);
        }
        for(int s=-1;s<=1;s+=2){
            var side=R*s;
            var hub=side*1.48f+U*2.25f;
            Tube(g,hub,side,.68f,.47f,edge,18);
            Tube(g,hub+.47f*side,side,.58f,.08f,black);
            Tube(g,hub+.55f*side,side,.46f,.05f,signal,8);
            Tube(g,hub+.60f*side,side,.29f,.13f,carbon,12);
            for(int k=0;k<8;k++){
                var a=hub+side*.57f+(F*Cos(k*PI/4)+U*Sin(k*PI/4))*.51f;
                Tube(g,a,side,.046f,.06f,white,6);
            }
            for(int k=0;k<4;k++){
                var p=V(s*2.04f+(k%2-.5f)*.46f,3.68f+(k/2-.5f)*.51f,-1.47f);
                Tube(g,p,-F,.214f,.13f,edge,12);
                Tube(g,p-F*.13f,-F,.176f,.032f,black);
                Tube(g,p-F*.163f,-F,.104f,.102f,signal,14,.04f);
            }
            g.Box(V(s*2.63f,3.71f,0),V(.14f,1.08f,1.85f),gun,6);
            for(int k=0;k<7;k++){
                g.Box(V(s*2.71f,3.73f,-.68f+.21f*k),V(.045f,.91f,.11f),black,6,0,-18);
                g.Box(V(s*1.13f,1.45f,-1.70f+.027f*k),V(.60f,.045f,.14f),gun,6,0,18);
            }
            g.Box(V(s*1.13f,.45f,-1.73f),V(1.28f,.58f,.24f),carbon,6);
            for(int k=0;k<5;k++)g.Box(V(s*1.13f+(k-2)*.20f,.45f,-1.86f),V(.115f,.33f,.052f),signal,6,0,0,-26);
            Tube(g,V(s*1.22f,4.58f,.62f),U,.088f,.28f,gun);
            Tube(g,V(s*1.22f,4.86f,.62f),U,.023f,s==1?.79f:.46f,carbon);
            g.Beam(V(s*1.17f,3.29f,-1.78f),V(s*1.17f,4.36f,-1.55f),.14f,.16f,white,6);
            g.Beam(V(s*.56f,1.2f,-.78f),V(s*.69f,2.72f,-1.32f),.19f,.16f,edge,6);
        }
        g.Box(V(0,4.59f,-.68f),V(2.69f,.24f,1.42f),gun,6);
        for(int j=0;j<9;j++)g.Box(V((j-4)*.218f,2.86f,-1.78f),V(.143f,.36f,.12f),black,6,0,0,-18);
        var root=g.Finish("MechRoot",t);
        // Standardized Mecha mount nodes per IntegrationContract.md
        Mount(root.transform,"Torso",V(0,3.2f,0));
        Mount(root.transform,"Cockpit",V(0,3.58f,-.6f));
        Mount(root.transform,"PilotSeat",V(0,3.2f,-.4f));
        Mount(root.transform,"CameraMount",V(0,3.58f,0));
        Mount(root.transform,"Weapon_L",V(-2.1f,2.8f,-1.6f));
        Mount(root.transform,"Weapon_R",V(2.1f,2.8f,-1.6f));
        Mount(root.transform,"Missile_L",V(-2.04f,3.68f,-1.55f));
        Mount(root.transform,"Missile_R",V(2.04f,3.68f,-1.55f));
        Mount(root.transform,"ExitPoint",V(-2.6f,.2f,1.8f));
        return root;
    }
    // variant: 0=Patrol, 1=Fast Interceptor (cyan), 2=Heavy Armored (orange/dark), 3=Elite Boss (1.65x)
    public static GameObject Drone(Transform parent,int variant=0){
        var g=new Forge();
        int hull=variant==1?0x193647:variant==2?0x262428:variant==3?0x111a26:carbon;
        int trim=variant==1?ice:variant==2?0xd9581e:variant==3?0xff3824:signal;
        int eyeCol=variant==1?ice:variant==3?0xff1e38:0xff4016;
        int plate=variant==2?gun:white;
        g.Box(Vector3.zero,V(1.94f,.85f,1.32f),hull,6);
        g.Box(.39f*U,V(1.44f,.28f,1.1f),plate,6);
        g.Box(-.51f*U,V(1.04f,.29f,1.01f),trim,6);
        g.Box(.68f*F,V(1.46f,.29f,.13f),eyeCol,4);
        g.Box(.75f*F,V(.59f,.14f,.05f),variant==1?0xe0ffff:0xffd348,4);
        if(variant==2||variant==3){
            // Heavy side armor plates and top shield crest
            g.Box(.62f*U,V(1.1f,.26f,.95f),trim,6);
            foreach(int s in new[]{-1,1})g.Box(V(s*1.08f,.12f,.22f),V(.32f,.95f,1.45f),gun,6);
        }
        if(variant==3){
            // Elite Boss energy reactor ring and dual underslung cannons
            g.Ring(V(0,.78f,0),.65f,.45f,.24f,12,0x32e6dc,4);
            foreach(int s in new[]{-1,1})Tube(g,V(s*.78f,-.46f,.62f),F,.13f,.65f,black,10);
        }
        for(int s=-1;s<=1;s+=2){
            g.Box(R*s*1.14f,V(.4f,1.23f,1.03f),trim,6,0,0,-s*20);
            g.Box(V(1.54f*s,.04f,0),V(.5f,.57f,1.63f),plate,6);
            g.Box(V(1.54f*s,.02f,.85f),V(.3f,.34f,.13f),black);
            g.Box(V(1.54f*s,.02f,.93f),V(.16f,.13f,.03f),eyeCol,4);
        }
        for(int k=-1;k<=1;k+=2){
            var o=V(k*1.54f,.12f,0);
            g.Ring(o,.71f,.7f,.21f,18,gun,6);
            g.Ring(o+U*.216f,.63f,.63f,.058f,18,black,6);
            for(int j=0;j<6;j++)g.Box(o+U*.282f,V(.069f,.037f,1.23f),edge,6,j*30);
            g.Ring(o+U*.31f,.22f,.16f,.13f,12,trim,6);
            g.Box(V(.52f*k,-.37f,.71f),V(.18f,.21f,.42f),gun,6);
            Tube(g,V(.52f*k,-.37f,.9f),F,.084f,.15f,black);
        }
        var go=g.Finish("Rotor · flight animation",parent);
        if(variant==1)go.transform.localScale=V(.86f,.82f,1.06f);
        else if(variant==2)go.transform.localScale=V(1.16f,1.18f,1.12f);
        else if(variant==3)go.transform.localScale=V(1.62f,1.55f,1.62f);
        return go;
    }
}
