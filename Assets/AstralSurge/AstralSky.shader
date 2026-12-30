Shader "AstralSurge/Ceu azul"
{
    Properties
    {
        _Zenith("Azul",Color)=(.095,.43,.86,1)
        _Horizon("Horizonte",Color)=(.79,.91,1,1)
        _Cover("Cobertura",Range(0,1))=.51
        _Wind("Vento",Range(0,.1))=.016
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Zenith, _Horizon;
            float _Cover, _Wind;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            V vert(float3 p:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.ray=p;
                return o;
            }
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float4 frag(V i):SV_Target
            {
                float3 d=normalize(i.ray);
                float h=saturate(d.y);
                float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,1-pow(1-h,3.6));
                float sun=saturate(dot(d,normalize(float3(.54,.47,.69))));
                sky+=float3(1,.88,.62)*(.21*pow(sun,19)+.55*pow(sun,360)+1.4*smoothstep(.99978,.99987,sun));
                if(h>.012){
                    float2 p=3.1*d.xz/(h+.19)+float2(16.4,7.8)+_Time.y*_Wind*float2(1,.32);
                    float n=0,amp=.52;
                    [unroll] for(int k=0;k<5;k++){
                        n+=noise(p)*amp;
                        p=mul(float2x2(1.66,-1.23,1.23,1.66),p)+4.31;
                        amp*=.5;
                    }
                    float density=n+_Cover-1;
                    float mask=smoothstep(-.032,.075,density)*smoothstep(.012,.16,h);
                    float3 cloud=lerp(float3(1,.987,.96),float3(.58,.727,.9),smoothstep(.035,.31,density));
                    sky=lerp(sky,cloud,mask*.96);
                }
                return float4(sky,1);
            }
            ENDHLSL
        }
    }
}
