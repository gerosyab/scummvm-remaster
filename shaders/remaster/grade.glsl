#pragma parameter RM_SHARP "Sharpness" 0.55 0.0 1.5 0.05
#pragma parameter RM_SAT "Saturation" 1.12 0.5 1.6 0.02
#pragma parameter RM_CONTRAST "Contrast" 0.18 0.0 0.6 0.02
#pragma parameter RM_GLOW "Glow" 0.10 0.0 0.5 0.02
#pragma parameter RM_RELIEF "Relief" 0.35 0.0 1.0 0.05

#if defined(VERTEX)
attribute vec4 VertexCoord;
attribute vec4 TexCoord;
varying vec2 uv;
uniform mat4 MVPMatrix;
void main() {
	gl_Position = VertexCoord.x * MVPMatrix[0] + VertexCoord.y * MVPMatrix[1] + VertexCoord.z * MVPMatrix[2] + VertexCoord.w * MVPMatrix[3];
	uv = TexCoord.xy;
}
#elif defined(FRAGMENT)
uniform vec2 TextureSize;
uniform vec2 InputSize;
uniform vec2 OutputSize;
uniform sampler2D Texture;
uniform float RM_SHARP, RM_SAT, RM_CONTRAST, RM_GLOW, RM_RELIEF;
varying vec2 uv;

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }

void main() {
	vec2 t = 1.0 / TextureSize;
	vec3 c = texture2D(Texture, uv).rgb;
	vec3 n = texture2D(Texture, uv + vec2(0.0, -1.5) * t).rgb;
	vec3 s = texture2D(Texture, uv + vec2(0.0, 1.5) * t).rgb;
	vec3 e = texture2D(Texture, uv + vec2(1.5, 0.0) * t).rgb;
	vec3 w = texture2D(Texture, uv + vec2(-1.5, 0.0) * t).rgb;

	// Contrast-adaptive sharpening, clamped to the neighbourhood to avoid halos.
	vec3 mn = min(c, min(min(n, s), min(e, w)));
	vec3 mx = max(c, max(max(n, s), max(e, w)));
	vec3 avg = (n + s + e + w) * 0.25;
	vec3 col = clamp(c + (c - avg) * RM_SHARP * 1.6, mn - 0.03, mx + 0.03);

	// Soft wide blur for local contrast and glow.
	vec2 r = t * (InputSize.x / 320.0) * 2.5;
	vec3 wide = vec3(0.0);
	wide += texture2D(Texture, uv + vec2( r.x,  r.y)).rgb;
	wide += texture2D(Texture, uv + vec2(-r.x,  r.y)).rgb;
	wide += texture2D(Texture, uv + vec2( r.x, -r.y)).rgb;
	wide += texture2D(Texture, uv + vec2(-r.x, -r.y)).rgb;
	wide += texture2D(Texture, uv + vec2( r.x * 1.4, 0.0)).rgb;
	wide += texture2D(Texture, uv + vec2(-r.x * 1.4, 0.0)).rgb;
	wide += texture2D(Texture, uv + vec2(0.0,  r.y * 1.4)).rgb;
	wide += texture2D(Texture, uv + vec2(0.0, -r.y * 1.4)).rgb;
	wide /= 8.0;
	col += (c - wide) * 0.12;

	// Faint top-left relief from luminance gradients.
	vec2 q = t * (InputSize.x / 320.0);
	float a = luma(texture2D(Texture, uv - q).rgb);
	float b = luma(texture2D(Texture, uv + q).rgb);
	col *= 1.0 + clamp((a - b) * RM_RELIEF, -0.08, 0.08);

	vec3 glow = max(wide - 0.55, 0.0) * RM_GLOW * 3.0;
	col = 1.0 - (1.0 - clamp(col, 0.0, 1.0)) * (1.0 - glow);

	float L = luma(col);
	col = mix(vec3(L), col, RM_SAT);
	col = clamp(col, 0.0, 1.0);
	vec3 curve = col * col * (3.0 - 2.0 * col);
	col = mix(col, curve, RM_CONTRAST);
	// Slightly warm highlights, cooler shadows.
	col += mix(vec3(-0.006, 0.0, 0.012), vec3(0.014, 0.006, -0.010), L) * smoothstep(0.02, 0.2, L);

	gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
#endif
