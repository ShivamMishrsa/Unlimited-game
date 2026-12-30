Shader "Slidventure/Sky"
{
    Properties
    {
        _Sun ("Sun", Color) = (1, 0.93, 0.75, 1)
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
            half4 _Sun, _SlideHaze, _SlideSkyTop, _SlideSkyMiddle;
            float4 _SlideSunDir;
            struct Varyings { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(float4 pos : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.dir = pos.xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 c = lerp(_SlideHaze.rgb, _SlideSkyMiddle.rgb, smoothstep(-0.02, 0.22, d.y));
                c = lerp(c, _SlideSkyTop.rgb, smoothstep(0.15, 0.75, d.y));
                float s = saturate(dot(d, _SlideSunDir.xyz));
                c += _Sun.rgb * (smoothstep(0.9975, 0.9985, s) + 0.35 * pow(s, 24));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
