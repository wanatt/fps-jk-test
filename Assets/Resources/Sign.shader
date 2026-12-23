Shader "AirRail/Sign" {
 Properties {_MainTex("Font",2D)="white"{}}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct A {float4 p:POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
 struct B {float4 p:SV_POSITION;float4 c:COLOR;float2 uv:TEXCOORD0;};
 B vert(A i){B o;o.p=TransformObjectToHClip(i.p.xyz);o.c=i.c;o.uv=i.uv;return o;}
 half4 frag(B i):SV_Target{return half4(i.c.rgb*i.c.rgb,i.c.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);}
 ENDHLSL
 }
 }
}
