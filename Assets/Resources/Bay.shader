Shader "Mare/Bay"
{
    Properties
    {
        _Boat ("Boat XZ, clock, wake", Vector) = (35, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Baia"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Boat;
            CBUFFER_END

            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings vert(float4 v : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.xyz);
                o.clipPos = TransformWorldToHClip(o.world);
                return o;
            }

            float quay(float2 p, float2 center, float2 extent)
            {
                float2 d = abs(p - center) - extent;
                return length(max(d, 0)) + min(max(d.x,d.y), 0);
            }

            float noiseKey(float2 p)
            {
                float3 u = frac(p.xyx * float3(.1031,.1030,.0973));
                u += dot(u, u.yzx + 33.33);
                return frac((u.x+u.y)*u.z);
            }

            // Broken strokes of light. Each row has its own offset and speed.
            float glint(float2 p, float time)
            {
                float row = floor(p.y);
                p.x += noiseKey(float2(row, 5.4)) * 17.0;
                float hash = noiseKey(floor(p));
                float pulse = .5 + .5*sin(time * (1.8 + hash) + hash * 41.0);
                float2 q = frac(p) - float2(.5 + .08*sin(time + hash*31), .28 + .4*hash);
                float dashShape = abs(q.x) * 2.7 + abs(q.y) * 8.5;
                float gleam = 1 - smoothstep(.11 + .66*pulse, .22 + .66*pulse, dashShape);
                float star = 1 - smoothstep(.15, .26, abs(q.y) + 23*abs(q.x));
                return max(gleam, star * smoothstep(.84,.96,hash*pulse)) * pulse * pulse;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float t = _Boat.z;
                float2 h = p - _Boat.xy;
                float dist = min(quay(p, float2(-10.5, 11.5), float2(37.5,16.15)),
                                 quay(p, float2(29.5, 0), float2(2.5,4.52)));
                float ripple = sin(p.x * 2.28 + p.y * 3.1 + t * 1.9) + .67*sin(p.y * 5.7 - t + p.x * .79);
                float chop = sin(p.y * 12.6 + ripple + t * 2.2);
                float2 wave = p + float2(.08*chop, .08*ripple + .15*sin(p.x*.81-t*.54));
                float field = sin(dot(wave,float2(.63, 2.2)) + t*.7) + .58*sin(wave.y*5.1 + wave.x*1.18 - t);
                float coast = smoothstep(.0, 12.0, dist + .6*field);
                half3 c = lerp(half3(.079,.58,.50), half3(.016,.305,.416), coast);
                c = lerp(c, half3(.082,.51,.56), smoothstep(5.0, 26.0, p.y));
                c *= .94 + .105*smoothstep(-.1, .05, field) + .075*smoothstep(1.,1.15,field);
                c += half3(.013,.034,.026) * smoothstep(1.05,1.28,field + .4*chop);
                float channel = abs(p.x - 38.0 - .35*p.y + .72*ripple + .34*field);
                float sun = 1 - smoothstep(.6, 4.2, channel);
                c = lerp(c, half3(.89,.72,.39), sun * (.095 + .075*chop));

                float s = h.x + .22*ripple + .14*chop;
                float hull = length(float2(h.x*.37, h.y - .04*ripple));
                float mirror = saturate(1 - abs(s)*.40 + h.y*.126) * smoothstep(.5,1.5,-h.y);
                c = lerp(c, half3(.97,.85,.60), mirror * (.19 + .16*chop));
                c *= 1 - .28*(1-smoothstep(1.,1.32,hull));
                c *= 1 - .21*(1-smoothstep(.0, .54, dist));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.world));
                c *= lerp(half3(.54,.70,.81),half3(1,1,1),mainLight.shadowAttenuation);

                float foamDist = dist - .09*ripple - .033*chop;
                float foam = 1 - smoothstep(.017,.079,abs(foamDist - .135));
                foam += .59*(1-smoothstep(.013,.056,abs(foamDist - .40))) * smoothstep(-.5,.6,ripple);
                foam = max(foam, (1-smoothstep(.016,.106,abs(hull - 1.02))) * (.61+.35*chop));
                float wake = abs(h.y) - 1 + h.x*.23 + .10*ripple;
                float tail = _Boat.w * smoothstep(-8.3,-2.,h.x) * (1-smoothstep(.9,2.6,h.x));
                foam += tail * (1-smoothstep(.01,.28,abs(wake))) * (.7+.29*chop);
                c = lerp(c, half3(.67,.97,.86), saturate(foam)*.86);

                float strokes = glint(wave * float2(.59,1.02) + float2(t*.076, 0),t);
                strokes += glint(wave * float2(1.26,2.08) - float2(t*.097,0),t*1.29 + 3)*(.31 + 1.25*sun);
                c += lerp(half3(.53,.55,.43), half3(1.17,.77,.41),sun) * strokes;
                c = lerp(c,half3(.48,.77,.83),smoothstep(15,50,p.y)*.74);
                return half4(c,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
