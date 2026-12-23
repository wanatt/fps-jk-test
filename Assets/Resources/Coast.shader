Shader "AirRail/Coast" {
Properties { _BaseColor("Base",Color)=(1,1,1,1) }
SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="UniversalForwardOnly" }
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_LakeReflection); SAMPLER(sampler_LakeReflection);
 float4x4 _ReflectedVP;
 float _LakeBlend;
 float _AirAfternoon;
 float4 _AirTint;
 TEXTURE2D(_AirWaterA); SAMPLER(sampler_AirWaterA);
 TEXTURE2D(_AirWaterB); SAMPLER(sampler_AirWaterB);
 TEXTURE2D(_AirGlass); SAMPLER(sampler_AirGlass);
 TEXTURECUBE(_AirSky); SAMPLER(sampler_AirSky);
 TEXTURECUBE(_AirPorch); SAMPLER(sampler_AirPorch);
 struct Attr {float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 t:TEXCOORD0;float2 uv:TEXCOORD1;};
 struct Vary {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 t:TEXCOORD2;float2 uv:TEXCOORD3;};
 Vary vert(Attr i){
 Vary o;o.uv=i.uv;o.w=TransformObjectToWorld(i.p.xyz);if(i.t.x>9.5)o.w.y*=.78+.22*sin(_Time.y*2+o.w.x*.42);o.p=TransformWorldToHClip(o.w);
 o.n=TransformObjectToWorldNormal(i.n);o.c=i.c;o.t=i.t; return o;
 }
 float hash12(float2 p){float3 p3=frac(float3(p.xyx)*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
 float noise(float2 p) {
 float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash12(i),hash12(i+float2(1,0)),f.x),lerp(hash12(i+float2(0,1)),hash12(i+1),f.x),f.y);
 }
 half4 frag(Vary i):SV_Target {
 float3 w=i.w, eye=GetCameraPositionWS()-w;float d=length(eye);float3 v=eye/d;float3 n=normalize(i.n);
 n*=dot(n,v)<0?-1:1;
 float3 c=i.c.rgb; c*=c;
 float2 p=w.xz;
 float type=i.t.x;
 Light sun=GetMainLight(TransformWorldToShadowCoord(w));
 float ndl=saturate(dot(n,sun.direction));
 float sh=lerp(1,sun.shadowAttenuation,1-smoothstep(86,121,d));
 float3 diff=float3(.30,.37,.47)*(.8+.29*n.y)+float3(1.13,1.01,.84)*ndl*sh;
 if(_AirAfternoon>.5){
  float3 ambient=lerp(float3(.242,.249,.258),float3(.449,.543,.684),saturate(n.y*.6+.37));
  float bounce=saturate(dot(n,normalize(float3(-.61,.37,.79))));
  diff=ambient+float3(.104,.138,.185)*bounce+sun.color*(ndl*sh*.374);
 }
 float3 lit=c*diff;
 if(type>.5 && type<1.5) { // ceramic tile plaza
  float2 g=abs(frac(p/2)-.5);
  float seam=smoothstep(.482,.498,max(g.x,g.y))*(1-smoothstep(19,58,d));
  lit*=1-.23*seam-.075*hash12(floor(p/2))-.06*noise(p*70);
  lit+=.085*pow(saturate(dot(reflect(-v,n),sun.direction)),18)*sh;
 }
 if(type>1.5 && type<2.5) { // lake
  float t=_Time.y;
  float a=noise(p*float2(.45,2.5)+t*.25)+noise(p*float2(.13,1.2)-t*.17);
  float f=pow(1-saturate(v.y),4);
  lit=lerp(float3(.031,.23,.24),float3(.23,.54,.67),saturate(f*.72+.29*a));
  lit+=float3(.7,.91,1)*smoothstep(1.63,1.89,a)*.68;
  float4 pr=mul(_ReflectedVP,float4(w,1));
  float2 uv=pr.xy/max(.001,pr.w)*.5+.5;
  uv+=float2((noise(p*.81+t*.2)-.5)*.008,(a-1)*.027);
  float3 refCol=SAMPLE_TEXTURE2D(_LakeReflection,sampler_LakeReflection,saturate(uv)).rgb;
  lit=lerp(lit*.72,refCol*float3(.75,.94,.97),lerp(.33,.76,f)*_LakeBlend);
  lit+=pow(saturate(a*.585),18)*.16;
  if(_AirAfternoon>.5){
   float2 hi=UnpackNormal(SAMPLE_TEXTURE2D(_AirWaterA,sampler_AirWaterA,p/17+float2(.009,.005)*t)).xy;
   float2 lo=UnpackNormal(SAMPLE_TEXTURE2D(_AirWaterB,sampler_AirWaterB,p/5.7+float2(-.014,.006)*t)).xy;
   float2 ripple=hi*.64+lo*.29;
   float3 wn=normalize(float3(ripple.x*.24,1,ripple.y*.29));
   float2 reflected=pr.xy/max(.001,pr.w)*.5+.5+ripple*float2(.016,.029)*(.64+v.y*.3);
   float3 mirrored=SAMPLE_TEXTURE2D(_LakeReflection,sampler_LakeReflection,saturate(reflected)).rgb;
   float fres=pow(1-saturate(dot(v,wn)),3.7);
   float glint=pow(saturate(dot(reflect(-v,wn),sun.direction)),580);
   lit=lerp(float3(.028,.12,.129),mirrored,(.26+.57*fres)*_LakeBlend)+float3(.96,.79,.51)*glint*sh+hi.y*.014;
  }
  lit*=.85+.15*sh;
 }
 if(type>2.5 && type<3.5){ // glazing
  lit=lerp(c*.6,float3(.25,.53,.68),saturate(.18-v.y+.13*sin(w.y*.3)));
  float3 rv=reflect(-v,n);
  float2 pane=float2(dot(w.xz,float2(n.z,-n.x)),w.y);
  float stripe=hash12(floor(pane/float2(1.6,3.7)));
  float clouds=noise(rv.xz*5+rv.y*7)+.4*noise(rv.xz*15+rv.y*13);
  float horizon=smoothstep(-.03,.17,rv.y+noise(rv.xz*13)*.09);
  lit=lit*(.61+.32*stripe)*(.65+.35*sh);
  lit+=horizon*float3(.18,.23,.25)*smoothstep(.64,1.25,clouds);
  lit+=.14*pow(1-saturate(dot(n,v)),3);
  if(_AirAfternoon>.5){
   float2 grain=UnpackNormal(SAMPLE_TEXTURE2D(_AirGlass,sampler_AirGlass,pane*.28)).xy;
   float3 ray=reflect(-v,normalize(n+float3(grain.x,grain.y,grain.x)*.14));
   float3 env=SAMPLE_TEXTURECUBE_LOD(_AirSky,sampler_AirSky,ray,2.2).rgb;
   float nearDoor=saturate(1-distance(w,float3(129,2,414))/15);
   float3 porch=SAMPLE_TEXTURECUBE_LOD(_AirPorch,sampler_AirPorch,ray,1.5).rgb;
   float3 refl=lerp(env,porch,nearDoor*.84);
   float3 tint=lerp(c,_AirTint.rgb,.21);
   lit=lerp(tint*.46,min(refl,1.4)*(.44+.52*tint),.49+.35*pow(1-saturate(dot(n,v)),4));
   lit*=(.7+.24*stripe)*(.77+.23*sh);
  }
 }
 if(type>3.5 && type<4.5)lit=c*2.1;
 if(type>4.5 && type<5.5)lit*=.84+.29*noise(p*.3)+.05*noise(p*4);
 if(type>5.5 && type<6.5){ // painted metal
  float rim=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));
  lit*=.75+.25*smoothstep(0,.048,rim);
  lit+=float3(.016,.023,.034)*saturate(reflect(-v,n).y)+.09*pow(1-saturate(dot(n,v)),3)+.3*pow(saturate(dot(reflect(-v,n),sun.direction)),32);
 }
 float fog=1-exp(-max(0,d-30)*lerp(.00127,.00032,saturate(GetCameraPositionWS().y/150)));
 if(_AirAfternoon>.5) fog*=.64;
 lit=lerp(lit,float3(.61,.775,.88),fog);
 if(type>7.5 && type<8.5){
    float2 uv=float2(abs(n.x)>.6?w.z:w.x,w.y)/.94;
    float2 g=abs(frac(uv)-.5);
    float seam=smoothstep(.474,.499,max(g.x,g.y))*(1-smoothstep(12,68,d));
    lit*=1-seam*.3-hash12(floor(uv))*.04;
    lit*=.81+.19*smoothstep(0,2.4,w.y);
 }
 if(type>8.5 && type<9.5){
    float2 a=i.uv*2-1;
    float2 seed=i.uv*5.9+floor(w.xz*.2)*.37+w.xz*.27;
    float broad=noise(seed*2.91);
    float fine=noise(seed*12.3);
    float fleck=noise(seed*31);
    float cut=.89-dot(a,a)+.78*(broad-.5)+.61*(fine-.5)+.61*(fleck-.5);
    clip(cut-.19);
    float trans=saturate(a.y*.3+.57+.29*dot(a,float2(.8,.65)));
    lit=c*lerp(float3(.23,.26,.31),float3(1.35,1.18,.78),trans)*(.52+.53*broad+.58*fine+.3*fleck)*(.63+.37*sh);
    lit+=float3(.036,.047,.014)*smoothstep(.55,1,fine)*trans;
    lit=lerp(lit,float3(.61,.775,.88),fog);
 }
 if(type>9.5){
    float2 st=i.uv;
    float spray=hash12(floor(st*float2(6,120)-float2(0,_Time.y*45)));
    clip(.53+spray-st.y*.65-abs(st.x-.5)*1.5);
    lit=lerp(lit,float3(.9,1,1),spray*.45);
 }
 if(type>6.5 && type<7.5){
  float3 dir=-v;
  float2 q=dir.xz/max(dir.y+.08,.025)*1.1+_Time.y*.002;
  float clouds=noise(q*1.7)+.42*noise(q*5)+.22*noise(q*12)+.14*noise(q*26)+.06*noise(q*62);
  lit=lerp(float3(.68,.82,.92),float3(.032,.29,.59),pow(saturate(dir.y*1.35),.7));
  lit=lerp(lit,float3(1,.96,.91),smoothstep(1.04,1.49,clouds)*smoothstep(.02,.27,dir.y));
  lit+=float3(1,.81,.46)*pow(saturate(dot(dir,sun.direction)),44)*.65;
 }
 #if defined(_SCREEN_SPACE_OCCLUSION)
 if(_AirAfternoon>.5 && (type<1.5 || (type>2.5&&type<3.5) || (type>4.5&&type<5.5) || (type>7.5&&type<8.5))){
  float ao=SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(i.p));
  lit*=lerp(.48,1.0,ao);
 }
 #endif
 return half4(lit,1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
 }
}
