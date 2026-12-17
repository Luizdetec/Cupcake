Shader "Mare/Ripple"
{
    Properties { _BaseColor ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; half4 color : COLOR; };
            Varyings vert(float4 vertex : POSITION, half4 tint : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(vertex.xyz);
                o.color = tint * _BaseColor;
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
