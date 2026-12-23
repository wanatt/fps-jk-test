Shader "CampusArt/Qiuzhen Ripples" {
 Properties {
  _CampusEnv("Sky fallback",Cube)=""{}
  _Tint("Transmission",Color)=(.55,.72,.8,.36)
  _Grain("Normal",2D)="bump"{}
  _Surface("Surface",2D)="white"{}
  _IsLake("Lake",Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
   TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
   TEXTURE2D(_CampusLake); SAMPLER(sampler_CampusLake);
   TEXTURECUBE(_CampusEnv); SAMPLER(sampler_CampusEnv);
   TEXTURECUBE(_CampusPorch);SAMPLER(sampler_CampusPorch);
   TEXTURECUBE(_CampusRoof);SAMPLER(sampler_CampusRoof);
   float4x4 _CampusLakeVP;
   float _CampusProbeReady; float _CampusMirrorReady;
   CBUFFER_START(UnityPerMaterial)
    float4 _Tint;
    float _IsLake;
   CBUFFER_END
   struct V { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
   struct O { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
   O Vert(V i) {
    O o;o.w=TransformObjectToWorld(i.p.xyz);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;return o;
   }
   float hash(float2 v) {v=frac(v*float2(.1031,.11369));v+=dot(v,v.yx+19.19);return frac((v.x+v.y)*v.x);}
   float noise(float2 v) {float2 p=floor(v),f=frac(v); f=f*f*(3-2*f);
    return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);}
   half4 Frag(O i):SV_Target {
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=normalize(i.n);
    if(_IsLake>.5){
      if(_CampusMirrorReady<.5)return half4(lerp(float3(.04,.12,.13),SAMPLE_TEXTURECUBE_LOD(_CampusEnv,sampler_CampusEnv,reflect(-v,n),2).rgb,.39),1);
      float4 a=mul(_CampusLakeVP,float4(i.w,1));float2 uv=(a.xy/a.w)*.5+.5;
      float2 p=i.w.xz;
      float t=_Time.y*.53;
      float2 hi=UnpackNormal(SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p/17.0+float2(.009,.005)*_Time.y)).xy;
      float2 low=UnpackNormal(SAMPLE_TEXTURE2D(_Surface,sampler_Surface,p/5.7+float2(-.014,.006)*_Time.y)).xy;
      float2 ripple=hi*.64+low*.29;
      float3 wn=normalize(float3(ripple.x*.24,1,ripple.y*.29));
      uv+=ripple*float2(.017,.029)*(.64+v.y*.3);
      float3 refl=SAMPLE_TEXTURE2D(_CampusLake,sampler_CampusLake,saturate(uv)).rgb;
      float fres=pow(1-saturate(dot(v,wn)),3.7);
      float3 col=lerp(float3(.022,.113,.118),min(refl,float3(1.3,1.42,1.65)),.23+.58*fres);
      float3 R=reflect(-v,wn);
      float spec=pow(saturate(dot(R,normalize(float3(.79,.545,-.616)))),650);
      return half4(col+float3(1,.78,.44)*spec*1.9+hi.y*.018,1);
    }
    float2 d=UnpackNormal(SAMPLE_TEXTURE2D(_Grain,sampler_Grain,i.uv)).xy;
    float rough=1-SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv).a;
    n=normalize(n+float3(d.x,d.y,d.x)*.25);
    float f=pow(1-abs(dot(v,n)),4);
    float3 dir=reflect(-v,n);
    float3 env=SAMPLE_TEXTURECUBE_LOD(_CampusEnv,sampler_CampusEnv,dir,rough*7+.28).rgb;
    float3 porch=SAMPLE_TEXTURECUBE_LOD(_CampusPorch,sampler_CampusPorch,dir,rough*5).rgb;
    float3 lake=SAMPLE_TEXTURECUBE_LOD(_CampusRoof,sampler_CampusRoof,dir,rough*5).rgb;
    float local=saturate((29-length(i.w.xz))*.19)*saturate((11-i.w.y)*.42);
    float3 r=lerp(env*.81,lerp(lake,porch,local),_CampusProbeReady*lerp(.42,.69,local));
    float3 tint=_Tint.rgb;
    float3 c=lerp(tint*.44,r*(.5+tint*.66),.64+.33*f);
    return half4(c,saturate(_Tint.a+f*.44));
   }
   ENDHLSL
  }
 }
}


