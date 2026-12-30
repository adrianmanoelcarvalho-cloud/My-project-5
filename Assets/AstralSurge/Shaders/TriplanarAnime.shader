Shader "Custom/TriplanarAnime"
{
    Properties
    {
        _MainTex ("Base Map", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _GlossMap ("Gloss Map", 2D) = "white" {}
        _MetallicMap ("Metallic Map", 2D) = "white" {}
        _EmissionColor ("Emission Color", Color) = (0.2, 0.2, 0.2, 1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _TriplanarScale ("Triplanar Scale", Float) = 8.0
        _Softness ("Softness", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
        LOD 200

        CGPROGRAM
        #pragma surface surf AnimeLit fullforwardshadows
        #pragma target 3.5

        struct Input
        {
            float2 uv_MainTex;
        };

        sampler2D _MainTex;
        sampler2D _NormalMap;
        sampler2D _GlossMap;
        sampler2D _MetallicMap;
        sampler2D _EmissionMap;
        float _TriplanarScale;
        float _Softness;
        fixed3 _EmissionColor;

        // Triplanar mapping functions
        float3 SampleTriplanar(sampler2D tex, float3 worldNormal, float scale)
        {
            // Project along world axes and blend
            float2 uvX = TRANSFORM_TEX(atan(worldNormal.z, worldNormal.y), _MainTex);
            float2 uvY = TRANSFORM_TEX(-worldNormal.x, worldNormal.z, _MainTex);
            float2 uvZ = TRANSFORM_TEX(worldNormal.x, -worldNormal.y, _MainTex);
            
            float4 cX = tex2D(tex, uvX * scale);
            float4 cY = tex2D(tex, uvY * scale);
            float4 cZ = tex2D(tex, uvZ * scale);
            
            // Blend based on normal direction
            float nX = abs(worldNormal.x);
            float nY = abs(worldNormal.y);
            float nZ = abs(worldNormal.z);
            float total = nX + nY + nZ;
            float wX = nX / total;
            float wY = nY / total;
            float wZ = nZ / total;
            
            return (cX.rgb * wX + cY.rgb * wY + cZ.rgb * wZ) / total;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 worldNormal = normalize(Vtangent.w * _WorldSpaceObj.float3x3);
            
            // Sample base color with triplanar mapping
            float3 baseCol = SampleTriplanar(_MainTex, worldNormal, _TriplanarScale);
            
            // Sample normal with triplanar mapping
            float3 normalMap = SampleTriplanar(_NormalMap, worldNormal, _TriplanarScale);
            
            // Sample gloss with triplanar mapping
            float gloss = SampleTriplanar(_GlossMap, worldNormal, _TriplanarScale).r;
            
            // Sample metallic with triplanar mapping
            float metallic = SampleTriplanar(_MetallicMap, worldNormal, _TriplanarScale).r;
            
            // Emission
            float3 emission = _EmissionColor.rgb;
            emission += SampleTriplanar(_EmissionMap, worldNormal, _TriplanarScale) * 0.5;
            
            o.Albedo = baseCol;
            o.Normal = normalMap;
            o.Gloss = gloss;
            o.Metallic = metallic;
            o.Emission = emission;
        }
        ENDCG
    }
    FallBack "UniversalForward"
}