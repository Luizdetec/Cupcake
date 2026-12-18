Shader "Mare/Porcelain"
{
    Properties
    {
        _BaseColor ("Pigment", Color) = (1,1,1,1)
        _Flash ("Impact", Float) = 0
        _Edge ("Ink", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Flash;
            float _Edge;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
        };
        ENDHLSL

        Pass
        {
            Name "Porcelain"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _HarborTime;
            float4 _DuelCenter;

            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float wash(float2 p)
            {
                float2 cell = floor(p);
                float2 u = frac(p);
                u = u*u*(3-2*u);
                return lerp(lerp(hash(cell), hash(cell+float2(1,0)),u.x),
                    lerp(hash(cell+float2(0,1)), hash(cell+1),u.x),u.y);
            }
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 color : COLOR;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.positionOS.xyz);
                o.clipPos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.color = SRGBToLinear(v.color.rgb) * _BaseColor.rgb;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normal);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half n = dot(normal, sun.direction);
                half lit = smoothstep(-.065h,.012h,n) * sun.shadowAttenuation;
                half bright = smoothstep(.51h,.58h,n) * lit;
                half up = saturate(normal.y*.5h+.5h);
                half3 penumbra = lerp(half3(.46,.32,.39),half3(.42,.60,.83),up);
                half3 ramp = lerp(penumbra,half3(1,.92,.86),lit);
                ramp = lerp(ramp, sun.color * half3(1.21,1.18,1.15),bright);
                half rim = 1-saturate(dot(normal,GetWorldSpaceNormalizeViewDir(i.world)));
                half3 c = i.color * ramp;
                if (_Edge > 0)
                {
                    half3 glint=lerp(half3(.056,.128,.17),half3(.73,.45,.18),saturate(n+.35));
                    c += glint * smoothstep(.62,.77,rim) * (.4+.6*up);
                    c += .095*i.color + half3(.007,.009,.024)*(1-lit);
                    c = lerp(c,c*1.55 + half3(.9,.55,.21),_Flash);
                }
                else
                {
                    float2 plane = i.world.xz - i.world.y * float2(.52,.68);
                    float2 uv = plane * .16 + float2(_HarborTime*.019, -.03*_HarborTime);
                    half cloud=wash(uv)*.62+wash(uv*2.93)*.28+wash(uv*7.2)*.1;
                    half shade=smoothstep(.51,.68,cloud);
                    half contact=saturate((.48-i.world.y)*1.75)*(1-saturate(normal.y));
                    c *= lerp(half3(1.025,1.01,1),half3(.65,.77,.92),shade);
                    c *= 1-.37*contact;
                    c += lit*smoothstep(.81,.93,rim)*half3(.103,.063,.026);
                    half outside=smoothstep(4.1,7.3,distance(i.world.xz,_DuelCenter.xz));
                    c *= lerp(half3(1,1,1),half3(.58,.65,.75),outside*_DuelCenter.w);
                    half haze = smoothstep(5,32,i.world.z)*.74;
                    c = lerp(c,half3(.47,.71,.86),haze);
                }
                // Cool the stands and scenery behind the two fencers during a perfect dodge.
                half backdrop = smoothstep(3.7, 6.2, distance(i.world.xz, _DuelCenter.xz)) * _DuelCenter.w;
                half focus = _DuelCenter.y;
                c = lerp(c, c * half3(.45,.58,.79) + half3(.012,.018,.042), backdrop * (.23 + .77 * focus));
                if (_Edge > 0)
                    c += (1 - backdrop) * focus * smoothstep(.46, .82, rim) * half3(.06,.3,.29);
                return half4(c,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attributes v) : SV_POSITION
            {
                if (_Edge < .001) return float4(0,0,0,1);
                float4 p = TransformObjectToHClip(v.positionOS.xyz);
                float3 normal = mul((float3x3)UNITY_MATRIX_V,TransformObjectToWorldNormal(v.normalOS));
                p.xy += normal.xy * _Edge * p.w / _ScreenParams.xy * clamp(_ScreenParams.y/1000,.74,1.9);
                #if UNITY_REVERSED_Z
                    p.z -= .00008;
                #else
                    p.z += .00008;
                #endif
                return p;
            }
            half4 frag() : SV_Target { return half4(.028,.023,.052,1); }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
