using UnityEditor;
public static class DayConverter {
 public static void Setup(){
  var f="Assets/LibraryLab/SkyProbe.HDR";var a=(TextureImporter)AssetImporter.GetAtPath(f);
  if(a.textureShape!=TextureImporterShape.TextureCube){
   a.textureShape=TextureImporterShape.TextureCube;a.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;a.maxTextureSize=512;a.SaveAndReimport();
  }
  LibraryBuilder.Build();
 }
}

