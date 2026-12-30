Shader "AstralSurge/KaelFlux"
{
 Properties { _MainTex("Frames",2D)="black"{} _Frame("Frame",Float)=0 _Power("Strength",Float)=1 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
  Pass {
   Blend One One
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float _Frame, _Power;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float wind:TEXCOORD1;};
   V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
     V o;
     o.uv=uv;
     o.wind=p.z;
     float3 center=TransformObjectToWorld(float3(0,0,0));
     float3 right=UNITY_MATRIX_V[0].xyz;
     float3 up=UNITY_MATRIX_V[1].xyz;
     float2 size=lerp(float2(2.42,2.96),float2(3.56,2.06),p.z);
     float3 anchor=center+float3(0,lerp(.34,.04,p.z),0);
     float3 world=anchor+(right*p.x*size.x+up*p.y*size.y);
     o.pos=TransformWorldToHClip(world);
     // Shift only depth so the rear flame clears the body without parallax.
     float4 depth=TransformWorldToHClip(world+UNITY_MATRIX_V[2].xyz*lerp(-.45,.44,p.z));
     o.pos.z=depth.z/max(depth.w,.001)*o.pos.w;
     return o;
   }
   half3 sampleFrame(float frame,float wind,float2 uv){
     float2 cell=float2(fmod(frame,16),floor(frame/16));
     float2 dims=float2(256,lerp(256,144,wind));
     float2 px=cell*dims+float2(0,wind*2560)+.5+float2(uv.x,1-uv.y)*(dims-1);
     half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(px.x,4096-px.y)/4096);
     half3 blue=c.rgb*half3(.50,.94,1.28)+half3(.015,.105,.16);
     return lerp(blue,half3(.74,1.35,1.85),wind)*c.a;
   }
   half4 frag(V i):SV_Target {
     float endFrame=lerp(150,158,i.wind);
     float startFrame=lerp(30,0,i.wind);
     float frame=_Frame>=endFrame ? startFrame+fmod(_Frame-startFrame,endFrame-startFrame):_Frame;
     float a=floor(frame), b=a+1;
     half3 col=lerp(sampleFrame(a,i.wind,i.uv),sampleFrame(b>=endFrame?startFrame:b,i.wind,i.uv),frac(frame));
     float edge=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));
     return half4(col*_Power*smoothstep(0,.055,edge),0);
   }
   ENDHLSL
  }
 }
}
