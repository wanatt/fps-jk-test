using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// A mesh per block keeps draw calls independent of the number of window panes.
public class Forge {
    readonly List<Vector3> vs=new List<Vector3>();
    readonly List<int> ts=new List<int>();
    readonly List<Color32> cs=new List<Color32>();
    readonly List<Vector2> corner=new List<Vector2>();
    readonly List<Vector2> uv=new List<Vector2>();
    public static Material surface;
    public static Color32 RGB(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    public static Vector3 XZ(Vector2 a,float y=0)=>new Vector3(a.x,y,a.y);
    public static Vector2 Flat(Vector3 a)=>new Vector2(a.x,a.z);
    public static readonly Vector3 U=Vector3.up,R=Vector3.right,F=Vector3.forward;
    public int Count=>vs.Count;
    void Put(Vector3 p,int c,float style){vs.Add(p);cs.Add(RGB(c));uv.Add(new Vector2(style,0));corner.Add(Vector2.zero);}
    public void Tri(Vector3 a,Vector3 b,Vector3 c,int col,float style=0) {
        int j=Count;Put(a,col,style);Put(b,col,style);Put(c,col,style);
        ts.Add(j);ts.Add(j+1);ts.Add(j+2);
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int col,float style=0){
        int j=Count;Put(a,col,style);Put(b,col,style);Put(c,col,style);Put(d,col,style);
        corner[j+1]=Vector2.right;corner[j+2]=Vector2.one;corner[j+3]=Vector2.up;
        ts.Add(j);ts.Add(j+1);ts.Add(j+2);ts.Add(j);ts.Add(j+2);ts.Add(j+3);
    }
    public void Face(Vector3 p,Vector3 u,Vector3 v,int col,float style=0){
        u*=.5f;v*=.5f;Quad(p-u-v,p+u-v,p+u+v,p-u+v,col,style);
    }
    public void Box(Vector3 p,Vector3 s,int col,float style=0,float yaw=0,float pitch=0,float roll=0){
        var q=Quaternion.Euler(pitch,yaw,roll);
        Vector3 x=q*R*s.x,y=q*U*s.y,z=q*F*s.z;
        if(style==6){
            // Chamfered hard-surface panels, flat normals on the narrow edge strips.
            float r=Min(.12f,Min(s.x,Min(s.y,s.z))*.161f);
            Vector3 a=x*.5f,b=y*.5f,c=z*.5f;
            Vector3 i=a-q*R*r,j=b-q*U*r,k=c-q*F*r;
            for(int u=-1;u<=1;u+=2){
                Face(p+u*a,-u*k*2,j*2,col,style);
                Face(p+u*b,i*2,-u*k*2,col,style);
                Face(p+u*c,u*i*2,j*2,col,style);
                for(int v=-1;v<=1;v+=2){
                    void Seam(Vector3 e,Vector3 f,Vector3 along){
                        Quad(p+e-along,p+f-along,p+f+along,p+e+along,col,style);
                    }
                    Seam(u*a+v*j,u*i+v*b,k);
                    Seam(u*b+v*k,u*j+v*c,i);
                    Seam(u*c+v*i,u*k+v*a,j);
                    for(int t=-1;t<=1;t+=2)
                        Tri(p+u*a+v*j+t*k,p+u*i+v*b+t*k,p+u*i+v*j+t*c,col,style);
                }
            }
            return;
        }
        Face(p+.5f*z,x,y,col,style);Face(p-.5f*z,-x,y,col,style);
        Face(p+.5f*x,-z,y,col,style);Face(p-.5f*x,z,y,col,style);
        Face(p+.5f*y,x,-z,col,style);Face(p-.5f*y,x,z,col,style);
    }
    public void Beam(Vector3 a,Vector3 b,float width,float height,int c,float style=0) {
        var d=b-a;var e=Quaternion.LookRotation(d).eulerAngles;
        Box((a+b)*.5f,V(width,height,d.magnitude),c,style,e.y,e.x,e.z);
    }
    public void Ring(Vector3 p,float bottom,float top,float h,int N,int col,float style=0,float angle=0){
        for(int k=0;k<N;k++){
            float a=angle+2*PI*k/N,b=a+2*PI/N;
            var u=V(Cos(a),0,Sin(a));var v=V(Cos(b),0,Sin(b));
            Vector3 x=p+u*bottom,y=p+v*bottom,z=p+v*top+U*h,w=p+u*top+U*h;
            if(top>0) {Quad(x,w,z,y,col,style);Tri(p+U*h,z,w,col,style);}
            else Tri(x,w,y,col,style);
            Tri(p,x,y,col,style);
        }
    }
    // Concave OSM polygons, local east/north axes. Strip collinear vertices before clipping ears.
    static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    public static float Area(Vector2[] p){
        float sum=0;for(int k=1;k<p.Length-1;k++)sum+=Cross(p[0],p[k],p[k+1]);return sum*.5f;
    }
    public void Cap(Vector2[] p,float h,int col,float style=0) {
        var pts=new List<Vector2>(p);
        if(Area(p)<0)pts.Reverse();
        while(pts.Count>=3){
            int N=pts.Count;bool done=false;
            for(int j=0;j<N;j++){
                var a=pts[(j+N-1)%N];var b=pts[j];var c=pts[(j+1)%N];
                float area=Cross(a,b,c);
                if(Abs(area)<.0001f){pts.RemoveAt(j);done=true;break;}
                if(area<0)continue;
                bool ok=true;
                for(int k=0;k<N;k++){
                    var v=pts[k];if(v==a||v==b||v==c)continue;
                    if(Cross(a,b,v)>=0 && Cross(b,c,v)>=0 && Cross(c,a,v)>=0){ok=false;break;}
                }
                if(!ok)continue;
                Tri(XZ(a,h),XZ(c,h),XZ(b,h),col,style);pts.RemoveAt(j);done=true;break;
            }
            if(!done)break;
        }
    }
    public GameObject Finish(string name,Transform parent=null,bool collider=false,bool shadows=true){
        if(!surface) surface=new Material(Resources.Load<Shader>("Coast"));
        Mesh m=new Mesh{name=name};
        if(Count>=65535)m.indexFormat=IndexFormat.UInt32;
        m.SetVertices(vs);m.SetColors(cs);m.SetUVs(0,uv);m.SetUVs(1,corner);m.SetTriangles(ts,0);
        m.RecalculateNormals();m.RecalculateBounds();
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(parent,false);
        g.GetComponent<MeshFilter>().sharedMesh=m;
        var mr=g.GetComponent<MeshRenderer>();mr.sharedMaterial=surface;
        mr.shadowCastingMode=shadows?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        if(collider)g.AddComponent<MeshCollider>().sharedMesh=m;
        Generated.Remember(g,m);
        return g;
    }
    public static BoxCollider Solid(Transform parent,string name,Vector3 p,Vector3 s,float yaw=0){
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var c=g.AddComponent<BoxCollider>();c.size=s;return c;
    }
}
public class Generated:MonoBehaviour{
    Mesh data;
    public static void Remember(GameObject g,Mesh m){g.AddComponent<Generated>().data=m;}
    void OnDestroy(){if(data)Destroy(data);}
}
