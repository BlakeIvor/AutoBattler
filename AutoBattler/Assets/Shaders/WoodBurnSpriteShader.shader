Shader "Custom/WoodBurnSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _BurnProgress ("Burn Progress", Range(0, 1)) = 0
        _BurnEdgeWidth ("Burn Edge Width", Range(0, 0.2)) = 0.05
        _BurnColor ("Burn Color", Color) = (1, 0.5, 0, 1)
        _EmberColor ("Ember Glow Color", Color) = (1, 0.2, 0, 1)
        _EmberIntensity ("Ember Intensity", Range(0, 3)) = 1.5
        _DitherScale ("Dither Scale", Float) = 0.1
        _VertexSnap ("Vertex Snapping", Float) = 0.0
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0

        // Stencil support for sprite masking
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 noiseUV : TEXCOORD1;
                float4 color : COLOR;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _NoiseTex;
            float4 _NoiseTex_ST;
            fixed4 _Color;
            float _BurnProgress;
            float _BurnEdgeWidth;
            fixed4 _BurnColor;
            fixed4 _EmberColor;
            float _EmberIntensity;
            float _DitherScale;
            float _VertexSnap;

            // Ordered dither using a 4x4 Bayer matrix
            float Dither4x4(float2 screenPixel, float value)
            {
                float dither[16] = {
                     0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
                    12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
                     3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
                    15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
                };
                int x = int(screenPixel.x) % 4;
                int y = int(screenPixel.y) % 4;
                // Handle negative mod results
                x = x < 0 ? x + 4 : x;
                y = y < 0 ? y + 4 : y;
                int index = x + y * 4;
                return value > dither[index] ? 1.0 : 0.0;
            }

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);

                // Optional PS1-style vertex snapping (set _VertexSnap > 0 to enable)
                if (_VertexSnap > 0.001)
                {
                    worldPos.xyz = floor(worldPos.xyz / _VertexSnap) * _VertexSnap;
                    o.vertex = mul(UNITY_MATRIX_VP, worldPos);
                }
                else
                {
                    o.vertex = UnityObjectToClipPos(v.vertex);
                }

                #ifdef PIXELSNAP_ON
                o.vertex = UnityPixelSnap(o.vertex);
                #endif

                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.noiseUV = TRANSFORM_TEX(v.uv, _NoiseTex);
                o.color = v.color * _Color;
                o.screenPos = ComputeScreenPos(o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Sample the sprite texture (premultiplied alpha from SpriteRenderer)
                fixed4 sprite = tex2D(_MainTex, i.uv);
                sprite *= i.color;

                float spriteAlpha = sprite.a;

                // Early out for fully transparent sprite pixels
                clip(spriteAlpha - 0.001);

                // Sample noise for burn pattern
                float noise = tex2D(_NoiseTex, i.noiseUV).r;

                float burnThreshold = _BurnProgress;
                float burnEdge = burnThreshold + _BurnEdgeWidth;

                // burn: 1 = unburned, 0 = fully burned
                float burn = smoothstep(burnThreshold, burnEdge, noise);

                // Edge glow zone: pixels that are close to the burn front
                float edgeMask = smoothstep(burnThreshold - _BurnEdgeWidth, burnThreshold, noise);
                float edgeGlow = edgeMask * (1.0 - burn);

                // Color: lerp from burn color to original sprite as we move away from edge
                fixed3 burnedCol = lerp(_BurnColor.rgb, sprite.rgb, burn);
                // Add ember glow at the leading edge
                burnedCol += _EmberColor.rgb * edgeGlow * _EmberIntensity;

                // Compute final alpha: sprite alpha * burn mask
                float burnAlpha = burn * spriteAlpha;

                // Apply dithering for that retro dissolve look
                float2 screenPixel = (i.screenPos.xy / i.screenPos.w) * _ScreenParams.xy * _DitherScale;
                float ditheredAlpha = Dither4x4(screenPixel, burnAlpha);

                // If dither says invisible, discard
                clip(ditheredAlpha - 0.5);

                // Unity sprites use premultiplied alpha (Blend One OneMinusSrcAlpha)
                fixed4 result;
                result.rgb = burnedCol * ditheredAlpha;
                result.a = ditheredAlpha;

                return result;
            }
            ENDCG
        }
    }

    FallBack "Sprites/Default"
}
