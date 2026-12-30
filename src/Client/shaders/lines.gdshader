shader_type canvas_item;
// All borders in one mesh: COLOR holds the numbers of both neighbours, the table says whose they are, so frontiers move without rebuilding anything.
uniform sampler2D table : filter_nearest, repeat_disable;
uniform sampler2D pal : filter_nearest, repeat_disable;
uniform sampler2D war : filter_nearest, repeat_disable;
uniform float zoom = 5.0;
uniform int sectors = 5061;
uniform int seas = 177;
uniform float sea_lines = 0.0;
uniform float glow = 0.0;
uniform float power = 1.0;
uniform vec4 ink : source_color = vec4(0.035, 0.04, 0.045, 1.0);
uniform vec4 front : source_color = vec4(0.86, 0.22, 0.11, 1.0);
varying flat vec4 col;
varying flat vec4 col2;
varying float side;
varying flat float wid;
vec3 lit(vec3 c) { float m = max(c.r, max(c.g, c.b)); return min(vec3(1.0), c * (0.95 / max(m, 0.25)) * 0.72 + c * 0.35); }
void vertex() {
	int a = int(COLOR.r * 255.0 + 0.5) * 256 + int(COLOR.g * 255.0 + 0.5);
	int b = int(COLOR.b * 255.0 + 0.5) * 256 + int(COLOR.a * 255.0 + 0.5);
	bool la = a < sectors, lb = b < sectors;
	float width = 0.0; col = ink; col2 = ink;
	if (a == 65532) { width = zoom < 7.0 ? 0.0 : clamp((zoom - 3.0) * 0.05, 0.5, 2.2) * (b < 4 ? 1.0 : (zoom > 14.0 ? 0.7 : 0.0)); col = vec4(0.13, 0.24, 0.33, 0.9); }
	else if (la != lb) { width = clamp(0.7 + zoom * 0.012, 0.8, 1.7); col = vec4(ink.rgb, 0.85); if (glow > 0.5) {
width = clamp(zoom * 0.35, 3.0, 11.0); col = vec4(0.42, 0.58, 0.7, 0.34); col2 = col;
		} }
	else if (la && lb) {
		vec4 ta = texelFetch(table, ivec2(a % 128, a / 128), 0), tb = texelFetch(table, ivec2(b % 128, b / 128), 0);
		int ca = int(ta.r * 255.0 + 0.5), cb = int(tb.r * 255.0 + 0.5);
		if (ca != cb) {
			bool w = texelFetch(war, ivec2(ca, cb), 0).r > 0.5;
			width = clamp(1.2 + zoom * 0.03, 1.4, 3.6); col = vec4(ink.rgb, 0.95);
			if (w) { width *= 1.7; col = front; }
			if (glow > 0.5) { width = clamp(zoom * 0.75, 8.0, 26.0); col = vec4(lit(texelFetch(pal, ivec2(a % 128, a / 128), 0).rgb), 0.8); col2 = vec4(lit(texelFetch(pal, ivec2(b % 128, b / 128), 0).rgb), 0.8); }
		}
		else if (abs(ta.g - tb.g) + abs(ta.b - tb.b) > 0.001) { width = zoom < 7.0 ? 0.0 : clamp(zoom * 0.045, 0.5, 1.5); col = vec4(ink.rgb, 0.5); }
		else { width = zoom < 22.0 ? 0.0 : 0.8; col = vec4(ink.rgb, 0.28 * smoothstep(22.0, 40.0, zoom)); }
	}
	else if (a < sectors + seas && b < sectors + seas) { width = zoom < 4.0 ? 0.0 : 0.8; col = vec4(0.45, 0.6, 0.72, 0.10 + sea_lines * 0.35); }
	if (glow > 0.5 && la == lb && width < 8.0) width = 0.0;
	side = (VERTEX_ID % 2 == 0) ? 1.0 : -1.0;
	wid = width;
	VERTEX += UV * (width > 0.0 ? (width * 0.5 + 0.7) / zoom : 0.0);
}
void fragment() {
	float half_ = wid * 0.5 + 0.7;
	float d = abs(side) * half_;
	if (glow > 0.5) { vec4 c = side > 0.0 ? col : col2; float k = 1.0 - abs(side); COLOR = vec4(c.rgb, c.a * power * pow(k, 1.7)); }
	else COLOR = vec4(col.rgb, col.a * clamp(half_ - d, 0.0, 1.4) / 1.4);
}
