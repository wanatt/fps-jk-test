using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Stopwatch=System.Diagnostics.Stopwatch;
public sealed class WillowReview:MonoBehaviour {
 public CampusView[] views;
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
  if(localPipe)localPipe.shadowDistance=key=="panorama"?352f:key=="tower"?203f:key=="entry"||key=="glass"||key=="walk"?78f:151f;
  var a=cam.transform.eulerAngles;yaw=a.y;pitch=Mathf.DeltaAngle(0,a.x);
  sun.transform.rotation=Quaternion.LookRotation(new Vector3(-.79f,-.545f,.616f));
 }
 UniversalRenderPipelineAsset localPipe;
 RenderPipelineAsset original;
 void Awake(){
  original=QualitySettings.renderPipeline;
  var asset=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  if(asset!=null){
   localPipe=Instantiate(asset);localPipe.msaaSampleCount=2;localPipe.name="Campus art review";
   localPipe.shadowDistance=290;QualitySettings.renderPipeline=localPipe;
  }
  sun.shadowStrength=.975f;sun.intensity=3.08f;sun.color=new Color(1f,.918f,.797f);sun.shadowNormalBias=.18f;sun.shadowBias=.09f;
  RenderSettings.ambientSkyColor=new Color(.71f,.796f,.958f);
  RenderSettings.ambientEquatorColor=new Color(.483f,.527f,.595f);
  RenderSettings.ambientGroundColor=new Color(.398f,.373f,.325f);
  
  Shader.SetGlobalFloat("_CampusMirrorReady",1);cam=GetComponent<Camera>();survey=Environment.GetCommandLineArgs().Contains("-libQA");
  if(survey){path=Environment.GetEnvironmentVariable("LABSHOTS");Directory.CreateDirectory(path);}
  QualitySettings.vSyncCount=0;Application.targetFrameRate=survey?-1:100;
  reflection=new RenderTexture(1280,720,24,RenderTextureFormat.ARGBHalf);
  reflection.wrapMode=TextureWrapMode.Clamp;
  mirror=new GameObject("Qiuzhen reflection").AddComponent<Camera>();mirror.targetTexture=reflection;mirror.enabled=false;
  mirror.depth=cam.depth-1;mirror.cullingMask=~(1<<10);mirror.farClipPlane=900;mirror.nearClipPlane=.12f;
  mirror.allowMSAA=false;mirror.GetUniversalAdditionalCameraData().renderShadows=false;
  Shader.SetGlobalTexture("_CampusLake",reflection);
  if(survey){cam.enabled=false;rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.antiAliasing=2;cam.targetTexture=rt;cam.aspect=16f/9;}
  Choose("panorama");
  
 }
 bool Sync(){
  var p=cam.transform.position;var d=cam.transform.forward;
  bool visible=p.z>-170&&(p.z-p.x>125||d.z-d.x>.38f);
  if(!visible)return false;
  p.y=-2.40f-p.y;d.y=-d.y;
  mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));mirror.aspect=cam.aspect;mirror.fieldOfView=cam.fieldOfView;
  var m=cam.projectionMatrix;m.m12*=-1;mirror.projectionMatrix=m;
  var n=mirror.worldToCameraMatrix.MultiplyVector(Vector3.up);
  var point=mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0,-1.19f,0));
  mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,point)));
  Shader.SetGlobalMatrix("_CampusLakeVP",m*mirror.worldToCameraMatrix);
  return true;
 }
 void LateUpdate(){if(!survey)mirror.enabled=Sync();}
 void Toggle(){
  legacy=!legacy;current.SetActive(!legacy);previous.SetActive(legacy);
 }
 void Update(){
  if(survey)return;
  if(Input.GetKeyDown(KeyCode.Tab))Toggle();
  string[] keys={"panorama","library","entry","walk","gate","pavilion","crown","bridge","shore"};
  if(Input.GetKeyDown(KeyCode.Alpha0))Choose("tower");
  if(Input.GetKeyDown(KeyCode.F1))Choose("lotus");
  if(Input.GetKeyDown(KeyCode.F2))Choose("crossing");
  if(Input.GetKeyDown(KeyCode.F3))Choose("glass");
  if(Input.GetKeyDown(KeyCode.F4))Choose("roof");
  if(Input.GetMouseButton(1)){
   yaw+=Input.GetAxisRaw("Mouse X")*2.3f;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.3f,-88,88);
   cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
   Vector3 mv=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
   cam.transform.Translate(mv*(Input.GetKey(KeyCode.LeftShift)?37:6)*Time.unscaledDeltaTime);
  }
  for(int i=0;i<keys.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Choose(keys[i]);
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
   Texture cube=probes[k].texture;
   if(!cube){
    var p=probes[k];
    var go=new GameObject("Local capture");var cap=go.AddComponent<Camera>();cap.enabled=false;
    go.transform.position=p.transform.position;cap.nearClipPlane=.15f;cap.farClipPlane=615;
    cap.cullingMask=p.cullingMask;cap.clearFlags=CameraClearFlags.Skybox;cap.allowHDR=true;
    cap.GetUniversalAdditionalCameraData().renderShadows=false;
    var cubemap=new RenderTexture(256,256,24,RenderTextureFormat.ARGBHalf);
    cubemap.dimension=TextureDimension.Cube;cubemap.useMipMap=true;cubemap.autoGenerateMips=true;cubemap.Create();
    if(cap.RenderToCubemap(cubemap)){cube=cubemap;captures.Add(cubemap);}else cubemap.Release();
    Destroy(go);
   }
   Debug.Log("LabReport probe "+k+" "+(cube?cube.width:0));
   Shader.SetGlobalTexture(k==0?"_CampusPorch":"_CampusRoof",cube?cube:day);
  }
  Shader.SetGlobalFloat("_CampusProbeReady",1);
  if(!survey)yield break;
  Debug.Log("LabReport "+SystemInfo.graphicsDeviceName+" "+SystemInfo.processorType+" "+SystemInfo.graphicsDeviceType+" "+Screen.width+" RT "+rt.width+"x"+rt.height+" "+GraphicsSettings.currentRenderPipeline.name);
  CheckRoutes();
  var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
  var csv="view,frames,total_ms,ms_per_frame,equiv_fps,reflection\n";
  bool quick=Environment.GetCommandLineArgs().Contains("-quick");
  var shots=new[]{"panorama","pavilion","crossing","library","entry","tower","lotus","bridge","walk","shore","crown","gate","glass","roof","match"};
  foreach(var s in shots){
   if(s=="old"||legacy)Toggle();
   Choose(s=="old"?"match":s);
   for(int j=0;j<3;j++){Frame();yield return null;}
   Read(image,true);image.Apply(false);
   File.WriteAllBytes(Path.Combine(path,s+".png"),image.EncodeToPNG());
   int count=quick?2:48;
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
 void CheckRoutes(){
  Physics.SyncTransforms();
  void Walk(string label,Vector3 a,Vector3 b,int count){
   int hits=0,gaps=0;string first="";
   for(int j=0;j<count;j++){
    var p=Vector3.Lerp(a,b,(float)j/(count-1));
    if(!Physics.Raycast(p+Vector3.up*(label=="EastBridge"?2:.58f),Vector3.down,out RaycastHit floor,label=="EastBridge"?2.4f:.92f)){gaps++;continue;}
    var f=floor.point;
    var overlaps=Physics.OverlapCapsule(f+Vector3.up*.37f,f+Vector3.up*1.52f,.29f);
    if(overlaps.Length>0){hits++;if(first=="")first=overlaps[0].name;}
   }
   Debug.Log("LabReport walk "+label+" "+count+" blocked "+hits+" missed floor "+gaps+" "+first);
  }
  foreach(float dx in new float[]{-17,0,17})Walk("Portal"+dx,new Vector3(-198+dx,0,-429),new Vector3(-198+dx,0,-402),89);
  Walk("EastBridge",new Vector3(-128.44f,0,36.3f),new Vector3(-174.10f,0,87.07f),117);
  Walk("V01S",new Vector3(-10,.45f,3.31f),new Vector3(-33,.45f,3.31f),100);
  Walk("V01E",new Vector3(-3.28f,.45f,10),new Vector3(-3.28f,.45f,32),100);
  Walk("V06-E01",new Vector3(-21.5f,.16f,-10),new Vector3(-21.5f,.45f,14),121);
  Walk("V03",new Vector3(-79.5f,0,57.5f),new Vector3(-62.5f,0,74.5f),99);
  Walk("V04",new Vector3(-66,0,61),new Vector3(-43,0,40),112);
  Walk("V03-V04",new Vector3(-80,0,75),new Vector3(-60,0,55),112);
  for(int s=-1;s<=1;s+=2){
   Vector3 R(int j){float t=s*(64-j*58f/24)*Mathf.Deg2Rad;return new Vector3(-71+14.74f*Mathf.Sin(t-.78539816f),.022f+4.948f*j/24,66+14.74f*Mathf.Cos(t-.78539816f));}
   int missed=0,blocked=0;
   for(int i=0;i<=24;i++){Vector3 p=R(i);if(!Physics.Raycast(p+Vector3.up*.35f,Vector3.down,.7f))missed++;if(Physics.CheckCapsule(p+Vector3.up*.56f,p+Vector3.up*1.55f,.29f))blocked++;}
   Debug.Log("LabReport ramp "+s+" blocked "+blocked+" missed "+missed);
  }
 }
 readonly System.Collections.Generic.List<RenderTexture> captures=new System.Collections.Generic.List<RenderTexture>();
 void OnDestroy(){
  if(localPipe){QualitySettings.renderPipeline=original;Destroy(localPipe);}
  foreach(var cube in captures){cube.Release();Destroy(cube);}
  Shader.SetGlobalFloat("_CampusMirrorReady",0);Shader.SetGlobalFloat("_CampusProbeReady",0);if(cam)cam.targetTexture=null;if(mirror)mirror.targetTexture=null;
  if(rt)rt.Release();if(reflection)reflection.Release();
 }
}
