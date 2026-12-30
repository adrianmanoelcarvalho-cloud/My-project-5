Shader "AstralSurge/Flux"
{
    Properties
    {
        _MainTex("Energia",2D)="white"{}
        _Color("Cor",Color)=(0.2,0.85,1,1)
        _Power("Forca",Float)=1
        _Scroll("Rolagem",Vector)=(0,0,0,0)
        _Tiling("Repeticao",Vector)=(1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float4 _Color; float4 _Scroll; float4 _Tiling; float _Power;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i)
            {
                V o;
                o.pos=TransformObjectToHClip(i.pos.xyz);
                o.uv=i.uv*_Tiling.xy+_Scroll.xy*_Time.y;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                return half4(c.rgb*_Color.rgb*_Power,c.a*_Color.a);
            }
            ENDHLSL
        }
    }
}
