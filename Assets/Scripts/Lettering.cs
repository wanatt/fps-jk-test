using UnityEngine;
public class Lettering:MonoBehaviour{
    Font face;
    Material ink;
    public void Init(Font f,Material m){face=f;ink=m;Font.textureRebuilt+=Rebind;}
    void Rebind(Font f){if(f==face&&ink)ink.mainTexture=f.material.mainTexture;}
    void OnDestroy(){Font.textureRebuilt-=Rebind;if(ink)Destroy(ink);}
}
