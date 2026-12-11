Shader "Balance Ball/Anfield Dusk"
{
    Properties
    {
        _Zenith("Zenith", Color) = (0.085, 0.105, 0.24, 1)
        _Twilight("Twilight", Color) = (0.38, 0.25, 0.47, 1)
        _Horizon("Horizon", Color) = (0.70, 0.32, 0.38, 1)
        _Sunset("Sunset", Color) = (1, 0.58, 0.38, 1)
        _Night("Below the Horizon", Color) = (0.055, 0.044, 0.085, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _Zenith, _Twilight, _Horizon, _Sunset, _Night;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float Cloud(float2 uv, float2 center, float2 size)
            {
                float2 offset = abs(uv - center) / size;
                return 1 - smoothstep(0.97, 1.0, max(offset.y, offset.x * 0.72 + offset.y * 0.78));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                float elevation = dir.y;
                float west = saturate(dot(normalize(dir.xz + 0.001), normalize(float2(-0.77, 0.64))) * 0.5 + 0.5);
                float3 horizon = lerp(_Horizon.rgb, _Sunset.rgb, pow(west, 3));
                float3 sky = lerp(horizon, _Twilight.rgb, smoothstep(0, 0.32, elevation));
                sky = lerp(sky, _Zenith.rgb, smoothstep(0.11, 0.82, elevation));

                float longitude = atan2(dir.z, dir.x) / (2 * UNITY_PI) + 0.5;
                float2 belt = float2(frac(longitude * 3 + 0.18), elevation);
                float slant = (belt.x - 0.5) * 0.09;
                float2 cloud = float2(belt.x, belt.y + slant);
                float glow = max(Cloud(cloud, float2(0.24, 0.165), float2(0.23, 0.027)),
                                 Cloud(cloud, float2(0.74, 0.26), float2(0.22, 0.035)));
                glow = max(glow, Cloud(cloud, float2(0.66, 0.25), float2(0.19, 0.022)));
                float middle = max(Cloud(cloud, float2(0.26, 0.180), float2(0.21, 0.022)),
                                   Cloud(cloud, float2(0.76, 0.281), float2(0.20, 0.034)));
                middle = max(middle, Cloud(cloud, float2(0.72, 0.287), float2(0.12, 0.046)));
                float high = max(Cloud(cloud, float2(0.32, 0.45), float2(0.16, 0.025)),
                                 Cloud(cloud, float2(0.69, 0.402), float2(0.20, 0.031)));
                sky = lerp(sky, lerp(_Horizon.rgb, _Sunset.rgb, west * 0.85), glow * 0.46);
                sky = lerp(sky, lerp(_Zenith.rgb, _Twilight.rgb, 0.78), max(middle * 0.61, high * 0.51));

                float roofline = -0.03 + step(0.76, frac(longitude * 59)) * 0.007
                                       + step(0.67, frac(longitude * 97)) * 0.008;
                float3 ground = lerp(_Zenith.rgb * 0.39, _Night.rgb, smoothstep(0, 0.35, -elevation));
                float skyline = smoothstep(roofline - 0.006, roofline + 0.001, elevation);
                float3 horizonHaze = lerp(ground, horizon * 0.38, smoothstep(-0.12, 0.01, elevation));
                return float4(lerp(horizonHaze, sky, skyline), 1);
            }
            ENDCG
        }
    }
}
