using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.Collections.Generic;
using System.IO;
public static class LibraryBuilder {
 const string root="Assets/LibraryLab/";
 const string file=root+"LibraryReview.unity";
 [System.Serializable] public class Surface {
  public string name,tex;public float[] c;public float rough,metal,glass,glow;
 }
 [System.Serializable] public class Meta {public Surface[] mats; public GalleryView[] views;}
 static Material New(string id,string shader){
  string path=root+"Surface/"+id+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  var s=Shader.Find(shader);
  if(!s)throw new System.Exception(shader);
  if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,path);}
  else {m.shader=s;EditorUtility.SetDirty(m);}
  return m;
 }
 static Material Make(Surface s){
  var col=new Color(s.c[0],s.c[1],s.c[2]);
  Texture2D Get(string tag)=>AssetDatabase.LoadAssetAtPath<Texture2D>(root+"maps/"+s.tex+"_"+tag+".png");
  bool leaf=s.tex=="Foliage";
  if(s.glass>0){
   var g=New(s.name,"JXUT/Architectural glazing");col.a=s.glass;if(s.name=="Skyglass"||s.name=="Gold")col.a=.82f;
   g.SetColor("_Tint",col);g.SetFloat("_IsLake",s.name=="Water"?1:0);
   if(s.tex=="Glass"){g.SetTexture("_Grain",Get("Normal"));g.SetTexture("_Surface",Get("Mask"));}
   g.renderQueue=s.name=="Water"?2990:3000;return g;
  }
  var m=New(s.name,"Universal Render Pipeline/Lit");m.enableInstancing=true;
  m.SetColor("_BaseColor",col);m.SetFloat("_Metallic",s.metal);m.SetFloat("_Smoothness",1-s.rough);
  if(s.metal>.5f){m.SetColor("_EmissionColor",col.linear*.119f);m.EnableKeyword("_EMISSION");}
  if(s.glow>0){m.SetColor("_EmissionColor",col.linear*s.glow*.76f);m.EnableKeyword("_EMISSION");}
  if(!string.IsNullOrEmpty(s.tex)){
   m.SetTexture("_BaseMap",Get("Base"));
   if(leaf){
    m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.42f);m.SetFloat("_Cull",0);
    m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;m.doubleSidedGI=true;
   }else{
    m.SetTexture("_BumpMap",Get("Normal"));m.SetFloat("_BumpScale",.45f);m.EnableKeyword("_NORMALMAP");
    m.SetTexture("_MetallicGlossMap",Get("Mask"));m.SetFloat("_Smoothness",1);
    m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetTexture("_OcclusionMap",Get("Mask"));m.EnableKeyword("_OCCLUSIONMAP");
   }
  }
  if(new[]{"Flower","Petal","Lime"}.Contains(s.name))m.SetFloat("_Cull",0);
  return m;
 }
 static void Meshes(GameObject go,Dictionary<string,Material> mats,bool site){
  int tris=0,colliders=0;
  var detail=new List<Renderer>();var main=new List<Renderer>();
  foreach(var r in go.GetComponentsInChildren<MeshRenderer>()){
   var key=r.name.Split('_').FirstOrDefault(s=>mats.ContainsKey(s));
   if(key==null)throw new System.Exception("no surface "+r.name);
   var m=mats[key];r.sharedMaterial=m;
   var mesh=r.GetComponent<MeshFilter>().sharedMesh;
   tris+=(int)mesh.GetIndexCount(0)/3;
   bool glass=m.shader.name.StartsWith("JXUT");
   if(glass){r.shadowCastingMode=ShadowCastingMode.Off;r.gameObject.layer=9;}
   if(key=="Water")r.gameObject.layer=10;
   if(site&&r.name.Contains("Canopy")){
    var l=r.gameObject.AddComponent<LODGroup>();l.SetLODs(new[]{new LOD(.018f,new Renderer[]{r})});l.RecalculateBounds();
   }
   bool small=r.name.Contains("Letter")||r.name.Contains("Entrance")||key=="Blind"||key=="Veil"||key=="Stripe"||key=="Light"||r.name.Contains("Plant");
   (small?detail:main).Add(r);
   if((!site&&!small&&(key=="Concrete"||key=="Step"||key=="Ivory"||key=="Ashlar"||key=="Core"||key=="CoolWall"||key=="Roof"||glass))||
    (site&&r.name.Contains("Quay")&&key!="Water"&&key!="Steel"&&key!="Belt"&&key!="Grass")){
    var c=r.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mesh;colliders++;
   }
  }
  if(!site){
   var l=go.AddComponent<LODGroup>();l.SetLODs(new[]{new LOD(.31f,main.Concat(detail).ToArray()),new LOD(.024f,main.ToArray())});l.RecalculateBounds();
   var doors=new GameObject("Recessed doors");doors.transform.SetParent(go.transform);
   doors.transform.position=new Vector3(-10.05f,1.77f,10.05f);doors.transform.rotation=Quaternion.Euler(0,-45,0);
   doors.AddComponent<BoxCollider>().size=new Vector3(12.6f,2.64f,.16f);
  }
  Debug.Log("LabReport "+go.name+" triangles "+tris+" colliders "+colliders+" far excludes "+detail.Count);
 }
 static ReflectionProbe Probe(Vector3 loc,Vector3 span){
  var p=new GameObject("Survey probe").AddComponent<ReflectionProbe>();p.transform.position=loc;p.size=span;p.resolution=256;p.hdr=true;
  p.mode=ReflectionProbeMode.Realtime;p.refreshMode=ReflectionProbeRefreshMode.ViaScripting;p.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
  p.cullingMask=~((1<<9)|(1<<10));p.nearClipPlane=.25f;p.farClipPlane=650;p.clearFlags=ReflectionProbeClearFlags.Skybox;
  return p;
 }
 public static void Build(){
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var meta=JsonUtility.FromJson<Meta>(File.ReadAllText(root+"LibraryData.json"));
  var mats=meta.mats.ToDictionary(x=>x.name,x=>Make(x));
  var day=AssetDatabase.LoadAssetAtPath<Cubemap>(root+"SkyProbe.HDR");RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;RenderSettings.customReflectionTexture=day;
  var sky=New("Daylight","Skybox/Panoramic");sky.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Day.hdr"));sky.SetFloat("_Exposure",1.31f);
  RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.81f,.88f,.96f);
  RenderSettings.ambientEquatorColor=new Color(.66f,.68f,.715f);RenderSettings.ambientGroundColor=new Color(.56f,.52f,.49f);
  RenderSettings.fog=false;RenderSettings.reflectionIntensity=.88f;
  var sun=new GameObject("Solar").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.intensity=2.07f;
  sun.color=new Color(1,.951f,.89f);sun.shadowStrength=.89f;sun.shadowBias=.14f;sun.shadowNormalBias=.33f;
  sun.transform.rotation=Quaternion.LookRotation(new Vector3(-.28f,-.86f,.82f));RenderSettings.sun=sun;
  var c=new GameObject("Library camera").AddComponent<Camera>();c.tag="MainCamera";c.farClipPlane=900;c.nearClipPlane=.087f;c.allowMSAA=true;c.allowHDR=true;
  c.GetUniversalAdditionalCameraData().renderPostProcessing=true;c.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.FastApproximateAntialiasing;
  var review=c.gameObject.AddComponent<LibraryReview>();review.views=meta.views;review.sun=sun;review.day=day;
  meta.views[0].Apply(c);
  var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(root+"Survey.asset");
  if(!profile){
   profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,root+"Survey.asset");
   var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.Neutral);AssetDatabase.AddObjectToAsset(tone,profile);
   var exp=profile.Add<ColorAdjustments>();exp.postExposure.Override(-.18f);AssetDatabase.AddObjectToAsset(exp,profile);
  }
  var vol=new GameObject("Exposure").AddComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=profile;
  GameObject InstantiateAsset(string path){
   var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
   PrefabUtility.UnpackPrefabInstance(o,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);return o;
  }
  var site=InstantiateAsset(root+"Lakeside.fbx");Meshes(site,mats,true);
  var terrain=new GameObject("Land collision");terrain.transform.SetParent(site.transform);terrain.transform.SetPositionAndRotation(new Vector3(0,-.535f,0),Quaternion.Euler(0,-45,0));terrain.AddComponent<BoxCollider>().size=new Vector3(390,1,238);
  var current=InstantiateAsset(root+"Library.fbx");review.current=current;Meshes(current,mats,false);
  var prior=InstantiateAsset("Assets/Models/Library.prefab");prior.name="Legacy library";prior.transform.position=new Vector3(-67.5975f,-.61f,56.525f);prior.SetActive(false);review.previous=prior;
  var light=new GameObject("Reading room").AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.87f,.68f);light.range=12;light.intensity=5;
  light.transform.position=new Vector3(-12.5f,3,12.5f);light.transform.SetParent(current.transform);
  review.probes=new[]{Probe(new Vector3(-10,2.6f,1),new Vector3(65,60,66)),Probe(new Vector3(-66,15,83),new Vector3(250,110,255))};
  review.probes[0].importance=3;
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,file);
  var target=System.Environment.GetEnvironmentVariable("LABOUT");Directory.CreateDirectory(target);
  var b=BuildPipeline.BuildPlayer(new[]{file},Path.Combine(target,"Library.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
  Debug.Log("LabReport "+b.summary.result+" "+b.summary.totalSize);
  if(b.summary.totalErrors>0)throw new System.Exception("Build failed");
 }
}

