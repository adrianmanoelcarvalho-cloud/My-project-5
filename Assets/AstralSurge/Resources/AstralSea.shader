Shader "AstralSurge/Sea"
{
    Properties
    {
        _Deep("Fundo",Color)=(0.01,0.09,0.18,1)
        _Shallow("Crista",Color)=(0.02,0.35,0.45,1)
        _Sky("Horizonte",Color)=(0.45,0.65,0.8,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Deep; float4 _Shallow; float4 _Sky;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            void Wave(float2 p,float2 dir,float freq,float height,float speed,inout float y,inout float2 slope)
            {
                float a=dot(p,dir)*freq+_Time.y*speed;
                y+=sin(a)*height;
                slope+=dir*cos(a)*height*freq;
            }
            float Waves(float2 p,out float2 slope)
            {
                float y=0; slope=0;
                Wave(p,float2(0.9,0.44),0.11,0.45,1.1,y,slope);
                Wave(p,float2(-0.5,0.86),0.19,0.25,1.5,y,slope);
                Wave(p,float2(0.2,-0.98),0.37,0.10,2.3,y,slope);
                return y;
            }
            V vert(float4 pos:POSITION)
            {
                V o;
                float3 w=TransformObjectToWorld(pos.xyz);
                float2 slope;
                w.y+=Waves(w.xz,slope);
                o.pos=TransformWorldToHClip(w);
                o.world=w;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 slope;
                float y=Waves(i.world.xz,slope);
                float2 ripple;
                Waves(i.world.zx*4.3,ripple);
                float3 n=normalize(float3(-slope.x-ripple.x*0.35,1,-slope.y-ripple.y*0.35));
                float3 view=normalize(GetWorldSpaceViewDir(i.world));
                Light sun=GetMainLight();
                float fresnel=pow(1-saturate(dot(n,view)),4);
                float3 color=lerp(_Deep.rgb,_Shallow.rgb,saturate(y*0.8+0.4));
                color=lerp(color,_Sky.rgb,fresnel);
                color+=sun.color*pow(saturate(dot(n,normalize(sun.direction+view))),180)*0.8;
                float haze=smoothstep(150,750,distance(i.world.xz,_WorldSpaceCameraPos.xz));
                return half4(lerp(color,_Sky.rgb,haze),1);
            }
            ENDHLSL
        }
    }
}
