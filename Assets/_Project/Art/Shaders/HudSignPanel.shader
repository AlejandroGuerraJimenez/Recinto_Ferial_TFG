Shader "Fairground/HudSignPanel"
{
    Properties
    {
        _FillTop ("Fill Top", Color) = (0.04, 0.07, 0.11, 1)
        _FillBottom ("Fill Bottom", Color) = (0.06, 0.08, 0.12, 1)
        _FrameColor ("Frame", Color) = (0.20, 0.86, 0.95, 1)
        _Glow ("Glow", Range(0, 3)) = 1
        _Aspect ("Aspect", Float) = 1.85
        _Button ("Button", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "HudSignPanel"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FillTop;
                float4 _FillBottom;
                float4 _FrameColor;
                float _Glow;
                float _Aspect;
                float _Button;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float SdBox(float2 p, float2 b)
            {
                float2 d = abs(p) - b;
                return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
            }

            // Box with the four corners cut at 45 degrees. ch is the cut length.
            float SdChamferBox(float2 p, float2 b, float ch)
            {
                float2 q = abs(p);
                float2 d = q - b;
                float box = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
                float diag = (q.x + q.y - (b.x + b.y - ch)) * 0.70710678;
                return max(box, diag);
            }

            // Rectangular bite through the middle of the left and right edges.
            float SideNotch(float2 p, float2 b)
            {
                float depth = 0.058;
                float2 q = float2(abs(p.x) - (b.x - depth * 0.35), p.y);
                return SdBox(q, float2(depth, b.y * 0.3));
            }

            float Spiral(float2 s)
            {
                float r = length(s);
                float ang = atan2(s.y, s.x);
                if (ang < 0.0)
                    ang += 6.2831853;

                float spacing = 0.013;
                float start = 0.02;
                float d0 = abs(r - (start + spacing * ang));
                float d1 = abs(r - (start + spacing * (ang + 6.2831853)));
                float arm = min(d0, d1);
                float stroke = 1.0 - smoothstep(0.003, 0.011, arm);
                float window = smoothstep(0.15, 0.06, r) * smoothstep(0.012, 0.03, r);
                return stroke * window;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Quad UVs: u = 0 is the reader's left when the panel is read from local -Z.
                float2 uv = input.uv;
                float2 p = uv - 0.5;
                p.x *= _Aspect;

                float button = step(0.5, _Button);
                float margin = lerp(0.075, 0.045, button);
                float2 b = float2(0.5 * _Aspect - margin, 0.5 - margin);
                float frame = lerp(0.052, 0.034, button);
                float chamfer = lerp(0.095, 0.055, button);

                float outer = SdChamferBox(p, b, chamfer);
                float2 bInner = max(b - frame, float2(0.06, 0.06));
                float chamferInner = min(chamfer * 0.62, min(bInner.x, bInner.y) * 0.75);
                float inner = SdChamferBox(p, bInner, chamferInner);
                float notch = SideNotch(p, b) * (1.0 - button);
                outer = max(outer, -notch);
                inner = max(inner, -notch);

                float insideOuter = step(outer, 0.0);
                float insideInner = step(inner, 0.0);
                float inFrame = insideOuter * (1.0 - insideInner);

                float gy = saturate(p.y / max(b.y, 0.001) * 0.5 + 0.5);
                float3 fill = lerp(_FillBottom.rgb, _FillTop.rgb, gy);
                float2 fillN = p / max(b, 0.001);
                fill *= 0.9 + 0.1 * saturate(1.0 - dot(fillN, fillN) * 0.35);

                float3 frameCol = _FrameColor.rgb * _Glow;
                float outerLine = 1.0 - smoothstep(0.0, 0.016, abs(outer));
                float innerLine = 1.0 - smoothstep(0.0, 0.011, abs(inner));
                float3 gap = fill * 0.28;
                float3 frameRgb = gap;
                frameRgb = lerp(frameRgb, frameCol * 0.72, saturate(innerLine));
                frameRgb = lerp(frameRgb, frameCol * 1.2, saturate(outerLine));

                float2 corner = b - float2(chamfer, chamfer);
                float cornerDist = length(abs(p) - corner);
                float bracket = (1.0 - smoothstep(0.02, 0.11, cornerDist)) * outerLine;
                frameRgb += frameCol * bracket * 0.55;

                float3 body = fill;
                float innerWash = exp(min(inner, 0.0) * 14.0) * insideInner;
                body += frameCol * innerWash * 0.4;
                float2 spiralCenter = float2(-b.x + 0.22, b.y - 0.19);
                body += frameCol * Spiral(p - spiralCenter) * 0.55 * (1.0 - button);
                body = lerp(body, fill * 1.15 + frameCol * 0.08, button);

                float2 edgeUv = abs(uv - 0.5) * 2.0;
                float edgeFade = smoothstep(1.0, 0.78, max(edgeUv.x, edgeUv.y));
                float halo = exp(-max(outer, 0.0) * 22.0) * edgeFade * _Glow;

                float3 rgb = body * insideInner + frameRgb * inFrame + frameCol * halo * (1.0 - insideOuter);
                float alpha = insideOuter + halo * 0.9 * (1.0 - insideOuter);
                clip(alpha - 0.02);
                return float4(rgb, saturate(alpha));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
