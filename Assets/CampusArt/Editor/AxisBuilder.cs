using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;
using System.Collections.Generic;
using System.IO;
public static class AxisBuilder {
 const string root="Assets/CampusArt/";
 const string file=root+"Scenes/CampusAxis.unity";
 [System.Serializable] public class Surface {
  public string name,tex;public float[] c;public float rough,metal,glass,glow;
 }
 [System.Serializable] public class Meta {public Surface[] mats; public CampusView[] views;}
 static Material New(string id,string shader){
  string path=root+"Materials/"+id+".mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  var s=Shader.Find(shader);
  if(!s)throw new System.Exception(shader);
  if(!m){m=new Material(s);AssetDatabase.CreateAsset(m,path);}
  else {m.shader=s;EditorUtility.SetDirty(m);}
  return m;
 }
 static Material Make(Surface s){
  var old=AssetDatabase.LoadAssetAtPath<Material>(root+"Materials/"+s.name+".mat");
  if(old)return old;
  var col=new Color(s.c[0],s.c[1],s.c[2]);
  Texture2D Get(string tag)=>AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Textures/"+s.tex+"_"+tag+".png");
  bool leaf=s.tex=="Foliage";
  if(s.glass>0){
   var g=New(s.name,"CampusArt/Library glazing");col.a=s.glass;if(s.name=="Skyglass"||s.name=="Gold")col.a=.82f;
   g.SetColor("_Tint",col);g.SetFloat("_IsLake",s.name=="Water"?1:0);
   if(s.tex=="Glass"){g.SetTexture("_Grain",Get("Normal"));g.SetTexture("_Surface",Get("Mask"));}
   g.SetTexture("_CampusEnv",AssetDatabase.LoadAssetAtPath<Cubemap>(root+"Textures/SkyProbe.hdr"));g.renderQueue=s.name=="Water"?2990:3000;return g;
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
  if(new[]{"Lily","Blush","Moss","PondLeaf","Flower","Petal","Lime"}.Contains(s.name))m.SetFloat("_Cull",0);
  return m;
 }

 const string folder=root+"Architecture/Axis/";
 public static void Build(){
  var meta=JsonUtility.FromJson<Meta>(File.ReadAllText(folder+"Axis.json"));
  var mats=meta.mats.ToDictionary(x=>x.name,x=>Make(x));
  var scene=EditorSceneManager.OpenScene(root+"Scenes/CampusArtReview.unity");
  var prev=Object.FindFirstObjectByType<CampusArtReview>();
  var review=prev.gameObject.AddComponent<AxisReview>();
  review.probes=prev.probes;review.sun=prev.sun;review.day=prev.day;review.current=prev.current;review.previous=prev.previous;
  review.views=prev.views.Concat(meta.views).ToArray();
  Object.DestroyImmediate(prev);
  var add=new GameObject("CampusAxisAdditions");
  foreach(string id in new[]{"MainGate","Lantian","Island","CourtGarden","Lakeshore","LibraryGarden"}){
   string f=folder+id+".fbx";
   var a=(ModelImporter)AssetImporter.GetAtPath(f);
   a.importAnimation=false;a.importLights=false;a.importCameras=false;a.bakeAxisConversion=true;a.materialImportMode=ModelImporterMaterialImportMode.None;
   if(AssetDatabase.WriteImportSettingsIfDirty(a.assetPath))AssetDatabase.ImportAsset(a.assetPath);
   var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(f));
   PrefabUtility.UnpackPrefabInstance(o,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
   int tris=0;var main=new List<Renderer>();var detail=new List<Renderer>();
   foreach(var r in o.GetComponentsInChildren<MeshRenderer>()){
    var key=r.name.Split('_').FirstOrDefault(t=>mats.ContainsKey(t));
    if(key==null)throw new System.Exception("no surface "+r.name);
    r.sharedMaterial=mats[key];
    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
    tris+=(int)mesh.GetIndexCount(0)/3;
    if(key=="Curtain"||key=="Window"){r.shadowCastingMode=ShadowCastingMode.Off;r.gameObject.layer=9;}
    bool plant=r.name.Contains("Stand")||r.name.Contains("Canopy")||r.name.Contains("Salix")||r.name.Contains("Bed");
    if(plant){
     if(r.name.Contains("Stand"))r.shadowCastingMode=ShadowCastingMode.Off;
     var lod=r.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.011f,new Renderer[]{r})});lod.RecalculateBounds();
    }
    bool trim=r.name.Contains("Letter")||r.name.Contains("Bronze")||r.name.Contains("Jointing")||r.name.Contains("Eaves")||r.name.Contains("Glazed")||r.name.Contains("Cycle");
    if(id=="MainGate"||id=="Lantian")(trim?detail:main).Add(r);
    bool collision=(!r.name.Contains("Lotus")&&!plant&&!trim&&key!="Shrub"&&key!="Reed"&&key!="Branch"&&key!="Crown"&&key!="Gilt"&&key!="Light"&&key!="Olive"&&key!="Stripe"&&key!="WhiteSteel"&&key!="Ochre"&&!r.name.Contains("Background"));
    if(r.name.Contains("Glazed")||r.name.Contains("Eaves"))collision=key=="Glaze"||key=="Ochre";
    if(collision)r.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
   }
   if(id=="Lantian"){
    var lod=o.AddComponent<LODGroup>();
    var reduced=main.Concat(detail).Where(t=>!t.name.Contains("Letter")&&!t.name.Contains("_Ridge_")&&!t.name.Contains("_Gilt_")&&!t.name.Contains("_WhiteSteel_")&&!t.name.Contains("_Teal_")).ToArray();
    lod.SetLODs(new[]{new LOD(.117f,main.Concat(detail).ToArray()),new LOD(.011f,reduced)});lod.RecalculateBounds();
   }
   if(id=="MainGate"){
    var lod=o.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.084f,main.Concat(detail).ToArray()),new LOD(.009f,main.ToArray())});lod.RecalculateBounds();
   }
   Debug.Log("LabReport "+id+" tris "+tris);
   o.name=id;
   PrefabUtility.SaveAsPrefabAssetAndConnect(o,root+"Prefabs/Axis_"+id+".prefab",InteractionMode.AutomatedAction);
   o.transform.SetParent(add.transform,false);
   o.transform.localPosition=id=="MainGate"||id=="CourtGarden"?new Vector3(-198,0,-417):id=="Lantian"||id=="Island"?new Vector3(-197.44f,0,112.30f):Vector3.zero;
  }
  var asset=PrefabUtility.SaveAsPrefabAsset(add,root+"Prefabs/CampusAxisAdditions.prefab");
  review.views.First(x=>x.name=="panorama").Apply(review.GetComponent<Camera>());
  EditorSceneManager.SaveScene(scene,file);
  var extra=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var placed=(GameObject)PrefabUtility.InstantiatePrefab(asset);placed.transform.position=new Vector3(198,0,417);
  EditorSceneManager.SaveScene(extra,root+"Scenes/AxisAdditive.unity");
  AssetDatabase.SaveAssets();
  if(System.Environment.GetEnvironmentVariable("LABOUT")==null)return;
  var target=System.Environment.GetEnvironmentVariable("LABOUT");Directory.CreateDirectory(target);
  var b=BuildPipeline.BuildPlayer(new[]{file},Path.Combine(target,"Library.exe"),BuildTarget.StandaloneWindows64,BuildOptions.None);
  Debug.Log("LabReport "+b.summary.result+" "+b.summary.totalSize);
  if(b.summary.totalErrors>0)throw new System.Exception("Build failed");
 }
}
