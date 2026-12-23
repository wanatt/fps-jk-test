using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEditor.Animations;
using UnityEngine.Rendering;

public static class AirRailBuild {
    static readonly string[] scenes = {"Terminal","Campus","Debrief"};
    [MenuItem("AirRail/Prepare scenes")]
    public static void Prepare() {
        GraphicsSettings.defaultRenderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        QualitySettings.SetQualityLevel(1);
        PlayerSettings.companyName="BlueOrbit";
        PlayerSettings.productName="AirRail";
        PlayerSettings.defaultScreenWidth=1600;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        SetupAnimation();
        foreach(var id in scenes) {
            string path="Assets/Scenes/"+id+".unity";
            if(File.Exists(path)) continue;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("AirRail · "+id).AddComponent<AirRail>();
            EditorSceneManager.SaveScene(scene,path);
        }
        EditorBuildSettings.scenes=scenes.Select(id=>new EditorBuildSettingsScene("Assets/Scenes/"+id+".unity",true)).ToArray();
        EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
        AssetDatabase.SaveAssets();
        Debug.Log("AIRRAIL_SCENES_READY "+GraphicsSettings.defaultRenderPipeline);
    }
    // The animated rotor assembly is a child. Its parent owns flight and hits.
    static void SetupAnimation(){
        string path="Assets/Resources/Rotor.controller";
        if(File.Exists(path)) return;
        var c=AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm=c.layers[0].stateMachine;
        c.AddParameter("Mode",AnimatorControllerParameterType.Int);
        var states=new AnimatorState[3];
        for(int i=0;i<3;i++){
            string n=new[]{"Cruise","Fire","Fall"}[i];
            AnimationClip clip=new AnimationClip{name=n,frameRate=30};
            clip.SetCurve("",typeof(Transform),"localEulerAnglesRaw.z",new AnimationCurve(new Keyframe(0,0),new Keyframe(.15f,i==2?80:(i==0?6:-19)),new Keyframe(.42f,i==2?160:0)));
            clip.SetCurve("",typeof(Transform),"localEulerAnglesRaw.x",AnimationCurve.Linear(0,i==1?-16:0,.42f,i==2?220:0));
            var cfg=AnimationUtility.GetAnimationClipSettings(clip);
            cfg.loopTime=i!=2;
            AnimationUtility.SetAnimationClipSettings(clip,cfg);
            AssetDatabase.CreateAsset(clip,"Assets/"+n+".anim");
            states[i]=sm.AddState(n,new Vector3(i*210,160,0)); states[i].motion=clip;
        }
        sm.defaultState=states[0];
        for(int a=0;a<2;a++) for(int b=0;b<3;b++) if(a!=b){
            var tr=states[a].AddTransition(states[b]); tr.hasExitTime=false;tr.duration=.06f;
            tr.AddCondition(AnimatorConditionMode.Equals,b,"Mode");
        }
    }
    [MenuItem("AirRail/Windows build")]
    public static void Build(){
        Prepare();
        string output=Environment.GetEnvironmentVariable("AIRRAIL_OUTPUT")??"../Build/肖铭科 fps jk test.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Select(s=>s.path).ToArray(),Path.GetFullPath(output),BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("AIRRAIL_BUILD "+report.summary.result+" bytes="+report.summary.totalSize+" errors="+report.summary.totalErrors);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
