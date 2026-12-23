using UnityEngine;
using UnityEngine.Rendering.Universal;

// Reflected camera renders the above-water campus only. A single reusable half-size target.
public sealed class LakeLight:MonoBehaviour {
    Camera view,mirror;
    RenderTexture reflection;
    public void Prepare(Camera source){
        view=source;
        reflection=new RenderTexture(800,450,24,RenderTextureFormat.ARGB32);
        reflection.name="Qiuzhen planar reflection";
        reflection.wrapMode=TextureWrapMode.Clamp;
        var g=new GameObject("Lake camera");
        mirror=g.AddComponent<Camera>();
        mirror.clearFlags=GetComponent<CampusAfternoon>() ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        mirror.backgroundColor=new Color(.64f,.81f,.96f);
        mirror.cullingMask=~((1<<9)|(1<<8));
        mirror.allowHDR=false;mirror.allowMSAA=false;mirror.depth=view.depth-2;
        mirror.nearClipPlane=.35f;mirror.farClipPlane=1650;
        mirror.targetTexture=reflection;
        mirror.GetUniversalAdditionalCameraData().renderShadows=false;
        Shader.SetGlobalTexture("_LakeReflection",reflection);
        Sync();
    }
    public void Sync(){
        var p=view.transform.position;
        var dir=view.transform.forward;var lake=new Vector3(0,0,510)-p;
        mirror.enabled=(lake.magnitude<530&&Vector3.Dot(dir,lake)>-145);
        if(!mirror.enabled){Shader.SetGlobalFloat("_LakeBlend",0);return;}
        p.y=.02f-p.y;dir.y=-dir.y;
        mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(dir));
        mirror.fieldOfView=view.fieldOfView;mirror.aspect=view.aspect;
        Shader.SetGlobalMatrix("_ReflectedVP",mirror.projectionMatrix*mirror.worldToCameraMatrix);
        Shader.SetGlobalFloat("_LakeBlend",1);
    }
    public void RenderSurvey(){Sync();if(mirror.enabled)mirror.Render();}
    void LateUpdate(){if(mirror)Sync();}
    void OnDestroy(){
        if(mirror)mirror.targetTexture=null;
        if(reflection){reflection.Release();Destroy(reflection);}
        Shader.SetGlobalFloat("_LakeBlend",0);
    }
}
