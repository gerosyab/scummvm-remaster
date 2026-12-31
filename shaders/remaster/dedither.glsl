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
uniform sampler2D Texture;
varying vec2 uv;

vec3 px(vec2 o) { return texture2D(Texture, uv + o / TextureSize).rgb; }
float d(vec3 a, vec3 b) { vec3 t = a - b; return dot(t, t); }

void main() {
	vec3 c = px(vec2(0.0));
	vec3 l = px(vec2(-1.0, 0.0)), r = px(vec2(1.0, 0.0)), u = px(vec2(0.0, -1.0)), b = px(vec2(0.0, 1.0));
	vec3 ul = px(vec2(-1.0, -1.0)), ur = px(vec2(1.0, -1.0)), bl = px(vec2(-1.0, 1.0)), br = px(vec2(1.0, 1.0));

	// Checkerboard and stripe dithering: neighbours match each other and diagonals match the centre.
	float checker = step(d(l, r), 0.002) * step(d(u, b), 0.002) * step(d(l, u), 0.002)
		* step(d(c, ul) + d(c, br), 0.004) * step(0.0005, d(c, l));
	float hstripe = step(d(l, r), 0.002) * step(d(c, u), 0.002) * step(d(c, b), 0.002)
		* step(d(l, ul), 0.002) * step(0.0005, d(c, l)) * step(d(c, px(vec2(-2.0, 0.0))), 0.002);
	float vstripe = step(d(u, b), 0.002) * step(d(c, l), 0.002) * step(d(c, r), 0.002)
		* step(d(u, ul), 0.002) * step(0.0005, d(c, u)) * step(d(c, px(vec2(0.0, -2.0))), 0.002);

	vec3 col = c;
	if (checker > 0.5 && d(c, l) < 0.25) col = mix(c, l, 0.5);
	else if (hstripe > 0.5 && d(c, l) < 0.25) col = mix(c, l, 0.5);
	else if (vstripe > 0.5 && d(c, u) < 0.25) col = mix(c, u, 0.5);
	else {
		// Mild edge-preserving smoothing of palette banding.
		vec3 acc = c; float wsum = 1.0;
		for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
			if (x == 0 && y == 0) continue;
			vec3 n = px(vec2(float(x), float(y)));
			float w = exp(-d(c, n) * 90.0);
			acc += n * w; wsum += w;
		}
		col = acc / wsum;
	}
	gl_FragColor = vec4(col, 1.0);
}
#endif
