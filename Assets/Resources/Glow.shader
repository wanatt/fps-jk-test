Shader "AirRail/Glow" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 p:POSITION;float4 c:COLOR;};
 struct B {float4 p:SV_POSITION;float4 c:COLOR;};
 B vert(A i){B o;o.p=TransformObjectToHClip(i.p.xyz);o.c=i.c;return o;}
 half4 frag(B i):SV_Target{return i.c;}
 ENDHLSL
}
}
}
