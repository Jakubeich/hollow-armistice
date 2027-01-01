shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
// Soft spot on the ground: shadow of a figure, wake of a ship or the flash of a shot.
varying vec4 tint;
void vertex() { tint = INSTANCE_CUSTOM; }
void fragment() { float d = length(UV * 2.0 - 1.0); ALBEDO = tint.rgb; ALPHA = tint.a * smoothstep(1.0, 0.25, d); }
