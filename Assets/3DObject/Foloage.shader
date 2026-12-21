// Made with Amplify Shader Editor
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "Custom/SurfaceShaderFoliage"
{
	Properties
	{
		_MainTex ("Texture", 2D) = "white" {}
		_DisplacementTex ("DisplacementTex", 2D) = "white" {}
		_WaterTex ("WaterTex", 2D) = "white" {}
		_MaskTex ("MaskTex", 2D) = "white" {}
		_BaseHeight ("BaseHeight", float) = 0.4
		_Turbulence ("Turbulence", float) = 1
		_ScrollOffset ("ScrollOffset", float) = 0
	}
	SubShader
	{
		Tags { "RenderType"="Opaque" }
		LOD 100

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			// make fog work
			#pragma multi_compile_fog
			
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f
			{
				float2 uv : TEXCOORD0;
				UNITY_FOG_COORDS(1)
				float4 vertex : SV_POSITION;
			};

			sampler2D _MainTex;
			sampler2D _DisplacementTex;
			sampler2D _WaterTex;
			sampler2D _MaskTex;
			float4 _MainTex_ST;
			fixed4 _MainTex_TexelSize;
			float _BaseHeight;
			fixed _Turbulence;
			fixed _ScrollOffset;
			
			v2f vert (appdata v)
			{
				v2f o;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);

				UNITY_TRANSFER_FOG(o,o.vertex);
				return o;
			}

			float wave(float x) {
				fixed waveOffset = 	cos((x - _Time + _ScrollOffset) * 60) * 0.004
									+ cos((x - 2 * _Time + _ScrollOffset) * 20) * 0.008
									+ sin((x + 2 * _Time + _ScrollOffset) * 35) * 0.01
									+ cos((x + 4 * _Time + _ScrollOffset) * 70) * 0.001;
				return _BaseHeight + waveOffset * _Turbulence;
			}
			
			fixed4 frag (v2f i) : SV_Target
			{
				fixed4 waterCol = tex2D(_WaterTex, i.uv);
				fixed maskValue = tex2D(_MaskTex, i.uv).r;

				float waveHeight = wave(i.uv.x);
				fixed isTexelAbove = step(waveHeight, i.uv.y);
				fixed isTexelBelow = 1 - isTexelAbove;

				fixed2 disPos = i.uv;
				disPos.x += (_Time[0]) % 2;
				disPos.y += (_Time[0]) % 2;
				fixed4 dis = tex2D(_DisplacementTex, disPos);
				i.uv.x += dis * 0.006 * isTexelBelow * maskValue * _Turbulence;
				i.uv.y += dis * 0.006 * isTexelBelow * maskValue * _Turbulence;

				fixed4 col = tex2D(_MainTex, fixed2(i.uv.x, i.uv.y)); 
				fixed waterColBlendFac = maskValue * isTexelBelow * 0.5;				
				col.r = lerp(col.r, waterCol.r, waterColBlendFac);
				col.g = lerp(col.g, waterCol.g, waterColBlendFac);
				col.b = lerp(col.b, waterCol.b, waterColBlendFac);

				float topDist = abs(i.uv.y - waveHeight);
				fixed isNearTop = 1 - step(abs(_MainTex_TexelSize.y * 6), topDist);
				fixed isVeryNearTop = 1 - step(abs(_MainTex_TexelSize.y * 3), topDist);

				fixed topColorBlendFac = isNearTop * isTexelBelow * maskValue;
				col.r = lerp(col.r, waterCol.r * 0.83, topColorBlendFac);
				col.g = lerp(col.g, waterCol.g * 0.83, topColorBlendFac);
				col.b = lerp(col.b, waterCol.b * 0.83, topColorBlendFac);

				col.r += 0.2 * isVeryNearTop * isTexelBelow * maskValue;
				col.g += 0.2 * isVeryNearTop * isTexelBelow * maskValue;
				col.b += 0.2 * isVeryNearTop * isTexelBelow * maskValue;

	

				return col;
			}
			ENDCG
		}
	}
}
/*ASEBEGIN
Version=18935
-1920;53;1920;1006;965.6495;502.3018;1;True;True
Node;AmplifyShaderEditor.StandardSurfaceOutputNode;0;-107.8288,-376.3007;Float;False;True;-1;2;ASEMaterialInspector;0;0;Standard;Custom/SurfaceShaderFoliage;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;False;Back;0;False;-1;0;False;-1;False;0;False;-1;0;False;-1;False;0;Opaque;0.5;True;True;0;False;Opaque;;Geometry;All;18;all;True;True;True;True;0;False;-1;False;0;False;-1;255;False;-1;255;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;False;2;15;10;25;False;0.5;True;0;0;False;-1;0;False;-1;0;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;True;Relative;0;;-1;-1;-1;-1;0;False;0;0;False;-1;-1;0;False;-1;0;0;0;False;0.1;False;-1;0;False;-1;False;16;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT;0;False;4;FLOAT;0;False;5;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
ASEEND*/
//CHKSM=0C59EFE40D3D571E5FC8377E3201236A65C8942A