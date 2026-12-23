using UnityEngine;
using static Forge;
using static UnityEngine.Mathf;

public partial class CampusWorld {
    const int tile=0xe6e3dc, trimWhite=0xf5f0e8,gray=0x8e949b,jade=0x27566d,copper=0xbd641d;
    static void Badge(Forge g,Vector3 p,float r,int c){
        for(int i=0;i<48;i++){
            float a=i*PI/24,b=a+PI/24;
            var u=R*Cos(a)+U*Sin(a);var v=R*Cos(b)+U*Sin(b);
            g.Tri(p,p+u*r,p+v*r,c);
        }
    }
    void Portal(){
        var g=new Forge();
        g.Face(V(0,.055f,14),R*62,-F*158,0xcacac4,1);
        for(int k=-1;k<=1;k+=2){
            float x=k*26.2f;var o=R*x;
            g.Box(o+8.35f*U,V(7.1f,16.7f,12.6f),tile,8);
            Solid(root,"门塔",o+U*8.35f,V(7.1f,16.7f,12.6f));
            g.Box(o+U*16.9f,V(5.98f,.49f,11.7f),trimWhite,8);
            g.Box(o+U*17.7f,V(5.38f,1.3f,10.9f),0xc1c9cd,3);
            g.Box(o+18.4f*U,V(5.45f,.23f,11.04f),slate);
            for(int s=-1;s<=1;s+=2){
                var a=o+6.32f*s*F;
                g.Box(a+U*6.92f,V(3.68f,9.78f,.16f),0x4b4d52,8);
                for(int i=-1;i<=1;i++)g.Box(a+U*6.92f+R*i*1.13f+F*s*.13f,V(.22f,9.78f,.43f),0x99948b,8);
                var disk=a+U*14.17f+F*.18f*s;
                Badge(g,disk,1.76f,0x58534d);
                Badge(g,disk+F*.02f*s,1.56f,0xbcb6a6);
                for(int z=0;z<3;z++){
                    for(int j=0;j<24;j++){
                        float ang=1.12f+j*4.48f/24;
                        Vector3 Arc(float t)=>disk+F*s*.08f+R*z*.166f+U*z*.18f+(R*Cos(t)+U*Sin(t))*(1.22f-.32f*z);
                        g.Beam(Arc(ang),Arc(ang+4.48f/24),.148f,.148f,0x473e39,6);
                    }
                }
            }
            var baseP=R*(k*14.8f);
            g.Box(baseP+U*1.13f,V(5.55f,2.26f,10.5f),0xc2bab1,8);
            g.Box(baseP+U*2.34f,V(5.9f,.2f,10.85f),trimWhite);
            Solid(root,"Twin columns",baseP+U*5.9f,V(5.5f,11.8f,10.4f));
            foreach(float dx in new[]{-1.17f,1.17f})foreach(float z in new[]{-3.7f,0,3.7f}){
                var p=baseP+R*dx+F*z;g.Ring(p+U*2.4f,1,1,9.3f,20,trimWhite,8);
                foreach(float h in new[]{2.5f,2.71f,11.45f,11.6f})g.Ring(p+U*h,1.08f,1.08f,.12f,20,0xd2cdc2);
            }
            for(int n=0;n<5;n++){
                var p=V(k*(2+n*3.3f),0,-8.25f);
                if(n==1||n==2)continue;
                for(int j=0;j<12;j++)g.Box(p+R*(j*.26f-1.43f)+U*.56f,V(.048f,1,.047f),trimWhite);
                foreach(float h in new[]{.25f,.84f,1.03f})g.Box(p+U*h,V(3.08f,.05f,.08f),gray);
            }
        }
        g.Box(U*13.92f,V(47.8f,4.72f,11.75f),tile,8);
        Solid(root,"Gate span",U*13.92f,V(47.8f,4.72f,11.75f));
        g.Box(U*16.33f,V(48,.21f,12),0x656363);
        g.Box(U*15.22f,V(47,.13f,12),gray);
        g.Box(U*13.41f-6.06f*F,V(25.12f,3.62f,.39f),0xb1aca5,8);
        g.Box(U*13.44f-6.29f*F,V(24.7f,3.28f,.12f),trimWhite,8);
        AirRail.Signboard("江  西  科  技  学  院",V(0,13.45f,-6.4f),0,2.44f,0x413c39);
        for(int j=0;j<14;j++){
            var p=V((j-6.5f)*1.48f,0,-14);
            g.Face(p+U*.072f,R*.93f,-F*4,trimWhite);
        }
        g.Finish("校门 • 石材门塔与双柱",root);
    }
    void Pavilion(Site site){
        var c=XZ(site.Center());var baseMesh=new Forge();
        baseMesh.Ring(c,21,15,4,12,0x64793d,5);
        for(int i=0;i<14;i++)baseMesh.Box(c-F*(21-i*.52f)+U*(.14f+i*.273f),V(7,.29f,.65f),tile,8);
        baseMesh.Ring(c+U*4,15,14.8f,.57f,8,tile);
        baseMesh.Finish("蓝天阁 • 须弥座",root);
        Solid(root,"Pavilion foundation",c+U*2.24f,V(21,4.48f,21));
        Solid(root,"Pavilion",c+U*17,V(17,34,17));
        const int lacquer=0x57271b,beam=0x87311e;
        for(int fl=0;fl<4;fl++){
            var g=new Forge();var o=c+U*(4.5f+fl*6.94f);float r=10.1f-fl*.56f;
            g.Box(o+U*2.88f,V(1.81f*r,5.76f,1.81f*r),lacquer);
            g.Box(o,V(2.39f*r,.48f,2.39f*r),tile);
            for(int side=0;side<4;side++){
                var q=Quaternion.Euler(0,90*side,0);
                var f=q*(-F);var x=q*R;
                void Rail(float offset,float h,float width,float height,float len,int color,float depth){
                    g.Box(o+x*offset+U*h+f*depth,V(width,height,len),color,0,side*90);
                }
                for(int j=0;j<6;j++){
                    float b=(j-2.5f)*r*.3f;
                    Rail(b,2.67f,r*.276f,3.76f,.16f,0x19393f,r*.91f);
                    for(int k=-2;k<=2;k++)Rail(b+k*.053f*r,2.67f,.057f,3.79f,.09f,beam,r*.922f);
                    for(int k=0;k<5;k++)Rail(b,1.1f+k*.75f,r*.28f,.073f,.11f,beam,r*.928f);
                }
                for(int j=-3;j<=3;j++){
                    float b=j*r*.36f;
                    g.Ring(o+x*b+f*(r*1.08f),.237f,.204f,5.71f,10,beam);
                    for(int k=0;k<3;k++)Rail(b,4.81f+k*.29f,.66f+k*.64f,.24f,.7f+k*.24f,k==1?0x2a5950:0x8a451d,r*1.08f);
                }
                for(int k=0;k<11;k++){
                    float b=(k-5)*r*.231f;
                    Rail(b,1,.18f,1.82f,.18f,tile,r*1.156f);
                    Rail(b,1.89f,.28f,.18f,.28f,trimWhite,r*1.156f);
                    if(k==10)continue;
                    var h=o+f*r*1.156f+x*(b+.1155f*r)+U;
                    for(int j=0;j<4;j++){
                        Vector3 Diamond(int slot)=>h+x*(Cos(slot*PI*.5f)*.085f*r)+U*(Sin(slot*PI*.5f)*.49f);
                        g.Beam(Diamond(j),Diamond(j+1),.094f,.09f,tile);
                    }
                }
                foreach(float h in new[]{.45f,1.55f,1.71f})Rail(0,h,2.31f*r,.115f,.19f,trimWhite,r*1.156f);
                Rail(0,5.2f,r*2.36f,.6f,.53f,0x1d4845,r*1.12f);
                Rail(0,5.53f,r*2.44f,.11f,.62f,0xdf9e3c,r*1.12f);
                if(fl==3){
                    Rail(0,6.93f,r*1.82f,2.45f,.25f,lacquer,r*.91f);
                    Rail(0,6.96f,6.6f,1.87f,.2f,0xd3972f,r*1.04f);
                    Rail(0,6.96f,6.37f,1.73f,.25f,0x075784,r*1.047f);
                    if(side==0)AirRail.Signboard("蓝 天 阁",o+f*(r*1.052f+.18f)+U*6.92f,side*90,1.35f,0xffce61);
                }
                for(int tier=0;tier<(fl==3?2:1);tier++){
                    Vector3 Roof(float t,float u){
                        float w=Lerp(r*(tier==1?1.32f:1.46f),tier==1?.016f:r*.88f,u);
                        float rise=Pow(Abs(t),4)*1.45f*(1-u)+u*u*(tier==1?4.75f:1.26f);
                        return o+U*(5.37f+tier*3.05f+rise)+f*w+x*(t*w);
                    }
                    for(int k=0;k<64;k++){
                        float a=k/32f-1,b=(k+1)/32f-1;
                        for(int m=0;m<5;m++){
                            float u=m*.2f,v=u+.2f;
                            g.Quad(Roof(a,u),Roof(b,u),Roof(b,v),Roof(a,v),k%2==0?0xe69a32:0xd68620,6);
                            var left=Roof(a,u);var right=Roof(a,v);
                            float w=k==0?.19f:.046f;
                            g.Quad(left-x*w,left+U*w,right+U*w,right-x*w,0xffc658,6);
                            if(k==0)g.Beam(left,right,.24f,.23f,0xe8aa3c,6);
                        }
                        g.Quad(Roof(a,0),Roof(b,0),Roof(b,0)-U*.33f,Roof(a,0)-U*.33f,0x532a1c);
                        g.Quad(Roof(a,0)-U*.32f,Roof(b,0)-U*.32f,Roof(b,1)-U*.63f,Roof(a,1)-U*.63f,0x3c3126);
                    }
                }
            }
            if(fl==3){
                g.Ring(o+U*13,.65f,.2f,2.81f,18,copper,6);
                for(int k=0;k<3;k++)g.Ring(o+U*(13.25f+.65f*k),.76f,.62f,.43f,16,0xe0a548,6);
            }
            g.Finish("蓝天阁 • 金瓦与雕栏 "+(fl+1),root);
        }
    }
    void Library(Site site){
        // Two stepped wings with a diagonal lattice skylight facing the lake.
        var g=new Forge();
        Vector3 pivot=V(198,0,417);
        void B(float x,float h,float z,float sx,float sy,float sz,int col,int style=8){
            g.Box(pivot+V(x,h,z),V(sx,sy,sz),col,style);
        }
        B(-69,13,12,138,26,24,0xbec4c6);
        B(-12,13,69,24,26,138,0xbec4c6);
        Solid(root,"图书馆南翼",pivot+V(-69,13,12),V(138,26,24));
        Solid(root,"图书馆东翼",pivot+V(-12,13,69),V(24,26,138));
        for(int a=0;a<2;a++)for(int side=-1;side<=1;side+=2){
            Vector3 along=a==0?-R:F;
            Vector3 f=(a==0?-F:R)*side;
            var start=pivot+(a==0?F:-R)*12+f*12;
            void Span(float x,float h,float off,float sx,float sy,float sz,int col,float type=0){
                g.Box(start+along*x+U*h+f*off,V(sx,sy,sz),col,type,a*90);
            }
            for(int k=0;k<5;k++){
                float y=2.45f+5.1f*k;
                Span(72,y,.065f,131,4.39f,.12f,0x34434d,3);
                Span(72,y+2.44f,.52f,131,.38f,1.16f,tile,8);
                Span(72,y+.78f,.22f,131,.113f,.19f,gray);
                if(k>0)Span(72,y-1.75f,.84f,131,.135f,1.71f,0xd0cfcb);
                for(int j=0;j<86;j++){
                    float x=7.25f+j*1.51f;
                    Span(x,y,.21f,.093f,4.49f,.23f,trimWhite);
                    if(j%3==0)Span(x,y-1.98f,.74f,.124f,.36f,1.65f,gray);
                    if(k==0&&j%3==0)Span(x,2.45f,.76f,.7f,5.2f,1.55f,0xc8c7c3,8);
                }
            }
            for(int j=0;j<5;j++){
                float x=31+j*24;
                Span(x,13,1.11f,3.55f,26.7f,2.4f,tile,8);
                for(int m=0;m<10;m++)Span(x,1.62f+m*2.46f,2.37f,2.62f,.72f,.16f,0x35464c,3);
            }
            Span(72,26.14f,.3f,132,.99f,1.46f,tile,8);
            Span(133,13,1.5f,10.1f,27.2f,4.3f,0x6ca1ae,3);
            for(int j=0;j<8;j++)Span(128+j*1.44f,13,3.72f,.113f,27.22f,.27f,gray);
            for(int j=0;j<11;j++)Span(133,j*2.68f,3.73f,10.17f,.086f,.17f,gray);
        }
        // End bay, reading room canopy and entrance on the plaza.
        for(int bay=0;bay<2;bay++){
            var p=bay==0?V(60,0,429):V(186,0,555);
            var n=bay==0?-R:F;var t=bay==0?F:R;
            for(int fl=0;fl<5;fl++){
                g.Face(p+n*.09f+U*(2.53f+5.1f*fl),t*21.95f,U*4.25f,0x385460,3);
                g.Box(p+n*.43f+U*(4.87f+fl*5.1f),V(1.24f,.33f,23),tile,8,90*bay);
            }
            for(int j=-6;j<=6;j++)g.Box(p+t*j*1.75f+U*13+n*.45f,V(1,.1f+26,.17f),trimWhite,8,90*bay);
        }
        B(-69,4.6f,-3.6f,19,.54f,7.4f,0x404b51);
        B(-69,4.91f,-3.62f,19.5f,.2f,7.64f,tile);
        B(-69,5.75f,-6.8f,14,1.57f,.9f,slate);
        AirRail.Signboard("江 西 科 技 学 院    ·    图 书 馆",V(129,5.75f,409.71f),0,.72f,0xffefc4);
        for(int s=-1;s<=1;s+=2){
            g.Ring(V(129+s*8.17f,0,411),.38f,.38f,4.43f,16,tile,8);
            for(int i=0;i<3;i++){
                var door=V(129+s*(.87f+i*1.74f),1.8f,415.07f);
                g.Box(door,V(1.74f,3.6f,.25f),ink);
                g.Box(door-F*.14f,V(1.59f,3.39f,.08f),jade,3);
                g.Box(door-F*.24f+R*s*.62f,V(.067f,1.04f,.11f),trimWhite);
            }
        }
        g.Face(V(129,.066f,404),R*24,-F*26,0xcec5b8,1);
        B(-2.6f,14.7f,2.6f,8.8f,29.4f,8.8f,tile);
        for(int k=0;k<6;k++)B(-2.6f,4.45f+4.9f*k,2.6f,8.86f,.82f,8.86f,0xadb0b2);
        for(int i=0;i<3;i++)AirRail.Signboard("图书馆"[i].ToString(),pivot+V(-2.6f,23.2f-4.89f*i,-1.91f),0,2.11f,0x2a3844);
        var center=V(131.5f,0,481.5f);var away=(-R+F).normalized;var sideAxis=(R+F).normalized;
        Vector3 Glass(float t,float u)=>center+sideAxis*t*Lerp(59,7,u)+U*(4.4f+22.6f*u)+away*(4-u*47);
        for(int k=-14;k<14;k++){
            for(int j=0;j<12;j++){
                float a=k/14f,b=(k+1)/14f,u=j/12f,v=(j+1)/12f;
                var p=Glass(a,u);var q=Glass(b,u);var r=Glass(b,v);var s=Glass(a,v);
                g.Quad(p,q,r,s,(k+j)%2==0?0x507d82:0x5c838e,3);
                g.Beam(p,r,.13f,.15f,0xabb4ae);g.Beam(q,s,.13f,.15f,0xadb4b2);
            }
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<10;j++){
                var h=4.27f+(j+1)*2.2f;
                Vector3 p=Glass(s,j/10f);p.y=h*.5f;
                g.Box(p+sideAxis*s*5-away*3,V(15,h,9),tile,8,-45);
            }
        }
        g.Box(center+U*2,V(116,4,9),0x365865,3,-45);
        Solid(root,"Library • atrium",center+U*2,V(116,4,9),-45);
        g.Ring(center,13.25f,13.25f,10.55f,36,0x354e65,3);
        for(int i=0;i<3;i++)g.Ring(center+U*i*4.99f,14.07f,14.07f,1.13f,40,tile,8);
        for(int i=0;i<42;i++){
            var p=center+V(Cos(i*PI/21),0,Sin(i*PI/21))*13.36f;
            g.Box(p+U*5,V(.24f,10,.24f),0x9eabad);
        }
        g.Finish("图书馆 • 格栅幕墙及阶梯天窗",root);
    }
    // Irregular crowns built from tiered branch fans with overlapping cutout foliage.
    void Crown(Forge g,Vector3 p,float h,bool near){
        // Preserve the survey random sequence when an instanced tree replaces this crown.
        bool replaced=false;
        if(p.z>399 && p.z<566 && p.x>-82 && p.x<217 && root.TryGetComponent<CampusAfternoon>(out var art)){
            art.ReplaceTree(p,h);replaced=true;
        }
        var wood=0x523b2d;
        if(!replaced)g.Ring(p,.025f*h,.013f*h,h*.61f,near?7:4,wood);
        int tone=random.Next(5);
        int[] dark={0x385029,0x345024,0x305136,0x45692d,0x375631};
        int[] light={0x73913c,0x577935,0x427646,0x91a93f,0x517739};
        for(int i=0;i<(near?10:5);i++){
            float a=i*2.4f+Rand(-.3f,.3f);
            var d=V(Cos(a),0,Sin(a));float r=h*Rand(.17f,.29f);
            var q=p+U*h*(.61f+i*(near?.034f:.064f))+d*(i==0?0:h*Rand(.09f,.23f));
            if(!replaced&&near&&i%2==1)g.Beam(p+U*h*.35f,q,.143f,.15f,wood);
            int col=i<3?dark[tone]:light[tone];
            for(int j=0;j<(near?4:3);j++){
                float b=j*1.047f;
                Vector3 x=V(Cos(b),0,Sin(b)),y=j==3?F:U;
                var offset=Rand(-.2f,.2f);
                if(!replaced)g.Face(q+x*offset,x*r*2.48f,(y+d*.21f)*r*2.14f,col,9);
            }
        }
    }
    void Lakeside(){
        if(root.TryGetComponent<CampusAfternoon>(out var art))art.Banks(this);
        var g=new Forge();
        // Lake-edge stone coping. Deck sections follow the mapped crossings.
        for(int j=0;j<lake.p.Length;j++){
            Vector3 a=XZ(lake.p[j],.11f),b=XZ(lake.p[(j+1)%lake.p.Length],.11f);
            if((a-b).magnitude>.12f)g.Beam(a,b,.75f,.23f,0xb0aaa2,8);
        }
        foreach(var road in roads)for(int i=1;i<road.p.Length;i++){
            var a=XZ(road.p[i-1]);var b=XZ(road.p[i]);
            var p=(a+b)/2;if(!lake.Inside(Flat(p))||islands.Exists(o=>o.Inside(Flat(p))))continue;
            var f=(b-a).normalized;var d=Vector3.Cross(U,f);
            int N=Max(1,CeilToInt((a-b).magnitude/2.6f));
            g.Beam(a+U*.085f,b+U*.085f,road.v+.27f,.15f,0xbba281,1);
            for(int k=-1;k<=1;k+=2){
                var o=d*k*road.v*.5f;
                foreach(float y in new[]{.43f,1.19f})
                    g.Beam(a+o+U*y,b+o+U*y,.19f,.135f,0x9c8a74,8);
                for(int j=0;j<=N;j++){
                    var q=Vector3.Lerp(a,b,j/(float)N)+o;
                    g.Box(q+U*.66f,V(.26f,1.32f,.26f),0xaea193,8);
                    g.Box(q+U*1.34f,V(.31f,.1f,.31f),0xccbbac);
                }
            }
        }
        for(int i=-21;i<=21;i++){
            float x=i*1.54f;
            var p=V(x,.1f,430-Abs(x)*.2f);
            g.Ring(p,.21f,.15f,.28f,6,slate);
            for(int j=0;j<3;j++){
                var basePoint=p+R*(j-1)*.09f;
                float h=(3.7f+1.7f*Cos(i*.36f)+.74f*j)*Lerp(.22f,1,Clamp01(Abs(i)/6f));
                g.Face(basePoint+U*(h/2),R*.15f,U*h,0xc6e8f0,10);
            }
        }
        g.Finish("求真湖 • 石岸与水榭",root);
        g=new Forge();
        for(int s=-1;s<=1;s+=2)for(int j=0;j<13;j++){
            var p=V(s*(34+2*j),0,383-.89f*j);
            g.Box(p+U*.29f,V(2.45f,.58f,2.04f),0x9d9388,8,24*s);
            if(j%4==1)Crown(g,p,8.1f,true);
            for(int k=0;k<20;k++){
                var q=p+V(Rand(-1.12f,1.12f),Rand(.54f,1.22f),Rand(-.85f,.85f));
                g.Face(q,R*1.09f,U*.93f,k<12?0x4b6f2a:0x76373a,9);
                g.Face(q,F*1.09f,U*.9f,k<12?0x6f933a:0xa84a4a,9);
            }
        }
        g.Finish("湖岸绿化带",root);
    }
}
