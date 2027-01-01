shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// Colours are stored as square roots so that eight bits are enough for dark paint. Alpha of the vertex says how much of the state's colour it takes.
varying vec3 tint;
varying float fade;
void vertex() { tint = INSTANCE_CUSTOM.rgb * INSTANCE_CUSTOM.rgb; fade = INSTANCE_CUSTOM.a; }
void fragment() {
	vec3 c = COLOR.rgb * COLOR.rgb; float l = dot(c, vec3(0.3, 0.55, 0.15));
	// the state gives the hue, the model keeps its own light and shade
	float t = dot(tint, vec3(0.3, 0.55, 0.15)); c = mix(c, min(tint * (l / max(t, 0.05)), vec3(l * 2.6)), COLOR.a);
	c = mix(vec3(l), c, 0.80) * 1.75; ALBEDO = mix(vec3(l * 1.5), c, fade); ROUGHNESS = UV.x; METALLIC = UV.y; SPECULAR = 0.4;
}
