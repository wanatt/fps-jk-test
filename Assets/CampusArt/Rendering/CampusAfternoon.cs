using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Optional presentation layer for the runtime Campus generator. No input or gameplay state.
[DefaultExecutionOrder(120)]
public sealed class CampusAfternoon : MonoBehaviour {
    public Material sky,water,glass;
    [System.Serializable] public struct PlantAsset { public Mesh mesh; public Material[] surfaces; }
    public PlantAsset[] plants;
    readonly System.Random seed=new System.Random(198417);
    float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)seed.NextDouble());
    RenderTexture localSky;
    int count;
    void Start(){
        Camera view=Camera.main;
        var old=view.transform.Find("Sky");
        if(old)old.gameObject.SetActive(false);
        view.clearFlags=CameraClearFlags.Skybox;
        view.allowHDR=true;
        var data=view.GetUniversalAdditionalCameraData();
        data.renderPostProcessing=true;
        data.renderShadows=true;
        data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
        RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.71f,.796f,.958f);
        RenderSettings.ambientEquatorColor=new Color(.483f,.527f,.595f);
        RenderSettings.ambientGroundColor=new Color(.398f,.373f,.325f);
        var sun=RenderSettings.sun;
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(-.79f,-.545f,.616f));
        sun.color=new Color(1,.918f,.797f);sun.intensity=3.08f;
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.95f;sun.shadowNormalBias=.18f;
        var fill=new GameObject("Lake diffuse return").AddComponent<Light>();
        fill.transform.SetParent(transform,false);
        fill.type=LightType.Directional;fill.shadows=LightShadows.None;
        fill.transform.rotation=Quaternion.LookRotation(new Vector3(.61f,-.37f,-.79f));
        fill.intensity=.56f;fill.color=new Color(.818f,.907f,1);
        var env=glass.GetTexture("_CampusEnv");
        RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture=env;
        RenderSettings.reflectionIntensity=.74f;
        Shader.SetGlobalTexture("_AirWaterA",water.GetTexture("_Grain"));
        Shader.SetGlobalTexture("_AirWaterB",water.GetTexture("_Surface"));
        Shader.SetGlobalTexture("_AirGlass",glass.GetTexture("_Grain"));
        Shader.SetGlobalTexture("_AirSky",env);
        Shader.SetGlobalTexture("_AirPorch",env);
        Shader.SetGlobalColor("_AirTint",glass.GetColor("_Tint").linear);
        Shader.SetGlobalFloat("_AirAfternoon",1);
        // Match the review's local cubemap fallback. Capture once, before the first view.
        var cap=new GameObject("Porch probe").AddComponent<Camera>();
        cap.enabled=false;cap.transform.position=new Vector3(129,2.7f,408);
        cap.cullingMask=~((1<<8)|(1<<9));cap.nearClipPlane=.18f;cap.farClipPlane=460;
        cap.clearFlags=CameraClearFlags.Skybox;cap.GetUniversalAdditionalCameraData().renderShadows=false;
        localSky=new RenderTexture(128,128,16,RenderTextureFormat.ARGBHalf);
        localSky.dimension=TextureDimension.Cube;localSky.useMipMap=true;localSky.autoGenerateMips=true;localSky.Create();
        bool captured=cap.RenderToCubemap(localSky);
        if(captured)Shader.SetGlobalTexture("_AirPorch",localSky);
        Destroy(cap.gameObject);
        Debug.Log($"CAMPUS_ART sun={sun.intensity} probe={captured} plantInstances={count}");
    }
    void OnDestroy(){
        Shader.SetGlobalFloat("_AirAfternoon",0);
        if(localSky){localSky.Release();Destroy(localSky);}
    }
    void Plant(int index,Vector3 p,float height,float yaw=0){
        var item=plants[index];
        var go=new GameObject(item.mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(transform,false);
        go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        if(height>0)go.transform.localScale=Vector3.one*(height/item.mesh.bounds.size.y);
        go.GetComponent<MeshFilter>().sharedMesh=item.mesh;
        var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterials=item.surfaces;
        mr.shadowCastingMode=index==4||index==5?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
        mr.lightProbeUsage=LightProbeUsage.Off;mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        var lod=go.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(height>5?.022f:.012f,new Renderer[]{mr})});lod.RecalculateBounds();
        count++;
    }
    public void ReplaceTree(Vector3 p,float h){
        int k=seed.Next(2);
        if(p.z>450&&p.z<560&&Mathf.Abs(p.x)<72){
            if((p.z<491 && Mathf.Abs(p.x-(529-p.z)*.284f)<6.3f)|| (p.z>=491 && Mathf.Abs(p.x)<18&&p.z<540)){
                Plant(7,p,Rand(.54f,1.12f),Rand(0,360));return;
            }
            k=seed.Next(5)==0?2:k;
            h*=.82f;
        }
        Plant(k,p,h,Rand(0,360));
    }
    public void Banks(CampusWorld world){
        // Adapt to the live shore and island polygons, not the review's -1.2 m water plane.
        foreach(var island in world.islands){
            var c=island.Center();
            if(c.y>567||Mathf.Abs(c.x)>64)continue;
            for(int j=0;j<island.p.Length;j+=3){
                var a=island.p[j];
                var u=(a-c).normalized;
                var p=a-u*2.1f;
                if(!island.Inside(p)||world.roads.Exists(r=>CampusWorld.OnRoad(p,r,1.6f)))continue;
                if(j%9==0&&Mathf.Abs(p.x)>10&&Mathf.Abs(p.x-(529-p.y)*.284f)>6.5f)Plant(c.y>500&&Mathf.Abs(c.x)<10?8:2,new Vector3(p.x,.03f,p.y),Rand(5,7.4f),Rand(0,360));
                Plant(6,new Vector3(p.x,.03f,p.y),Rand(.5f,.94f),Rand(0,360));
                for(int i=0;i<4;i++){
                    var b=a+u*Rand(.22f,4.1f)+new Vector2(-u.y,u.x)*Rand(-1.8f,1.8f);
                    var q=new Vector3(b.x,.015f,b.y);
                    if(world.Water(q))Plant(i==0?3:4,q,0,Rand(0,360));
                }
            }
        }
        for(int side=-1;side<=1;side+=2)for(int j=0;j<9;j++){
            float x=129+side*(9.3f+j*1.16f);
            Plant(7,new Vector3(x,.073f,410.4f),Rand(.49f,.82f));
            Plant(5,new Vector3(x,.07f,409.64f),Rand(.35f,.51f),Rand(0,360));
            if(j%2==1)Plant(6,new Vector3(x,.074f,409.99f),Rand(.44f,.68f),Rand(0,360));
        }
    }
}
