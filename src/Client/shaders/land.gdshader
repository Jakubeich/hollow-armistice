shader_type canvas_item;
// Land and sea polygons. The vertex colour carries the number of the sector or zone, the palettes carry what the map mode shows.
uniform sampler2D pal : filter_nearest, repeat_disable;
uniform sampler2D pal2 : filter_nearest, repeat_disable;
uniform sampler2D relief : filter_linear_mipmap, repeat_enable;
uniform vec2 world = vec2(360.0, 169.0);
uniform float zoom = 5.0;
uniform float shade = 0.5;
uniform float contours = 1.0;
uniform int sel = -1;
uniform int hover = -1;
varying flat vec4 col;
varying flat vec4 hat;
varying flat float mark;
varying flat float sea;
varying vec2 w;
void vertex() {
	int id = int(COLOR.r * 255.0 + 0.5) * 256 + int(COLOR.g * 255.0 + 0.5);
	ivec2 p = ivec2(id % 128, id / 128);
	col = texelFetch(pal, p, 0);
	hat = texelFetch(pal2, p, 0);
	sea = COLOR.b;
	mark = id == sel ? 1.0 : (id == hover ? 0.4 : 0.0);
	w = VERTEX;
}
void fragment() {
	vec2 uv = w / world;
	vec3 c = col.rgb;
	float px = 1.0 / zoom;
	if (sea > 0.5) {
		// fine engraved lines, spacing stays constant on the screen
		float s = exp2(floor(log2(zoom / 5.0)));
		float l = abs(fract(w.y * s * 1.6) - 0.5) * 2.0;
		c *= 1.0 - 0.05 * smoothstep(0.55, 0.95, l);
	} else {
		vec2 t = vec2(1.0 / 4096.0, 1.0 / 1924.0);
		float h = texture(relief, uv).r;
		float dx = texture(relief, uv + vec2(t.x, 0.0)).r - texture(relief, uv - vec2(t.x, 0.0)).r;
		float dy = texture(relief, uv + vec2(0.0, t.y)).r - texture(relief, uv - vec2(0.0, t.y)).r;
		float s = clamp((dx + dy) * 2.6, -0.5, 0.5) * shade;
		c = s < 0.0 ? mix(c, vec3(1.0, 0.99, 0.95), -s * 0.9) : c * (1.0 - s * 1.1);
		c *= 1.0 - 0.16 * smoothstep(0.45, 1.0, h) * shade;
		if (contours > 0.5 && zoom > 14.0) {
			float k = h * 14.0; float f = abs(fract(k) - 0.5); float d = fwidth(k);
			c = mix(c, vec3(0.12, 0.09, 0.06), (1.0 - smoothstep(0.0, d * 1.1, 0.5 - f)) * 0.22 * smoothstep(14.0, 30.0, zoom) * step(0.5, k));
		}
	}
	if (hat.a > 0.01) {
		float s = exp2(floor(log2(zoom / 5.0)));
		float q = fract((w.x + w.y) * s * 0.85);
		float band = smoothstep(0.0, 0.05, q) * (1.0 - smoothstep(0.38, 0.43, q));
		c = mix(c, hat.rgb, band * hat.a);
	}
	c = mix(c, vec3(1.0, 0.93, 0.62), mark * 0.55);
	COLOR = vec4(c, 1.0);
}
