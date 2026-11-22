// Light Switch - "Organic" shader (URP, Quest-friendly: one light, no shadows, simple maths).
// Gives every cell/body the same look:
//   - dark body, lit by the main light (half-lambert) + ambient
//   - fresnel RIM glow so shapes read as 3D
//   - optional gradient along UV.x ("u") so fibres darken toward their tips (depth)
//   - soft CORE glow (inverse fresnel) for the soma
//   - _Active glow, switched on by scripts: emission only on active things
//   - SPIKES: travelling pulses along UV.x, driven by the globals _LS_SpikeAges / _LS_SpikeCount (see NeuronCell.cs)
//   - translucent mode (_Surface = 1) for membranes and the light beam
Shader "LightSwitch/Organic"
{
    Properties
    {
        [Header(Body)]
        _BaseColor ("Body colour", Color) = (0.03, 0.10, 0.24, 1)
        _TipColor ("Tip colour (gradient along UV u)", Color) = (0.01, 0.03, 0.08, 1)
        _GradientAmount ("Gradient amount (0 = off)", Range(0, 1)) = 0
        _GradientPower ("Gradient power", Range(0.2, 4)) = 1

        [Header(Rim)]
        [HDR] _RimColor ("Rim colour", Color) = (0.1, 0.9, 1, 1)
        _RimPower ("Rim power (higher = thinner)", Range(0.5, 8)) = 3
        _RimIntensity ("Rim intensity", Range(0, 4)) = 1
        _RimTipFade ("Rim fades toward tips", Range(0, 1)) = 0

        [Header(Soft core glow)]
        [HDR] _CoreColor ("Core glow colour", Color) = (0, 0, 0, 1)
        _CorePower ("Core glow power", Range(0.5, 8)) = 2
        _CoreIdle ("Core glow when idle", Range(0, 1)) = 0.3

        [Header(Active glow set by scripts)]
        [HDR] _ActiveColor ("Active glow colour", Color) = (0.1, 0.9, 1, 1)
        _Active ("Active (0 to 1)", Range(0, 1)) = 0

        [Header(Spikes)]
        [HDR] _SpikeColor ("Spike colour", Color) = (1.8, 3, 2.9, 1)
        _SpikeStrength ("Spike strength (0 = ignore spikes)", Range(0, 4)) = 0
        _SpikeSpeed ("Spike speed (u per second)", Float) = 1.6
        _SpikeWidth ("Spike width (u)", Range(0.005, 0.2)) = 0.03

        [Header(Arrival time spike mode)]
        _UseArrivalTime ("Use arrival time from UV2 (0 = old mode: speed along u)", Float) = 0
        _SpikeTimeWidth ("Spike width in seconds (arrival-time mode)", Range(0.005, 0.2)) = 0.035

        [Header(Single travelling pulse per renderer)]
        [HDR] _PulseColor ("Pulse colour", Color) = (1.8, 3, 2.9, 1)
        _PulsePos ("Pulse position along u (-1 = off)", Float) = -1
        _PulseStrength ("Pulse strength", Range(0, 4)) = 1
        _PulseWidth ("Pulse width (u)", Range(0.02, 0.5)) = 0.12

        [Header(Surface)]
        _Alpha ("Alpha (translucent only)", Range(0, 1)) = 1
        _RimAlpha ("Alpha added by rim (translucent only)", Range(0, 1)) = 0.6
        [HideInInspector] _Surface ("Surface", Float) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half _GradientAmount;
                half _GradientPower;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _RimTipFade;
                half4 _CoreColor;
                half _CorePower;
                half _CoreIdle;
                half4 _ActiveColor;
                half _Active;
                half4 _SpikeColor;
                half _SpikeStrength;
                float _SpikeSpeed;
                half _SpikeWidth;
                float _UseArrivalTime;
                half _SpikeTimeWidth;
                half4 _PulseColor;
                float _PulsePos;
                half _PulseStrength;
                half _PulseWidth;
                half _Alpha;
                half _RimAlpha;
                half _Surface;
            CBUFFER_END

            // Global spike list, written by NeuronCell.cs: age in seconds of each live spike.
            #define LS_MAX_SPIKES 32
            float _LS_SpikeAges[LS_MAX_SPIKES];
            float _LS_SpikeCount;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;      // x = spike arrival time (s), y = glow mask (arrival-time mode)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fogCoord : TEXCOORD3;
                float2 uv2 : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.uv2 = input.uv2;
                output.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 N = normalize(input.normalWS);
                if (!isFrontFace) N = -N;
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half NoV = saturate(dot(N, V));
                half fres = pow(1.0h - NoV, _RimPower);

                Light mainLight = GetMainLight();
                half ndl = saturate(dot(N, mainLight.direction) * 0.5h + 0.5h);
                half3 ambient = SampleSH(N);

                half u = saturate(input.uv.x);
                half tip = pow(u, _GradientPower) * _GradientAmount;
                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, tip);
                half3 col = albedo * (mainLight.color * (ndl * ndl) + ambient);

                // rim (dims toward the tips for depth)
                col += _RimColor.rgb * fres * _RimIntensity * (1.0h - _RimTipFade * u);

                // soft core glow, brighter when active
                col += _CoreColor.rgb * pow(NoV, _CorePower) * (_CoreIdle + _Active);

                // active glow (set by scripts)
                col += _ActiveColor.rgb * _Active * (0.35h + 0.65h * fres);

                // travelling spikes along UV.x
                half spike = 0;
                if (_SpikeStrength > 0)
                {
                    int count = min((int)_LS_SpikeCount, LS_MAX_SPIKES);
                    for (int k = 0; k < LS_MAX_SPIKES; k++)
                    {
                        if (k >= count) break;
                        float d, m = 1.0;
                        if (_UseArrivalTime > 0.5)
                        {
                            // the spike is at this point when its age equals the arrival time baked into UV2 (fast across myelin, delay at nodes)
                            d = (_LS_SpikeAges[k] - input.uv2.x) / max(_SpikeTimeWidth, 0.001);
                            m = input.uv2.y;
                        }
                        else d = (u - _LS_SpikeAges[k] * _SpikeSpeed) / _SpikeWidth;
                        spike += exp(-d * d) * m;
                    }
                    col += _SpikeColor.rgb * saturate(spike) * _SpikeStrength;
                }

                // single travelling pulse (pathways in the Causal Lab)
                if (_PulsePos >= 0)
                {
                    float pd = (u - _PulsePos) / max(_PulseWidth, 0.001);
                    float pulse = exp(-pd * pd) * _PulseStrength;
                    col += _PulseColor.rgb * pulse;
                    spike += pulse * 0.25;
                }

                col = MixFog(col, input.fogCoord);

                half alpha = lerp(1.0h, saturate(_Alpha + fres * _RimAlpha + spike * 0.5h), _Surface);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct DAttributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct DVaryings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            DVaryings DepthVert(DAttributes input)
            {
                DVaryings output = (DVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(DVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
