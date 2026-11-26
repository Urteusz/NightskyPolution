Shader "NightSkySimulation/ObserverSky"
{
    Properties
    {
        _SkyField ("Directional CIE XYZ", 2D) = "black" {}
        _SkyFieldScale ("Sky field scale", Float) = 1
        _Stars ("Star field", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SkyField);
            SAMPLER(sampler_SkyField);
            TEXTURE2D(_Stars);
            SAMPLER(sampler_Stars);
            CBUFFER_START(UnityPerMaterial)
                float4 _SkyField_TexelSize;
                float _SkyFieldScale;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.direction = positionOS;
                return output;
            }

            float3 DisplaySky(float3 xyz)
            {
                const float3x3 xyzToRgb = float3x3(
                     3.2406255, -1.5372080, -0.4986286,
                    -0.9689307,  1.8757561,  0.0415175,
                     0.0557101, -0.2040211,  1.0569959);
                float3 rgb = mul(xyzToRgb, xyz);
                float y = xyz.y;
                float lowest = min(rgb.r, min(rgb.g, rgb.b));
                // Przesunięcie ku neutralnemu RGB zachowuje Y przy ujemnym kanale.
                rgb = lerp(y.xxx, rgb, y / (y - min(lowest, 0.0)));

                // Y = 1 (ciemne niebo) odpowiada 0.004 liniowej bieli ekranu.
                float logY = log2(1.0 + y);
                float displayY = logY / (249.0 + logY);
                return max(rgb * (displayY / y), 0.0);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float azimuth = dot(direction.xz, direction.xz) > 1e-12 ? atan2(direction.x, direction.z) : 0.0;
                float turn = azimuth / 6.28318530718;
                float elevation = asin(clamp(direction.y, -1.0, 1.0));
                float v = saturate(elevation / 1.57079632679);
                float2 texel = _SkyField_TexelSize.xy;
                float2 uv = float2(turn + 0.5 * texel.x, v * (1.0 - texel.y) + 0.5 * texel.y);
                float3 pollution = SAMPLE_TEXTURE2D(_SkyField, sampler_SkyField, uv).rgb * _SkyFieldScale;
                float3 naturalSky = float3(0.9717, 1.0, 1.9448);
                float3 sky = DisplaySky(naturalSky + pollution);
                float star = SAMPLE_TEXTURE2D(_Stars, sampler_Stars, float2(turn, v)).r;
                float starVisibility = exp(-0.12 * pollution.y) * smoothstep(0.0, 0.095, elevation);
                sky += float3(0.72, 0.82, 1.0) * star * starVisibility * 0.38;

                // Sylwetki terenu w stałym azymucie dają punkt odniesienia dla wysokości łuny.
                float ridge = 0.012 + 0.009 * sin(3.0 * azimuth + 1.3)
                    + 0.007 * sin(7.0 * azimuth - 0.8) + 0.003 * sin(13.0 * azimuth + 2.4);
                float foreground = -0.021 + 0.009 * sin(5.0 * azimuth) + 0.004 * sin(19.0 * azimuth);
                float edgeWidth = max(fwidth(elevation), 0.0003);
                float distant = smoothstep(-edgeWidth, edgeWidth, elevation - ridge);
                float nearGround = smoothstep(-edgeWidth, edgeWidth, elevation - foreground);
                float3 ridgeColor = float3(0.0013, 0.0022, 0.0036);
                float3 groundColor = float3(0.00045, 0.00065, 0.00115);
                return float4(lerp(groundColor, lerp(ridgeColor, sky, distant), nearGround), 1.0);
            }
            ENDHLSL
        }
    }
}
