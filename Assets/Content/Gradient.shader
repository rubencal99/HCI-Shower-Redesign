Shader "Custom/Gradient"
{
    Properties
    {
        _LeftColor("Left Gradient Color: ", Color) = (0, 0, 1, 1)
       _RightColor("Right Gradient Color: ", Color) = (1, 0, 0, 1)

        // How far to shift the gradient horizontally.
        // Positive = shift gradient to the left (to see more of the right color).
        // Negative = shift gradient to the right.
        _GradientOffset("Gradient Offset", Range(-1,1)) = 0.0

        // Applies a power function (e.g. factor^_GradientPower)
        // Values > 1 push the color closer to _LeftColor initially
        // Values < 1 push the color closer to _RightColor initially
        _GradientPower("Gradient Power", Range(0.1, 3.0)) = 1.0

        // Controls how quickly the gradient snaps around the middle.
        // Higher = sharper color transition near 0.5
        _Steepness("Steepness", Range(0.0, 20.0)) = 10.0
    }
    SubShader
    {
        // Important: These tags ensure URP recognizes and includes this pass
        Tags
        {
            "RenderType"="Opaque"
            "Queue"="Geometry"
            "UniversalRenderPipeline"="Unlit"
        }
        
        Pass
        {
            // Also important: "LightMode" = "UniversalForward" so URP includes it in forward passes
            Name "GradientUnlitPass"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            // Required compilation directives for URP
            #pragma prefer_hlslcc gles
            #pragma vertex vert
            #pragma fragment frag

            // Core URP library with helper functions like TransformObjectToHClip
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Vertex data from mesh
            struct Attributes
            {
                float4 positionOS : POSITION; // Object-space vertex position
                float2 uv : TEXCOORD0;        // UV coordinates
            };

            // Data passed from vertex to fragment
            struct Varyings
            {
                float4 positionHCS : SV_POSITION; // Homogeneous clip-space position
                float2 uv : TEXCOORD0;
            };

            // Exposed properties
            float4 _LeftColor;
            float4 _RightColor;
            float _GradientOffset;
            float _GradientPower;
            float  _Steepness;

            // Vertex shader: transforms mesh positions to clip space & passes UV forward
            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            // Fragment shader: calculates final color
            half4 frag (Varyings IN) : SV_Target
            {
                // 1) Basic gradient factor from uv.x
                float factor = IN.uv.x;

                // Shift the factor to center around 0, then apply logistic function
                // Steeper => narrower color transition around the midpoint (0.5)
                float x = (factor - 0.5) * _Steepness; 
                factor = 1.0 / (1.0 + exp(-x));   // yields an S-curve from 0..1

                // 2) Shift the gradient by _GradientOffset
                factor += _GradientOffset;

                // 3) Clamp to [0,1] so it doesn't go beyond the range
                factor = saturate(factor);

                // 4) Raise to a power to shape the gradient.
                //    If _GradientPower > 1, the gradient starts more slowly near the left color.
                //    If _GradientPower < 1, it starts more quickly near the left color.
                factor = pow(factor, _GradientPower);

                // 5) Interpolate between _LeftColor and _RightColor
                half4 color = lerp(_LeftColor, _RightColor, factor);

                return color;
            }
            ENDHLSL
        }
    }
}
