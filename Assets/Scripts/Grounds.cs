using UnityEngine;
using static Forge;
using static UnityEngine.Mathf;

public partial class CampusWorld {
    void Athletics(Site[] all){
        var g=new Forge();
        const int chalk=0xf5ede2;
        foreach(var site in all){
            if(site.k!="sport")continue;
            Vector3 center=XZ(site.Center(),.083f);
            Vector2 a=site.p[0],b=a;
            foreach(var pt in site.p){a=Vector2.Min(a,pt);b=Vector2.Max(b,pt);}
            Vector2 size=b-a;
            void Stripe(Vector3 p,float w,float l,int col){g.Face(p+U*.032f,R*w,-F*l,col);}
            void Rectangle(Vector3 o,float w,float l){
                foreach(int sign in new[]{-1,1}){
                    Stripe(o+R*(w*sign/2),.099f,l,chalk);
                    Stripe(o+F*(l*sign/2),w,.099f,chalk);
                }
            }
            void Circle(Vector3 o,float radius,int col){
                for(int j=0;j<48;j++){
                    Vector3 Unit(int n)=>V(Cos(n*PI/24),0,Sin(n*PI/24));
                    g.Quad(o+Unit(j)*radius,o+Unit(j+1)*radius,o+Unit(j+1)*(radius+.12f),o+Unit(j)*(radius+.12f),col);
                }
            }
            if(site.id==971945440||site.id==971945438){
                for(int i=0;i<12;i++)g.Face(center+F*((i-5.5f)*8.65f),R*68,-F*8.66f,i%2==0?0x538d4c:0x4b8245);
                Rectangle(center,65,100);Stripe(center,65,.13f,chalk);
                Circle(center+U*.047f,9.15f,chalk);
                foreach(int side in new[]{-1,1}){
                    var goal=center+F*50*side;
                    Rectangle(goal-F*side*8,38,16);Rectangle(goal-F*side*3,18,6);
                    foreach(float x in new[]{-3.66f,3.66f})g.Box(goal+R*x+U*1.22f,V(.14f,2.44f,.14f),chalk);
                    g.Box(goal+U*2.46f,V(7.46f,.14f,.14f),chalk);
                    for(int z=0;z<28;z++)g.Box(goal+U*1.2f+R*(-3.55f+z*.263f)+F*side*.44f,V(.018f,2.3f,.02f),chalk);
                }
                if(site.id==971945440){
                    for(int j=0;j<8;j++)for(int side=-1;side<=1;side+=2){
                        float r=35+j*1.18f;
                        var o=center+F*side*46;
                        for(int k=0;k<60;k++){
                            Vector3 Ray(int i)=>R*Cos(i*PI/60)+F*Sin(i*PI/60)*side;
                            g.Quad(o+Ray(k)*r,o+Ray(k+1)*r,o+Ray(k+1)*(r+1.18f),o+Ray(k)*(r+1.18f),0xbb5037);
                            g.Quad(o+Ray(k)*r+U*.021f,o+Ray(k+1)*r+U*.021f,o+Ray(k+1)*(r+.07f)+U*.021f,o+Ray(k)*(r+.07f)+U*.021f,chalk);
                        }
                        g.Face(center+R*side*(r+.59f),R*1.18f,-F*92,0xbb5037);
                        Stripe(center+R*side*r,.075f,92,chalk);
                    }
                }
            }else if(site.id==295503717||site.id==936996491){
                int w=site.id==295503717?4:6,l=site.id==295503717?2:1;
                for(int i=0;i<w;i++)for(int j=0;j<l;j++){
                    Vector3 q=center+R*((i-(w-1)/2f)*17)+F*((j-(l-1)/2f)*33);
                    g.Face(q,R*15,-F*26,0x337276);
                    Rectangle(q,15,26);Stripe(q,15,.09f,chalk);Circle(q+U*.05f,1.7f,chalk);
                    foreach(int side in new[]{-1,1}){
                        var rim=q+F*13*side;
                        g.Box(rim+U*1.75f,V(.16f,3.5f,.16f),slate);
                        g.Box(rim+U*3.47f-F*side*.34f,V(1.8f,1.05f,.13f),chalk);
                        Circle(rim+U*3.12f-F*side*.66f,.26f,0xe34824);
                        Rectangle(rim-F*side*2.64f,4.4f,5.28f);
                    }
                }
            }else{
                g.Face(center,R*11,-F*23,0x477c9e);
                Rectangle(center,11,23);Rectangle(center,8.2f,13);
                Stripe(center,.1f,13,chalk);g.Box(center+U*.52f,V(11.6f,1,.044f),0x485254);
                g.Box(center+U*1.04f,V(11.63f,.06f,.07f),chalk);
            }
        }
        g.Finish("校内运动场 • 看台与场地线",root);
    }
}
