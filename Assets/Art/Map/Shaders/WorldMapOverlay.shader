Shader "WW1Strategy/WorldMapOverlay"
{
    Properties
    {
        _MainTex ("Visual Map (Vintage Paper)", 2D) = "white" {}
        _IndexTex ("Province Index Map (Point)", 2D) = "black" {}
        _PaletteTex ("Province Color Palette (512x1)", 2D) = "white" {}
        _TintStrength ("Overlay Tint Strength", Range(0, 1)) = 0.84
        _HoverIndex ("Hovered Province Index", Float) = -1
        _SelectedIndex ("Selected Province Index", Float) = -1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_IndexTex);
            SAMPLER(sampler_IndexTex);

            TEXTURE2D(_PaletteTex);
            SAMPLER(sampler_PaletteTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _TintStrength;
                float _HoverIndex;
                float _SelectedIndex;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 paper = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // Baca indeks provinsi dari tekstur linear (R = idx % 256, G = idx / 256; B == 0 berarti laut)
                half4 enc = SAMPLE_TEXTURE2D_LOD(_IndexTex, sampler_IndexTex, IN.uv, 0);
                if (enc.b < 0.5h)
                {
                    return paper;
                }

                float idx = round(enc.r * 255.0) + round(enc.g * 255.0) * 256.0;
                float paletteU = (idx + 0.5) / 512.0;
                half4 tint = SAMPLE_TEXTURE2D_LOD(_PaletteTex, sampler_PaletteTex, float2(paletteU, 0.5), 0);

                // Pertahankan detail garis pantai, batas provinsi sepia, dan tekstur kertas tanpa memudarkan warna negara
                half paperLum = dot(paper.rgb, half3(0.299h, 0.587h, 0.114h));
                half borderMask = smoothstep(0.16h, 0.44h, paperLum);
                half3 vividCountry = tint.rgb * lerp(0.72h, 1.18h, paperLum);
                half3 coloredLand = lerp(paper.rgb, vividCountry, _TintStrength * tint.a);
                half3 blended = lerp(paper.rgb * 0.55h, coloredLand, borderMask);

                // Sorotan provinsi yang sedang di-hover atau dipilih
                if (abs(idx - _SelectedIndex) < 0.25)
                {
                    blended = lerp(blended, half3(1.0h, 0.94h, 0.55h), 0.48h);
                }
                else if (abs(idx - _HoverIndex) < 0.25)
                {
                    blended = lerp(blended, half3(1.0h, 1.0h, 1.0h), 0.26h);
                }

                return half4(blended, 1.0h);
            }
            ENDHLSL
        }
    }
}
