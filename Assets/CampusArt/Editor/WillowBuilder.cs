using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using Random=UnityEngine.Random;

public static class WillowBuilder {
 const string root="Assets/CampusArt/",dir=root+"Willow/",maps=dir+"Maps/",scenePath=root+"Scenes/QiuzhenAfternoon.unity";
 static string bin=>Path.GetFullPath("../LibLab/V2/evening/pack/");
 [System.Serializable] public class Catalog{public Plant[] items;}
 [System.Serializable] public class Plant{public string id;public int count;public Section[] sub;}
 [System.Serializable] public class Section{public string id,texture; public float[] color;public int count; public bool leaf,alpha;}
 static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
 static Dictionary<string,Material[]> mats=new Dictionary<string,Material[]>();
 static T Get<T>(string p) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(p);
 static Texture2D Map(string s)=>Get<Texture2D>(maps+s);
 static T Save<T>(T o,string name) where T:Object{
  var old=Get<T>(dir+name);
  o.name=Path.GetFileNameWithoutExtension(name);
  if(old){EditorUtility.CopySerialized(o,old);EditorUtility.SetDirty(old);return old;}
  AssetDatabase.CreateAsset(o,dir+name);return o;
 }
 static void Import(){
  meshes.Clear();mats.Clear();
  foreach(string f in Directory.GetFiles(maps)){
   if(f.EndsWith(".meta"))continue;
   var ti=AssetImporter.GetAtPath(f.Replace((char)92,'/')) as TextureImporter;
   if(!ti)continue;
   if(f.EndsWith("hdr")){ti.sRGBTexture=false;ti.textureShape=TextureImporterShape.Texture2D;ti.maxTextureSize=4096;}
   else if(f.Contains("Normal_GL")){ti.textureType=TextureImporterType.NormalMap;ti.maxTextureSize=1024;}
   else{ti.alphaIsTransparency=true;ti.mipMapsPreserveCoverage=true;ti.alphaTestReferenceValue=.31f;ti.maxTextureSize=f.EndsWith(".jpg")?2048:1024;}
   if(AssetDatabase.WriteImportSettingsIfDirty(ti.assetPath))AssetDatabase.ImportAsset(ti.assetPath);
  }
  var cat=JsonUtility.FromJson<Catalog>(File.ReadAllText(bin+"index.json"));
  foreach(var p in cat.items){
   var mesh=Get<Mesh>(dir+p.id+".asset");
   if(!mesh){
    using(var br=new BinaryReader(File.OpenRead(bin+p.id+".mesh"))){
     mesh=new Mesh();if(p.count>65000)mesh.indexFormat=IndexFormat.UInt32;
     Vector3[] v=new Vector3[p.count],n=new Vector3[p.count];Vector2[] uv=new Vector2[p.count];Color32[] col=new Color32[p.count];
     Vector3 V()=>new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
     for(int j=0;j<p.count;j++){
      v[j]=V();n[j]=V();uv[j]=new Vector2(br.ReadSingle(),br.ReadSingle());
      Vector3 vc=V();col[j]=new Color(vc.x,vc.y,vc.z,br.ReadSingle());
     }
     mesh.vertices=v;mesh.uv=uv;mesh.colors32=col;mesh.subMeshCount=p.sub.Length;
     for(int j=0;j<p.sub.Length;j++){
      var s=p.sub[j];int[] idx=new int[s.count];System.Buffer.BlockCopy(br.ReadBytes(idx.Length*4),0,idx,0,idx.Length*4);
      if(s.leaf&&s.id!="Dense0"&&!s.id.StartsWith("Lotus")&&!s.id.StartsWith("Pads")&&s.id!="Magnolia1"){
       var used=new HashSet<int>(idx);float h=v.Max(q=>q.y);
       foreach(int k in used){
        Vector3 l=(v[k]-Vector3.up*h*.59f).normalized;
        n[k]=(l*.53f+Vector3.up*.68f+n[k]*.37f).normalized;
       }
      }
      mesh.SetTriangles(idx,j,false);
     }
     mesh.normals=n;mesh.RecalculateBounds();mesh.RecalculateTangents();
     mesh=Save(mesh,p.id+".asset");
    }
   }
   meshes[p.id]=mesh;
   mats[p.id]=p.sub.Select(s=>{
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.enableInstancing=true;
    var c=new Color(s.color[0],s.color[1],s.color[2]);
    if(s.texture!="")m.SetTexture("_BaseMap",Map(s.texture));
    if(s.id=="Grass0")c=new Color(.34f,.462f,.221f);
    if(s.id=="Rush0"||s.id=="Reeds0")c=new Color(.427f,.52f,.263f);
    if(s.id=="Willow1")c=new Color(.28f,.238f,.144f);
    if(s.id=="Willow0"||s.id=="Osmanthus0")c=new Color(.91f,1,.89f);
    if(s.id=="Dense1")c=new Color(.48f,.766f,.415f);
    if(s.id=="Magnolia4")c=new Color(.96f,1,.955f);
    if(s.id=="Lotus3"||s.id=="LotusB3")c=new Color(1,.92f,.973f);
    if(s.id=="Mid1"||s.id=="Broad1"||s.id=="Grove1"||s.id=="Salix1"||s.id=="Pine1")c=new Color(.694f,.742f,.642f);
    if(s.id=="Magnolia4")c=new Color(.818f,.87f,.8f);
    if(s.id=="Willow0")c=new Color(.964f,1f,.927f);
    if(p.id=="Hedge"||p.id=="Azalea"&&s.alpha)c=new Color(.80f,.84f,.75f);
    m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
    m.SetFloat("_EnvironmentReflections",0);m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
    m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",p.id=="Pot"?.32f:.155f);m.SetFloat("_Cull",0);m.doubleSidedGI=true;
    if(s.alpha){
     m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.29f);m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;
    }
    return Save(m,s.id+".mat");
   }).ToArray();
  }
 }
 static Transform world;static int total;
 static float R(float l,float h)=>Random.Range(l,h);
 static string Pick(params string[] keys)=>keys[Random.Range(0,keys.Length)];
 static GameObject Put(string key,Vector3 pos,float h=0,string lod=null,float angle=-1000){
  var go=new GameObject(key+" "+(++total));go.transform.parent=world;go.transform.position=pos;
  go.transform.localRotation=Quaternion.Euler(0,angle<-999?R(0,360):angle,0);
  Renderer Draw(string id){
   var g=new GameObject(id);
   g.transform.SetParent(go.transform,false);
   var mesh=meshes[id];g.AddComponent<MeshFilter>().sharedMesh=mesh;
   if(h>0)g.transform.localScale=Vector3.one*(h/Mathf.Max(mesh.bounds.size.y,.01f));
   var r=g.AddComponent<MeshRenderer>();r.sharedMaterials=mats[id];
   r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   r.shadowCastingMode=ShadowCastingMode.TwoSided;
   if(id=="Grove"||id=="Pads")r.shadowCastingMode=ShadowCastingMode.Off;
   return r;
  }
  var main=Draw(key);var l=go.AddComponent<LODGroup>();
  float cut=key=="Grove"?.015f:h>4?.018f:.009f;
  if(lod!=null)l.SetLODs(new[]{new LOD(key=="Willow"?.119f:.195f,new[]{main}),new LOD(cut,new[]{Draw(lod)})});
  else l.SetLODs(new[]{new LOD(cut,new[]{main})});
  l.RecalculateBounds();return go;
 }
 static void Landscape(){
  var rs=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).OrderBy(x=>x.name).ThenBy(x=>x.transform.position.x).ToArray();
  var lawn=new Material(Get<Material>(root+"Materials/Grass.mat"));lawn.SetTexture("_BaseMap",Map("Lawn.jpg"));lawn.SetColor("_BaseColor",new Color(.788f,.864f,.766f));lawn=Save(lawn,"Lawn.mat");
  var water=new Material(Shader.Find("CampusArt/Qiuzhen Ripples"));water.SetFloat("_IsLake",1);water.SetTexture("_Grain",Map("T_Water_MacroNormal_GL_2K.png"));water.SetTexture("_Surface",Map("T_Water_MicroRippleNormal_GL_2K.png"));water.renderQueue=2990;water=Save(water,"Qiuzhen.mat");
  int nt=0;
  foreach(var r in rs){
   string s=r.name;var p=r.transform.position;
   if(s.Contains("_Water_"))r.sharedMaterial=water;
   if(s.Contains("_Grass_"))r.sharedMaterial=lawn;
   if(s.StartsWith("AR_Pots")||s.StartsWith("AR_Lotus")||s.StartsWith("AR_Path_Shrub")||s.StartsWith("AR_Path_Branch")||s.StartsWith("AR_Bank_Shrub"))r.gameObject.SetActive(false);
   if(s.StartsWith("AR_Bed")){
    if(s.Contains("_Concrete_")||s.Contains("_Grass_")){
     if(s.Contains("_Grass_")){
      var b=r.bounds;int count=Mathf.RoundToInt(b.size.x/1.58f);
      for(int i=0;i<count;i++){
       var q=new Vector3(b.min.x+(i+.5f)*b.size.x/count,b.max.y,b.center.z);
       Put("Hedge",q,.76f,null,0);
       Put(i%3==1?"Red":"Azalea",q+new Vector3(R(-.36f,.36f),0,.58f),R(.48f,.86f));
       Put("Grass",q+new Vector3(0,0,-.68f),.32f);
      }
     }
    }else r.gameObject.SetActive(false);
   }
   if(!s.StartsWith("AR_Canopy")&&!s.StartsWith("AR_Salix")&&!s.StartsWith("AR_Stand"))continue;
   r.gameObject.SetActive(false);if(!s.Contains("_Bark_"))continue;
   float oldH=r.bounds.size.y;p.y-=.048f;
   if(s.StartsWith("AR_Salix")){Put("Willow",p,R(7.9f,10.4f),"Salix");continue;}
   if(s.StartsWith("AR_Stand")){
    if(Random.value<.27f)continue;
    Put(Pick("Grove","Mid","Broad","Pine"),p,R(9,16));continue;
   }
   float dist=Vector2.Distance(new Vector2(-197.44f,112.30f),new Vector2(p.x,p.z));
   if(dist<39){
    if(p.z<104&&p.x>-186&&p.x<-169&&p.z<98)continue;
    if(Random.value<.23f)continue;
    if(++nt%7==0)Put("Magnolia",p,R(8.2f,11.2f),"Broad");
    else Put(Pick("Broad","Mid","Grove"),p,R(6,12));
   }else if(p.z>-60&&p.z<155&&p.x>-147&&p.x<46){
    bool hero=Mathf.Abs(p.z+17.6f)<1||Mathf.Abs(p.x-23)<1||Mathf.Abs(p.z+25.65f)<1;
    if(hero&&++nt%3!=0)Put(nt%4==1?"Osmanthus":"Magnolia",p,R(8.7f,12.4f),"Broad");
    else Put(Pick("Mid","Broad","Grove"),p,R(7.8f,13.75f));
   }else Put(Pick("Mid","Grove","Broad"),p,R(8.8f,14.9f));
  }
  for(int i=0;i<6;i++){
   float u=32-i*4.2f;
   Put("Pot",new Vector3(-u,.454f,.58f),1.26f);
   Put("Pot",new Vector3(-.58f,.454f,u),1.26f);
  }
  for(int i=0;i<97;i++){
   float a=i*2*Mathf.PI/97;var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   if(u.z<-.4f&&Mathf.Abs(u.x)<.92f)continue;
   var p=new Vector3(-197.44f,.055f,112.30f)+u*R(30.6f,35f);
   Put(i%4==1?"Red":"Hedge",p,R(1.04f,1.7f));
   Put("Rush",p+u*1.55f,R(.51f,1.17f));
  }
  foreach(var c in new[]{new Vector3(-171,-1.197f,60),new Vector3(-181,-1.197f,67),new Vector3(-130,-1.197f,73),new Vector3(-126,-1.197f,80),new Vector3(-113,-1.197f,84),new Vector3(-163,-1.197f,112),new Vector3(-194,-1.197f,72)}){
   for(int j=0;j<23;j++){
    var b=Random.insideUnitCircle*3.95f;
    Put(j%4==0?Pick("Lotus","LotusB"):"Pads",c+new Vector3(b.x,R(.001f,.018f),b.y));
   }
  }
  for(int i=0;i<64;i++){
   float a=i*2*Mathf.PI/64;var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   if(u.z<-.57f&&Mathf.Abs(u.x)>.45f)continue;
   var p=new Vector3(-197.44f,-1.265f,112.30f)+u*R(38.13f,38.88f);
   if(Mathf.Sin(a*9+.54f)+Mathf.Sin(a*4.0f)>.12f){
    for(int j=0;j<4;j++){
     var q=p+new Vector3(-u.z,0,u.x)*R(-1.98f,1.98f)+u*R(.05f,.79f);
     Put(j%2==0?"Rush":"Reeds",q,R(.73f,1.68f));
    }
   }
  }
 }
 static void Banks(){
  Random.InitState(7294);
  for(int k=0;k<36;k++){
   float a=k*Mathf.PI*2/36;
   var u=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   if(u.z<-.45f&&((Mathf.Abs(u.x)>.47f&&Mathf.Abs(u.x)<.87f)||Mathf.Abs(u.x)<.155f))continue;
   var t=new Vector3(-u.z,0,u.x);var p=new Vector3(-197.44f,.047f,112.3f)+u*R(30.7f,33.8f);
   for(int j=0;j<7;j++){
    var q=p+t*(j-3)*.89f+u*R(-.8f,.78f);
    Put(j%3==1?"Red":"Hedge",q,R(.96f,1.69f),null,-a*Mathf.Rad2Deg+90+R(-14,14));
    Put(j%3==0?"Azalea":"Rush",q+u*1.33f,R(.488f,.945f));
   }
  }
  foreach(int sign in new[]{-1,1}){
   var t=new Vector3(.7071068f,0,.7071068f);var n=new Vector3(-.7071068f,0,.7071068f);
   for(int k=0;k<3;k++){
    var p=new Vector3(-71,.01f,66)+t*(sign*(23+k*13))+n*(k-3);
    for(int j=0;j<6;j++){
     Put(j%3==0?"Red":"Hedge",p+t*(j-2.5f)*1.4f,R(.56f,1.12f),null,-45f);
    }
   }
  }
 }
 public static void Build(){
  Import();
  var scene=EditorSceneManager.OpenScene(root+"Scenes/CampusAxis.unity");
  var prev=Object.FindFirstObjectByType<AxisReview>();
  var r=prev.gameObject.AddComponent<WillowReview>();r.sun=prev.sun;r.probes=prev.probes;
  r.previous=prev.previous;r.current=prev.current;r.views=prev.views;r.day=prev.day;
  Object.DestroyImmediate(prev);
  var sky=new Material(Shader.Find("CampusArt/Afternoon"));sky.SetTexture("_Cloud",Map("Summer.hdr"));sky.SetTexture("_Sun",Map("Dusk.hdr"));
  RenderSettings.skybox=Save(sky,"Afternoon.mat");
  var volume=new GameObject("Lake afternoon grade").AddComponent<Volume>();volume.isGlobal=true;volume.priority=15;
  var profile=Get<VolumeProfile>(dir+"Afternoon.asset");
  if(profile==null){
   profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,dir+"Afternoon.asset");
   var c=profile.Add<ColorAdjustments>();c.contrast.Override(10);c.saturation.Override(-4);c.postExposure.Override(.08f);
   AssetDatabase.AddObjectToAsset(c,profile);
   var tm=profile.Add<Tonemapping>();tm.mode.Override(TonemappingMode.Neutral);AssetDatabase.AddObjectToAsset(tm,profile);
   EditorUtility.SetDirty(profile);
  }
  volume.sharedProfile=profile;
  world=new GameObject("Qiuzhen vegetation").transform;Random.InitState(417);total=0;
  Landscape();Banks();
  var bounce=new GameObject("Lake diffuse return").AddComponent<Light>();
  bounce.type=LightType.Directional;bounce.shadows=LightShadows.None;
  bounce.intensity=.56f;bounce.color=new Color(.818f,.907f,1f);
  bounce.transform.rotation=Quaternion.LookRotation(new Vector3(.61f,-.37f,-.79f));
  RenderSettings.sun=r.sun;
  Debug.Log("LabReport Planted "+total);
  PrefabUtility.SaveAsPrefabAssetAndConnect(world.gameObject,root+"Prefabs/QiuzhenPlanting.prefab",InteractionMode.AutomatedAction);
  EditorSceneManager.SaveScene(scene,scenePath);AssetDatabase.SaveAssets();
  var target=System.Environment.GetEnvironmentVariable("LABOUT");if(string.IsNullOrEmpty(target))return;
  Directory.CreateDirectory(target);
  var b=BuildPipeline.BuildPlayer(new[]{scenePath},Path.Combine(target,"Library.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
  Debug.Log("LabReport "+b.summary.result+" "+b.summary.totalSize);
  if(b.summary.totalErrors>0)throw new System.Exception("Build failed");
 }
}
