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
                half lit = smoothstep(-0.06h,0.005h,n) * sun.shadowAttenuation;
                half bright = smoothstep(0.58h,0.62h,n) * lit;
                half3 ramp = lerp(half3(.45,.53,.71),half3(.91,.89,.89),lit);
                ramp = lerp(ramp,sun.color * half3(1.07,1.08,1.11),bright);
                half rim = smoothstep(.73,.84,1 - saturate(dot(normal,GetWorldSpaceNormalizeViewDir(i.world))));
                half3 c = i.color * ramp + half3(.012,.014,.032) * (1-lit) + rim * lit * half3(.16,.112,.054);
                half haze = smoothstep(5,41,i.world.z) * .78;
                c = lerp(c,half3(.53,.76,.83),haze);
                return half4(lerp(c,half3(2.2,1.82,1.3),_Flash),1);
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
                p.xy += normal.xy * _Edge * p.w / _ScreenParams.xy;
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
