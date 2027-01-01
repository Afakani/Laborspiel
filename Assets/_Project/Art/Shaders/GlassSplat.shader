// Spritzer innen auf der Scheibe der Schlachtungskammer (D256): deckt beim Schlag fast alles zu, läuft langsam herunter
// und wird vom Scheibenwischer als Kreisausschnitt weggewischt. Alles prozedural, UV 0..1 über die ganze Glasfront.
Shader "PlanErfuellt/GlassSplat"
{
    Properties
    {
        _Color ("Farbe", Color) = (0.42, 0.01, 0.01, 1)
        _Size ("Scheibe (m), Wischer-Drehpunkt y, Wischerlänge", Vector) = (3.5, 2.25, 0.05, 2)
        _Amount ("Bedeckung", Range(0, 1)) = 0
        _Wipe ("Gewischter Winkel (Grad von links)", Range(0, 180)) = 0
        _Fade ("Rest ausblenden", Range(0, 1)) = 0
        _Seed ("Muster", Float) = 0
        _Drip ("Herunterlaufen (m)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Splat"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Size;
                float _Amount;
                float _Wipe;
                float _Fade;
                float _Seed;
                float _Drip;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 m = float2((i.uv.x - 0.5) * _Size.x, i.uv.y * _Size.y);
                float2 q = m + _Seed * 7.3;
                // Laufnasen: jede Spalte läuft verschieden schnell
                float column = Noise(float2(q.x * 9.0, _Seed));
                q.y += _Drip * (0.2 + column);
                float n = Noise(q * 2.2) * 0.5 + Noise(q * 6.0) * 0.3 + Noise(float2(q.x * 22.0, q.y * 9.0)) * 0.2;
                float dist = length((m - float2(0, _Size.y * 0.45)) / float2(1.9, 1.35));
                float thick = _Amount * 0.98 - dist * 0.74 + (n - 0.5) * 1.15;
                half a = smoothstep(0.0, 0.07, thick);

                // Wischer: Winkel um den Drehpunkt, von links (0) nach rechts (180)
                float2 w = m - float2(0, _Size.z);
                float deg = degrees(atan2(max(w.y, 0.0), -w.x));
                float inside = step(length(w), _Size.w) * step(deg, _Wipe);
                float smear = smoothstep(0.62, 0.9, Noise(float2(length(w) * 26.0, _Seed))) * 0.4;
                a *= lerp(1.0, smear, inside);
                a *= 1.0 - _Fade;

                half3 col = _Color.rgb * lerp(1.3, 0.55, smoothstep(0.05, 0.95, thick)) * lerp(0.7, 1.2, Noise(float2(q.x * 16.0, q.y * 3.5)));
                return half4(col, a * _Color.a);
            }
            ENDHLSL
        }
    }
}
