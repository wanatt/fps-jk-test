using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static Forge;

// A clean copy of the procedural meshes for offline inspection, reuse and presentation.
// Run the command from edit mode. Earlier exports and unsaved work are left intact.
public static class ModelShelf {
    [MenuItem("AirRail/Export campus model library")]
    public static void Export(){
        if(Application.isPlaying) return;
        if(Application.isBatchMode)EditorSceneManager.OpenScene("Assets/Scenes/Terminal.unity");
        var old=SceneManager.GetActiveScene();
        if(string.IsNullOrEmpty(old.path)){Debug.LogWarning("Save the current scene before exporting.");return;}
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try{
            var path=AssetDatabase.GenerateUniqueAssetPath("Assets/Models");
            AssetDatabase.CreateFolder("Assets",Path.GetFileName(path));
            var map=new GameObject("CampusSources");
            var world=new CampusWorld(map.transform,true);
            Hardware.Carbine(map.transform);
            Hardware.Walker(map.transform);
            Hardware.Drone(map.transform);
            var mat=new Material(Forge.surface);
            AssetDatabase.CreateAsset(mat,path+"/Coast.mat");
            int verts=0,count=0;
            void Save(string id,System.Func<string,bool> match){
                var group=new GameObject(id);
                int n=0;
                foreach(var src in map.GetComponentsInChildren<MeshFilter>()){
                    if(!match(src.name))continue;
                    var data=Object.Instantiate(src.sharedMesh);
                    data.name=src.name;
                    data.RecalculateBounds();
                    var pivot=data.bounds.center;pivot.y=data.bounds.min.y;
                    if(id=="BluePavilion")pivot=XZ(world.buildings.Find(b=>b.id==295276940).Center());
                    var pts=data.vertices;
                    for(int k=0;k<pts.Length;k++)pts[k]-=pivot;
                    data.vertices=pts;data.RecalculateBounds();
                    AssetDatabase.CreateAsset(data,path+"/"+id+"_"+(++n)+".asset");
                    var child=new GameObject(src.name,typeof(MeshFilter),typeof(MeshRenderer));
                    child.transform.SetParent(group.transform,false);
                    child.GetComponent<MeshFilter>().sharedMesh=data;child.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    verts+=pts.Length;
                }
                if(n==0)throw new System.Exception("Model not found "+id);
                PrefabUtility.SaveAsPrefabAsset(group,path+"/"+id+".prefab");
                Object.DestroyImmediate(group);count++;
            }
            Save("SouthGate",s=>s.StartsWith("校门"));
            Save("BluePavilion",s=>s.StartsWith("蓝天阁"));
            Save("Library",s=>s.StartsWith("图书馆"));
            Save("Athletics",s=>s.StartsWith("校内运动场"));
            Save("Range",s=>s.StartsWith("03 ·"));
            Save("Drone",s=>s.StartsWith("Rotor"));
            Save("Carbine",s=>s.StartsWith("R-07"));
            Save("Walker",s=>s.StartsWith("M-03"));
            AssetDatabase.SaveAssets();
            Debug.Log("LIBRARY_SAVED count="+count+" vertices="+verts+" path="+path);
        }finally{
            SceneManager.SetActiveScene(old);
            EditorSceneManager.CloseScene(scene,true);
        }
    }
}
