Shader "CampusArt/Afternoon" {
Properties{_Sun("Solar",2D)="white"{} _Cloud("Overcast",2D)="white"{}}
SubShader{ Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass{
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Sun);SAMPLER(sampler_Sun); TEXTURE2D(_Cloud);SAMPLER(sampler_Cloud);
 struct V{float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
 V vert(float3 v:POSITION){V o;o.pos=TransformObjectToHClip(v);o.ray=v;return o;}
 half4 frag(V i):SV_TARGET{
 float3 r=normalize(i.ray);float2 uv=float2(.5-atan2(r.z,r.x)*.15915494,.5+asin(r.y)*.31830989);
 float3 a=SAMPLE_TEXTURE2D(_Sun,sampler_Sun,uv).rgb;
 float3 b=SAMPLE_TEXTURE2D(_Cloud,sampler_Cloud,uv+float2(.18,0)).rgb;
 float3 c=lerp(min(a,4.1)*float3(1.08,1.0,.965),min(b,2.2),.63);
 c=lerp(float3(.615,.698,.751),c,smoothstep(-.14,.145,r.y));
 return half4(c*.895,1);}
 ENDHLSL
}}}
