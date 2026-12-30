Shader "AstralSurge/Aura"
{
    Properties { _Color("Cor",Color)=(0.2,0.8,1,1) _Flame("Chama",Float)=1 _Power("Força",Float)=1 }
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
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Flame; float _Power;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float3 normal:TEXCOORD1; float3 view:TEXCOORD2; };
            V vert(A i)
            {
                V o;
                float3 p=i.pos.xyz;
                if(_Flame>0.5)
                {
                    // línguas de fogo que sobem pela casca
                    float a=i.uv.x*6.28318;
                    float wave=sin(a*7+i.uv.y*9-_Time.y*14)*0.6+sin(a*4-i.uv.y*15-_Time.y*21)*0.4;
                    p.xz*=1+wave*0.28*i.uv.y;
                    p.y+=max(0,wave)*0.75*i.uv.y*i.uv.y*_Power;
                }
                VertexPositionInputs v=GetVertexPositionInputs(p);
                o.pos=v.positionCS; o.uv=i.uv; o.color=i.color;
                o.normal=TransformObjectToWorldNormal(i.normal);
                o.view=GetWorldSpaceViewDir(v.positionWS);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float alpha;
                if(_Flame>0.5)
                {
                    float rim=1-abs(dot(normalize(i.normal),normalize(i.view)));
                    float streak=0.65+0.35*sin(i.uv.x*75+sin(i.uv.y*11-_Time.y*18)*3);
                    alpha=(0.06+pow(saturate(rim),1.6))*streak*smoothstep(0,0.15,i.uv.y)*(1-smoothstep(0.55,1,i.uv.y));
                }
                else alpha=saturate(1-length(i.uv-0.5)*2);
                return half4(_Color.rgb*i.color.rgb*2.2,saturate(alpha*_Power*i.color.a));
            }
            ENDHLSL
        }
    }
}
