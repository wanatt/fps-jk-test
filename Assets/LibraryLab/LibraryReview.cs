using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Stopwatch=System.Diagnostics.Stopwatch;
[Serializable] public class GalleryView {
 public string name;public float[] loc,forward;public float lens,sx,sy;
 Vector3 Map(float[] v)=>new Vector3(v[0],v[2],v[1]);
 public void Apply(Camera c){
  c.transform.SetPositionAndRotation(Map(loc),Quaternion.LookRotation(Map(forward)));
  c.fieldOfView=Camera.HorizontalToVerticalFieldOfView(2*Mathf.Atan(18/(name=="match"?24.2f:lens))*Mathf.Rad2Deg,c.aspect);
  c.ResetProjectionMatrix();
  var m=c.projectionMatrix;m.m02=2*sx;m.m12=2*sy*c.aspect;c.projectionMatrix=m;
 }
}
public sealed class LibraryReview:MonoBehaviour {
 public GalleryView[] views;
 public GameObject current,previous;
 public ReflectionProbe[] probes;
 public Light sun; public Cubemap day;
 Camera cam,mirror;
 RenderTexture rt,reflection;
 string path;bool survey;
 float yaw,pitch;
 int view;
 bool legacy;
 public void Choose(string key){
  view=Array.FindIndex(views,v=>v.name==key);
  views[view].Apply(cam);
  var a=cam.transform.eulerAngles;yaw=a.y;pitch=Mathf.DeltaAngle(0,a.x);
  sun.transform.rotation=Quaternion.LookRotation(key=="lake"||key=="air"||key=="roof"?new Vector3(.72f,-.94f,-.21f):new Vector3(-.28f,-.86f,.82f));
 }
 void Awake(){
  Shader.SetGlobalTexture("_LibEnv",day);cam=GetComponent<Camera>();survey=Environment.GetCommandLineArgs().Contains("-libQA");
  if(survey){path=Environment.GetEnvironmentVariable("LABSHOTS");Directory.CreateDirectory(path);}
  QualitySettings.vSyncCount=0;Application.targetFrameRate=survey?-1:100;
  reflection=new RenderTexture(1024,576,24,RenderTextureFormat.ARGBHalf);
  reflection.wrapMode=TextureWrapMode.Clamp;
  mirror=new GameObject("Qiuzhen reflection").AddComponent<Camera>();mirror.targetTexture=reflection;mirror.enabled=false;
  mirror.depth=cam.depth-1;mirror.cullingMask=~(1<<10);mirror.farClipPlane=900;mirror.nearClipPlane=.12f;
  mirror.allowMSAA=false;mirror.GetUniversalAdditionalCameraData().renderShadows=false;
  Shader.SetGlobalTexture("_SchoolLake",reflection);
  if(survey){cam.enabled=false;rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.antiAliasing=2;cam.targetTexture=rt;cam.aspect=16f/9;}
  Choose("match");
  if(!survey){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
 }
 bool Sync(){
  var p=cam.transform.position;var d=cam.transform.forward;
  bool visible=p.z-p.x>125||d.z-d.x>.38f;
  if(!visible)return false;
  p.y=-1.29f-p.y;d.y=-d.y;
  mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));mirror.aspect=cam.aspect;mirror.fieldOfView=cam.fieldOfView;
  var m=cam.projectionMatrix;m.m12*=-1;mirror.projectionMatrix=m;
  var n=mirror.worldToCameraMatrix.MultiplyVector(Vector3.up);
  var point=mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0,-.60f,0));
  mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,point)));
  Shader.SetGlobalMatrix("_SchoolLakeVP",m*mirror.worldToCameraMatrix);
  return true;
 }
 void LateUpdate(){if(!survey)mirror.enabled=Sync();}
 void Toggle(){
  legacy=!legacy;current.SetActive(!legacy);previous.SetActive(legacy);
 }
 void Update(){
  if(survey)return;
  if(Input.GetKeyDown(KeyCode.Escape)){Cursor.visible=true;Cursor.lockState=CursorLockMode.None;}
  if(Input.GetMouseButtonDown(0)){Cursor.visible=false;Cursor.lockState=CursorLockMode.Locked;}
  if(Input.GetKeyDown(KeyCode.Tab))Toggle();
  string[] keys={"match","porch","door","glass","lake","air","roof","front"};
  for(int i=0;i<keys.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Choose(keys[i]);
  if(Cursor.lockState!=CursorLockMode.Locked)return;
  yaw+=Input.GetAxisRaw("Mouse X")*1.7f;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.7f,-88,88);
  cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
  var move=cam.transform.forward*Input.GetAxisRaw("Vertical")+cam.transform.right*Input.GetAxisRaw("Horizontal")+Vector3.up*((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0));
  cam.transform.position+=Vector3.ClampMagnitude(move,1)*Time.deltaTime*(Input.GetKey(KeyCode.LeftShift)?27:4.8f);
 }
 void Frame(){if(Sync())mirror.Render();cam.Render();}
 void Read(Texture2D image,bool full){
  var last=RenderTexture.active;RenderTexture.active=rt;
  image.ReadPixels(new Rect(0,0,full?1920:1,full?1080:1),0,0,false);
  RenderTexture.active=last;
 }
 IEnumerator Start(){
  foreach(var p in probes){int request=p.RenderProbe();for(int j=0;j<100&&!p.IsFinishedRendering(request);j++)yield return null;}
  for(int k=0;k<probes.Length;k++){
   var cube=probes[k].texture;
   Debug.Log("LabReport probe "+k+" "+(cube?cube.width:0));
   Shader.SetGlobalTexture(k==0?"_PorchEnv":"_LakeEnv",cube?cube:day);
  }
  if(!survey)yield break;
  Debug.Log("LabReport "+SystemInfo.graphicsDeviceName+" "+SystemInfo.processorType+" "+SystemInfo.graphicsDeviceType+" "+Screen.width+" RT "+rt.width+"x"+rt.height+" "+GraphicsSettings.currentRenderPipeline.name);
  var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
  var csv="view,frames,total_ms,ms_per_frame,equiv_fps,reflection\n";
  bool quick=Environment.GetCommandLineArgs().Contains("-quick");
  var shots=new[]{"match","old","front","porch","door","glass","lake","air","roof"};
  foreach(var s in shots){
   if(s=="old"||legacy)Toggle();
   Choose(s=="old"?"match":s);
   for(int j=0;j<3;j++){Frame();yield return null;}
   Read(image,true);image.Apply(false);
   File.WriteAllBytes(Path.Combine(path,s+".png"),image.EncodeToPNG());
   int count=quick?3:36;
   var watch=Stopwatch.StartNew();
   for(int j=0;j<count;j++){Frame();if(j%6==5)Read(image,false);}
   Read(image,false);watch.Stop();
   double ms=watch.Elapsed.TotalMilliseconds;
   string row=FormattableString.Invariant($"{s},{count},{ms:F3},{ms/count:F3},{count*1000/ms:F2},{Sync()}");
   Debug.Log("LabReport "+row);csv+=row+"\n";
   File.WriteAllText(Path.Combine(path,"frames.csv"),csv);
   yield return null;
  }
  Debug.Log("LabReport complete");Application.Quit(0);
 }
 void OnDestroy(){
  if(cam)cam.targetTexture=null;if(mirror)mirror.targetTexture=null;
  if(rt)rt.Release();if(reflection)reflection.Release();
 }
}
