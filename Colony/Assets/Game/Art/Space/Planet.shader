// 수송선 창밖의 행성(6단계). 장면의 조명을 쓰지 않고 스스로 빛을 계산한다 — 수송선 실내 조명에 영향을 주지 않으려고.
// 표면 무늬는 물체 공간 법선으로 등장방형 좌표를 얻으므로 행성이 돌면 무늬도 함께 돈다. 밝기는 월드 공간의 고정된 빛 방향으로 계산해
// 낮·밤 경계는 제자리에 남는다. 어두운 쪽에도 초록 둥지 빛이 보인다.
Shader "Colony/Planet"
{
    Properties
    {
        _MainTex ("Surface (equirect)", 2D) = "white" {}
        _GlowTex ("Nest Glow (equirect)", 2D) = "black" {}
        _GlowColor ("Glow Color", Color) = (0.25, 1, 0.6, 1)
        _LightDir ("Direction Toward Light (world)", Vector) = (-0.7, 0.5, -0.5, 0)
        _RimColor ("Atmosphere Rim", Color) = (1, 0.55, 0.45, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Planet"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_GlowTex); SAMPLER(sampler_GlowTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _GlowTex_ST;
                float4 _GlowColor;
                float4 _LightDir;
                float4 _RimColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.normalOS = input.normalOS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(position.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalOS);
                float2 uv = float2(atan2(n.x, n.z) / (2.0 * PI) + 0.5, asin(clamp(n.y, -1.0, 1.0)) / PI + 0.5);
                // 경도 0/1 이음매에서 밉맵이 튀지 않게 가장 고운 단계로 읽는다(멀리 있어 거친 무늬가 보이지 않는다).
                half3 surface = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
                half glow = SAMPLE_TEXTURE2D_LOD(_GlowTex, sampler_GlowTex, uv, 0).r;
                float3 normalWS = normalize(input.normalWS);
                float lambert = saturate(dot(normalWS, normalize(_LightDir.xyz)));
                float lit = 0.05 + 0.95 * smoothstep(0.0, 1.0, lambert);
                float rim = pow(1.0 - saturate(dot(normalWS, normalize(input.viewWS))), 3.0);
                half3 color = surface * lit + _RimColor.rgb * rim * 0.5 * (0.3 + lit) + _GlowColor.rgb * glow * (0.45 + 0.5 * (1.0 - lit));
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
