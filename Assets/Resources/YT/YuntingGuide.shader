Shader "Yunting/Placement Guide"
{
    Properties
    {
        [HideInInspector] _GuideShape ("Half size, ring radius, plane extent", Vector) = (.5,.5,.91,1.12)
        [HideInInspector] _GuideState ("Valid, rotating, hover", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True"
               "DisableBatching"="True" "ForceNoShadowCasting"="True" }
        Pass
        {
            Name "PLACEMENT"
            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _GuideShape, _GuideState;

            struct Vertex { float4 vertex : POSITION; };
            struct Surface { float4 pos : SV_POSITION; float2 metres : TEXCOORD0; };

            Surface vert(Vertex v)
            {
                Surface o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.metres = v.vertex.xz * _GuideShape.w;
                return o;
            }

            // Estimate a screen pixel along the normal of each contour. A fixed
            // world-space line tends to vanish on the far side of the ellipse.
            float pixelSize(float d)
            {
                return clamp(length(float2(ddx(d), ddy(d))), .0003, .038);
            }

            float cover(float d, float pixel)
            {
                return 1. - smoothstep(-.63 * pixel, .63 * pixel, d);
            }

            void paint(inout float4 layer, float3 rgb, float opacity)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    rgb = LinearToGammaSpace(rgb);
                #endif
                layer = lerp(layer, float4(rgb, 1.), saturate(opacity));
            }

            half4 frag(Surface i) : SV_Target
            {
                float2 p = i.metres;
                float2 halfSize = _GuideShape.xy;
                float radius = _GuideShape.z;
                float rotating = _GuideState.y;
                float active = max(rotating, .65 * _GuideState.z);
                float3 tint = lerp(float3(1.,.065,.058), float3(.025,.305,1.), _GuideState.x);
                float3 mint = lerp(float3(.105,.905,.57), float3(.78,1.,.95), active);
                float3 shadow = float3(.008,.031,.054);
                float4 result = 0.;

                // Actual furniture footprint, with rounded corners and brighter
                // short brackets. A small arrow on +Z turns with the model.
                float scale = min(halfSize.x, halfSize.y);
                float roundness = min(.036, .13 * scale);
                float2 delta = abs(p) - halfSize;
                float2 q = delta + roundness;
                float box = length(max(q, 0.)) + min(max(q.x, q.y), 0.) - roundness;
                float bpx = pixelSize(box);
                float cornerLength = min(.16, .43 * scale);
                float corners = smoothstep(-cornerLength - bpx, -cornerLength + bpx, min(delta.x, delta.y));
                float weight = max(.005, 1.15 * bpx) * (1. + .58 * corners);
                float edge = abs(box) - weight;
                float feather = max(.042, 3.6 * bpx);
                paint(result, tint, cover(box, bpx) * .09);
                paint(result, tint, .28 * (1. - smoothstep(0., feather, edge)));
                paint(result, shadow, .48 * cover(edge - 1.08 * bpx, bpx));
                paint(result, tint, cover(edge, bpx));
                paint(result, lerp(tint, 1., .79), (.32 + .63 * corners) * cover(abs(box) - .48 * weight, bpx));

                float guideWidth = min(.107, scale * .34);
                float front = p.y - halfSize.y - .058;
                float tip = max(front + .56 * abs(p.x) - .53 * guideWidth,
                                -front - .11 * abs(p.x) - .035 * guideWidth);
                float tpx = pixelSize(tip);
                paint(result, shadow, .62 * cover(tip - 1.4 * tpx, tpx));
                paint(result, lerp(tint, 1., .4), cover(tip, tpx));

                // Fold the circle into four quadrants. The tangent coordinate
                // gives every arrow a curved, tapered tail along the ring.
                float radial = length(p) - radius;
                float rpx = pixelSize(radial);
                float along = abs(p.x) > abs(p.y) ? -p.y * sign(p.x) : p.x * sign(p.y);
                float u = clamp(.075 * radius + .035, .086, .15);
                float tail = smoothstep(-4.2 * u, -.9 * u, along) * (1. - smoothstep(-u, 0., along));
                float gap = smoothstep(.48 * u, .91 * u, along) * (1. - smoothstep(1.4 * u, 1.87 * u, along));
                float stroke = max(.0032, 1.08 * rpx) * (1. + .6 * active) + .011 * tail;
                float arc = abs(radial) - stroke;
                float arrow = max((along + 3.65 * abs(radial) - u) * .264,
                                  (-along - .9 * abs(radial) - .6 * u) * .743);
                float apx = pixelSize(arrow);
                float shape = max(cover(arc, rpx) * (1. - gap), cover(arrow, apx));
                float outline = max(cover(arc - 1.12 * rpx, rpx) * (1. - gap), cover(arrow - 1.2 * apx, apx));
                float haze = 1. - smoothstep(0., max(.045, 4. * rpx), min(arc, arrow));
                if (_GuideState.w > .5) return result;
                paint(result, mint, (.16 + .15 * active) * haze);
                paint(result, shadow, .58 * outline);
                paint(result, mint, shape * (.87 + .13 * active));
                paint(result, float3(.92,1.,.98), .52 * cover(arrow + .012, apx));
                return result;
            }
            ENDCG
        }
    }
    Fallback Off
}
