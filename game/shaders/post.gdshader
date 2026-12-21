// The screen's last pass, now a plain copy: flat pixel art has no bloom, colour fringe, scanlines, soft light or
// vignette (the owner, 2026-12-21; a hard vignette cut arcs through the HUD). Kept so the screen setting and its node
// stay in place. Give it the canvas's size (`canvas`, canvas pixels).
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_nearest;
uniform float heat = 0.0;
uniform vec2 canvas = vec2(640.0, 360.0);

void fragment() {
	COLOR = vec4(textureLod(screen, SCREEN_UV, 0.0).rgb, 1.0);
}
