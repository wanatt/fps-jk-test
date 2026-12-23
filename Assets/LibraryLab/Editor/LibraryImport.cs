using UnityEditor;
using UnityEngine;
public class LibraryImport:AssetPostprocessor{
 void OnPreprocessModel(){
  if(!assetPath.StartsWith("Assets/LibraryLab/"))return;
  var a=(ModelImporter)assetImporter;
  a.importAnimation=false;a.importCameras=false;a.importLights=false;a.materialImportMode=ModelImporterMaterialImportMode.None;
  a.bakeAxisConversion=true;a.importNormals=ModelImporterNormals.Import;a.isReadable=false;
 }
 void OnPreprocessTexture(){
  if(!assetPath.StartsWith("Assets/LibraryLab/"))return;
  var a=(TextureImporter)assetImporter;
  a.mipmapEnabled=true;a.anisoLevel=6;a.maxTextureSize=2048;
  if(assetPath.EndsWith("_Normal.png"))a.textureType=TextureImporterType.NormalMap;
  if(assetPath.EndsWith("_Mask.png")){a.sRGBTexture=false;a.alphaIsTransparency=false;}
  if(assetPath.Contains("Foliage")){a.alphaIsTransparency=true;a.mipMapsPreserveCoverage=true;a.alphaTestReferenceValue=.45f;}
  if(assetPath.EndsWith(".hdr")){a.textureShape=TextureImporterShape.Texture2D;a.sRGBTexture=false;}
 }
 public static void Check(){
  foreach(string f in new[]{"Library","Lakeside"}){
   var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LibraryLab/"+f+".fbx"));
   var b=new Bounds();int n=0;
   foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){
    b.Encapsulate(r.bounds);
    if(n++<3||r.name.Contains("Pier_Ashlar"))Debug.Log("LabReport "+r.name+" "+r.bounds.ToString("F3"));
   }
   Debug.Log("LabReport "+f+" "+b.ToString("F3")+" renderers "+n);
  }
 }
}
