// Skybox for the day/night cycle.
// By day it looks exactly like the painted cubemap skybox (Skybox/Cubemap).
// DayNightCycle.cs drives everything else: night tint, sunset glow, a real sun disc,
// a moon, stars, and it softens the sun that is painted into the cubemap.
Shader "LastSignal/DayNightSky"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _Tex ("Cubemap (HDR)", Cube) = "grey" {}

        [HideInInspector] _SkyMul ("Sky Multiplier", Vector) = (1, 1, 1, 1)
        [HideInInspector] _SunDir ("Sun Direction (w = strength)", Vector) = (0, 1, 0, 0)
        [HideInInspector] _SunColor ("Sun Color", Vector) = (1, 0.95, 0.85, 1)
        [HideInInspector] _MoonDir ("Moon Direction (w = strength)", Vector) = (0, -1, 0, 0)
        [HideInInspector] _PaintedSun ("Painted Sun Direction (w = soften)", Vector) = (0, 0, 1, 0)
        [HideInInspector] _GlowColor ("Horizon Glow (a = amount)", Vector) = (1, 0.5, 0.2, 0)
        [HideInInspector] _StarAmount ("Star Amount", Float) = 0
        [HideInInspector] _StarRow0 ("Star Matrix Row 0", Vector) = (1, 0, 0, 0)
        [HideInInspector] _StarRow1 ("Star Matrix Row 1", Vector) = (0, 1, 0, 0)
        [HideInInspector] _StarRow2 ("Star Matrix Row 2", Vector) = (0, 0, 1, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            samplerCUBE _Tex;
            half4 _Tex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;

            float4 _SkyMul;
            float4 _SunDir;
            float4 _SunColor;
            float4 _MoonDir;
            float4 _PaintedSun;
            float4 _GlowColor;
            float _StarAmount;
            float4 _StarRow0;
            float4 _StarRow1;
            float4 _StarRow2;

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 tex : TEXCOORD0;   // direction used to read the cubemap
                float3 dir : TEXCOORD1;   // direction in the world
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 RotateAroundY(float3 v, float degrees)
            {
                float a = degrees * UNITY_PI / 180.0;
                float s, c;
                sincos(a, s, c);
                float2 xz = float2(c * v.x - s * v.z, s * v.x + c * v.z);
                return float3(xz.x, v.y, xz.y);
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 rotated = RotateAroundY(v.vertex.xyz, _Rotation);
                o.pos = UnityObjectToClipPos(float4(rotated, 1.0));
                o.tex = v.vertex.xyz;
                o.dir = rotated;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);

                // 1. The painted sky, exactly as the plain cubemap skybox draws it.
                half4 tex = texCUBE(_Tex, i.tex);
                half3 sky = DecodeHDR(tex, _Tex_HDR);
                sky = sky * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure;

                // 2. Soften the sun (and its reflection) that is painted into the cubemap.
                float3 painted = _PaintedSun.xyz;
                float blob = smoothstep(0.88, 0.995, dot(d, painted));
                blob = max(blob, smoothstep(0.88, 0.995, dot(d, float3(painted.x, -painted.y, painted.z))));
                blob *= _PaintedSun.w;
                float lum = dot(sky, float3(0.299, 0.587, 0.114));
                float cap = 0.62;
                sky *= lerp(1.0, min(1.0, cap / max(lum, 0.0001)), blob);

                // 3. Time of day tint (white at midday, so the day look is unchanged).
                sky *= _SkyMul.rgb;

                // 4. Sunrise and sunset glow along the horizon, strongest towards the sun.
                float horizon = pow(1.0 - saturate(abs(d.y)), 6.0);
                float3 flatSun = normalize(float3(_SunDir.x, 0.0, _SunDir.z) + float3(0.0001, 0.0, 0.0001));
                float3 flatDir = normalize(float3(d.x, 0.0, d.z) + float3(0.0001, 0.0, 0.0001));
                float towards = saturate(dot(flatDir, flatSun) * 0.5 + 0.5);
                float glow = horizon * (0.3 + 0.7 * towards * towards * towards) * _GlowColor.a;
                sky += _GlowColor.rgb * glow;

                // 5. Stars.
                if (_StarAmount > 0.001 && d.y > -0.05)
                {
                    float3 starDir = float3(dot(d, _StarRow0.xyz), dot(d, _StarRow1.xyz), dot(d, _StarRow2.xyz));
                    float3 p = starDir * 110.0;
                    float3 cell = floor(p);
                    float3 f = frac(p) - 0.5;
                    float r = Hash31(cell);
                    float3 offset = (float3(Hash31(cell + 17.1), Hash31(cell + 31.7), Hash31(cell + 47.3)) - 0.5) * 0.55;
                    float star = step(0.985, r) * smoothstep(0.16, 0.0, length(f - offset));
                    float twinkle = 0.75 + 0.25 * sin(_Time.y * 2.5 + r * 60.0);
                    float size = 0.5 + 1.5 * frac(r * 173.3);
                    float aboveHorizon = saturate(d.y * 6.0 + 0.3);
                    float clear = saturate(1.0 - lum * 12.0);
                    sky += float3(0.85, 0.9, 1.0) * star * twinkle * size * aboveHorizon * clear * _StarAmount;
                }

                // 6. Sun disc and glow.
                float sd = dot(d, _SunDir.xyz);
                float disc = saturate((sd - 0.99950) / (0.99978 - 0.99950));
                float halo = pow(saturate(sd), 400.0) * 0.6 + pow(saturate(sd), 30.0) * 0.12;
                sky += _SunColor.rgb * (disc * 8.0 + halo) * _SunDir.w;

                // 7. Moon disc and halo.
                float md = dot(d, _MoonDir.xyz);
                float moonDisc = saturate((md - 0.99930) / (0.99955 - 0.99930));
                float moonHalo = pow(saturate(md), 250.0) * 0.12 + pow(saturate(md), 25.0) * 0.03;
                sky += float3(0.78, 0.85, 1.0) * (moonDisc * 1.6 + moonHalo) * _MoonDir.w;

                return half4(sky, 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
