using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Forge;
public partial class AirRail {
    bool showMap;
    Texture2D atlas;
    void DrawMap(){
        const int w=1200,h=1600;
        atlas=new Texture2D(w,h,TextureFormat.RGBA32,true);
        Color32[] pixels=new Color32[w*h];
        for(int j=0;j<pixels.Length;j++)pixels[j]=RGB(0x0e2534);
        var nodes=new List<int>();
        void AreaFill(Site s,int col){
            var points=s.p;
            float bottom=h,top=0;
            foreach(var p in points){bottom=Min(bottom,p.y);top=Max(top,p.y);}
            for(int y=CeilToInt(bottom);y<=top;y++){
                if(y< -115||y>=1485)continue;
                nodes.Clear();
                for(int i=0,k=points.Length-1;i<points.Length;k=i++){
                    var a=points[k];var b=points[i];
                    if((a.y>y)!=(b.y>y))nodes.Add(RoundToInt(Lerp(a.x,b.x,(y-a.y)/(b.y-a.y)))+550);
                }
                nodes.Sort();
                for(int k=0;k+1<nodes.Count;k+=2)for(int x=Max(nodes[k],0);x<Min(nodes[k+1],w);x++)
                    pixels[(115+y)*w+x]=RGB(col);
            }
        }
        AreaFill(world.outline,0x284c50);AreaFill(world.lake,0x126494);
        foreach(var i in world.islands)AreaFill(i,0x427360);
        foreach(var i in world.sports)AreaFill(i,0x9f6654);
        AreaFill(world.plaza,0x37787c);
        foreach(var r in world.roads)for(int j=1;j<r.p.Length;j++){
            var a=r.p[j-1];var b=r.p[j];int n=CeilToInt((a-b).magnitude)+1;
            for(int k=0;k<=n;k++){
                Vector2 q=Vector2.Lerp(a,b,k/(float)n);
                int d=Max(1,r.v/2);
                for(int i=-d;i<=d;i++)for(int l=-d;l<=d;l++){
                    int x=550+RoundToInt(q.x)+i,y=115+RoundToInt(q.y)+l;
                    if(x>=0&&x<w&&y>=0&&y<h)pixels[w*y+x]=RGB(r.v>=5?0xb6ccbc:0x65948a);
                }
            }
        }
        foreach(var i in world.buildings)AreaFill(i,0x89a7b7);
        atlas.SetPixels32(pixels);atlas.Apply(true,true);
    }
    void CampusMap(){
        if(!atlas)DrawMap();
        float x=sw/2-495,y=sh/2-384;
        Fill(0,0,sw,sh,Night,.82f);Fill(x-12,y-12,1014,792,Night);
        GUI.DrawTexture(new Rect(x,y,576,768),atlas);
        Vector2 Spot(Vector3 pos)=>new Vector2(x+(pos.x+550)*.48f,y+(1485-pos.z)*.48f);
        float t=x+616;
        Txt("JXIT     /     CAMPUS   01",t,y+15,365,17,Teal,L,true);
        Txt("校园导览",t,y+53,360,39,White,L,true);
        Txt("按数字键前往，松开 Tab 收起地图",t,y+133,377,18,Sub);
        string[] names={"正门  ·  主干道","求真湖  ·  蓝天阁","运动场  ·  跑道","图书馆  ·  南翼","学生公寓","临水广场  ·  演练起点"};
        for(int i=0;i<6;i++){
            var p=Spot(i<5?visits[i]:CampusWorld.StartPoint);string k=i<5?(i+1).ToString():"T";
            int c=i==5?Orange:Teal;
            Fill(p.x-11,p.y-11,22,22,Night);Txt(k,p.x-11,p.y-11,22,15,c,C,true,22);
            float yy=y+207+i*66;Fill(t,yy,337,1,Sub,.26f);
            Fill(t,yy+16,34,34,c);Txt(k,t,yy+16,34,18,Night,C,true,34);Txt(names[i],t+54,yy,300,21,White,L,true,66);
        }
        var pilot=Spot(Pos);
        Edge(pilot.x,pilot.y,32,32,3,White);
        float rad=yaw*Deg2Rad;
        Stroke(pilot.x+Sin(rad)*4,pilot.y-Cos(rad)*4,pilot.x+Sin(rad)*15,pilot.y-Cos(rad)*15,3,White);
        Txt("白框代表当前位置，短线指向视野前方",t,y+638,376,17,White);
        Txt("上北下南    /    游戏场景示意",t,y+676,374,16,Sub);
        Txt("© OpenStreetMap contributors   ·   ODbL 1.0",t,y+720,373,14,Sub);
    }
}
