// Night skybox: vertical gradient with a soft neon glow at the horizon
Shader "ChronoBlade/GradientSky"
{
    Properties
    {
        _Top ("Top", Color) = (0.102, 0.043, 0.239, 1)
        _Bottom ("Bottom", Color) = (0.043, 0.024, 0.125, 1)
        [HDR] _Horizon ("Horizon Glow", Color) = (0.45, 0.08, 0.42, 1)
        _HorizonPower ("Horizon Sharpness", Range(1, 32)) = 10
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half4 _Top, _Bottom, _Horizon;
            half _HorizonPower;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.direction = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float y = normalize(i.direction).y;
                half3 c = lerp(_Bottom.rgb, _Top.rgb, saturate(y * 0.5 + 0.5));
                c += _Horizon.rgb * pow(1.0 - abs(y), _HorizonPower);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
