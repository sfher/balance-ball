Shader "Balance Ball/Skybox/Ember Dusk"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma target 3.5
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vertex(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }

            float3 Cloud(float3 sky, float2 angles, float2 center, float2 size, float tilt)
            {
                float longitude = frac((angles.x - center.x) / (2.0 * UNITY_PI) + 0.5) - 0.5;
                float2 local = float2(longitude * (2.0 * UNITY_PI), angles.y - center.y) / size;
                local.y -= local.x * tilt;

                // Piecewise linear profiles form the silhouette and the front ridge.
                float x = local.x;
                float top = min(min(2.1 * (x + 1.0), 0.78 + 0.32 * x), 1.56 * (1.0 - x));
                float bottom = max(max(-0.89 * (x + 1.0), -0.51 - 0.19 * x), -1.0 * (1.0 - x));
                float ridge = clamp(-0.02 + 0.12 * x, bottom, top);
                float coverage = step(bottom, local.y) * step(local.y, top);
                float3 light = float3(0.94, 0.33, 0.19);
                float3 litFacet = float3(1.0, 0.46, 0.23);
                float3 shade = float3(0.27, 0.083, 0.16);
                float3 shadedFacet = float3(0.37, 0.12, 0.19);
                float3 topColor = lerp(light, litFacet, step(0.19, x + local.y * 0.93));
                float3 bottomColor = lerp(shade, shadedFacet, step(x, local.y * -0.41));
                return lerp(sky, lerp(bottomColor, topColor, step(ridge, local.y)), coverage);
            }

            float3 Rotate(float3 value, float3 axis, float sine, float cosine)
            {
                return value * cosine + cross(axis, value) * sine + axis * dot(axis, value) * (1.0 - cosine);
            }

            float3 Cyclic(float3 value, int axis)
            {
                return axis == 0 ? value : axis == 1 ? value.yzx : value.zxy;
            }

            void ClipSunFace(float3 origin, float3 direction, float3 normal, float planeDistance,
                inout float enter, inout float exit, inout float3 visibleNormal)
            {
                float alignment = dot(direction, normal);
                float remaining = planeDistance - dot(origin, normal);
                if (alignment < -0.00001)
                {
                    float entry = remaining / alignment;
                    if (entry > enter)
                    {
                        enter = entry;
                        visibleNormal = normal;
                    }
                }
                else if (alignment > 0.00001)
                    exit = min(exit, remaining / alignment);
                else if (remaining < 0.0)
                    exit = -1.0;
            }

            float4 RenderSun(float3 view, float3 sunDirection)
            {
                const float phi = 1.61803398875;
                const float icoVertexLength = sqrt(1.0 + phi * phi);
                const float pentagonDistance = (3.0 * phi + 4.0) / (3.0 * icoVertexLength);
                const float hexagonDistance = (1.0 + phi) / sqrt(3.0);
                float3 spinAxis = normalize(float3(0.27, 0.93, 0.24));
                float sine, cosine;
                // Inverse rotation puts each sky ray and the fixed light in the solid's local frame.
                sincos(-(_Time.y * 0.104719755 + 0.38), sine, cosine);
                float3 origin = Rotate(-40.0 * sunDirection, spinAxis, sine, cosine);
                float3 direction = Rotate(view, spinAxis, sine, cosine);
                float3 light = Rotate(normalize(float3(-0.64, 0.78, -0.58)), spinAxis, sine, cosine);
                float enter = 0.0;
                float exit = 100.0;
                float3 visibleNormal = 0;

                // Cutting the twelve icosahedron vertices at one third of each edge
                // makes regular pentagons. The twenty original triangles become regular hexagons.
                [unroll]
                for (int axis = 0; axis < 3; axis++)
                {
                    [unroll]
                    for (int signs = 0; signs < 4; signs++)
                    {
                        float a = (signs & 1) == 0 ? 1.0 : -1.0;
                        float b = (signs & 2) == 0 ? 1.0 : -1.0;
                        float3 pentagon = Cyclic(float3(0, a, b * phi), axis) / icoVertexLength;
                        float3 hexagon = Cyclic(float3(0, a * phi, b / phi), axis) / sqrt(3.0);
                        ClipSunFace(origin, direction, pentagon, pentagonDistance, enter, exit, visibleNormal);
                        ClipSunFace(origin, direction, hexagon, hexagonDistance, enter, exit, visibleNormal);
                    }
                }
                [unroll]
                for (int octant = 0; octant < 8; octant++)
                {
                    float3 normal = float3((octant & 1) == 0 ? 1.0 : -1.0,
                        (octant & 2) == 0 ? 1.0 : -1.0, (octant & 4) == 0 ? 1.0 : -1.0) / sqrt(3.0);
                    ClipSunFace(origin, direction, normal, hexagonDistance, enter, exit, visibleNormal);
                }

                float brightness = saturate(0.22 + 0.78 * dot(visibleNormal, light));
                float3 color = lerp(float3(0.94, 0.28, 0.022), float3(1.05, 0.9, 0.29), brightness);
                return float4(color, step(enter, exit));
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float3 view = normalize(input.direction);
                float3 sunDirection = normalize(float3(-0.38, 0.07, 1.0));
                float sunDot = saturate(dot(view, sunDirection));
                float2 angles = float2(atan2(view.x, view.z), asin(clamp(view.y, -1.0, 1.0)));
                float3 horizon = lerp(float3(0.38, 0.12, 0.18), float3(0.98, 0.39, 0.15), pow(sunDot, 6.0));
                float3 sky = lerp(horizon, float3(0.20, 0.10, 0.19), smoothstep(-0.04, 0.53, view.y));
                sky = lerp(sky, float3(0.18, 0.082, 0.15), smoothstep(-0.06, 0.72, -view.y));

                sky = Cloud(sky, angles, float2(-0.57, 0.182), float2(0.26, 0.066), 0.03);
                sky = Cloud(sky, angles, float2(-0.08, 0.142), float2(0.22, 0.060), 0.13);
                sky = Cloud(sky, angles, float2(0.43, 0.19), float2(0.25, 0.070), -0.07);
                sky = Cloud(sky, angles, float2(-0.45, -0.02), float2(0.24, 0.045), -0.16);
                sky = Cloud(sky, angles, float2(0.27, 0.085), float2(0.13, 0.036), 0.17);
                sky = Cloud(sky, angles, float2(0.61, 0.008), float2(0.23, 0.053), -0.12);
                sky = Cloud(sky, angles, float2(-1.43, 0.17), float2(0.30, 0.083), 0.14);
                sky = Cloud(sky, angles, float2(1.13, 0.28), float2(0.32, 0.090), 0.21);
                sky = Cloud(sky, angles, float2(2.04, 0.12), float2(0.22, 0.062), -0.16);
                sky = Cloud(sky, angles, float2(2.89, 0.33), float2(0.38, 0.103), -0.12);
                sky = Cloud(sky, angles, float2(-2.53, 0.22), float2(0.28, 0.064), -0.19);

                // All geometry is evaluated from direction alone, independent of camera position.
                [branch]
                if (sunDot > 0.9985)
                {
                    float4 sun = RenderSun(view, sunDirection);
                    sky = lerp(sky, sun.rgb, sun.a);
                }
                return float4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
