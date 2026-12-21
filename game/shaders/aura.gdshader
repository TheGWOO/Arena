// The light around a rare plate (Fx/Tactile), drawn behind it, added to what is under it, smooth at the screen's
// resolution: a glow that hugs the plate's silhouette (its picture's alpha, dilated), gold on a rare, through the hues
// on a legendary; at a legendary's landing, rays turn behind it and a ring runs out. Nothing on a common or an
// uncommon. See docs/design/graphic-grammar.md, "Rarity".
shader_type canvas_item;
render_mode blend_add;

// the plate's picture (the hand's SubViewport), and how far the aura reaches past it, in texels
uniform sampler2D picture : filter_nearest, repeat_disable;
uniform vec2 view = vec2(90.0, 130.0);
uniform float pad = 24.0;
// 2 rare, 3 legendary
uniform int tier = 2;
// 0 at rest, 1 hovered
uniform float hover = 0.0;
// the landing: -1 off, else 0..1 through it
uniform float reveal = -1.0;
uniform float clock = 0.0;
uniform vec4 gold : source_color = vec4(1.0, 0.722, 0.11, 1.0);

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
}

float alpha_at(vec2 p) {
	if (p.x < 0.0 || p.y < 0.0 || p.x >= view.x || p.y >= view.y)
		return 0.0;
	return texture(picture, p / view).a;
}

void fragment() {
	vec2 p = UV * (view + 2.0 * pad) - pad;
	if (alpha_at(p) > 0.5) {
		COLOR = vec4(0.0);
	} else {
		// how much of the silhouette is near: its alpha averaged over 16 directions on 5 rings out to `reach`,
		// nearer rings weighing more (a soft, cheap blur of the plate's shape)
		float reach = tier == 3 ? 14.0 : 10.0;
		float sum = 0.0;
		float total = 0.0;
		for (int k = 1; k <= 5; k++) {
			float rr = reach * float(k) / 5.0;
			float w = 1.0 - float(k - 1) / 5.0;
			for (int j = 0; j < 16; j++) {
				float a = float(j) * 0.3927 + float(k) * 0.2;
				sum += alpha_at(p + vec2(cos(a), sin(a)) * rr) * w;
			}
			total += 16.0 * w;
		}
		float glow = smoothstep(0.0, 0.5, sum / total);
		glow *= glow;
		vec2 c = view * 0.5;
		vec2 v = p - c;
		float ang = atan(v.y, v.x);
		float r = reveal;
		float breath = 0.5 + 0.5 * sin(clock * 2.2);
		float strength = mix(0.22 + 0.12 * breath, 0.55, hover);
		vec3 tone = gold.rgb;
		if (tier == 3) {
			tone = mix(hue(ang * 0.159 + clock * 0.12), vec3(1.0), 0.2);
			strength = mix(0.35 + 0.15 * breath, 0.7, hover);
		}
		vec3 rgb = tone * glow * strength;
		if (r >= 0.0) {
			// the landing: the glow swells and falls back
			float swell = sin(clamp(r, 0.0, 1.0) * 3.1416);
			rgb += tone * glow * swell * 0.9;
			if (tier == 3) {
				// rays turning behind the plate, and a ring running out
				float len = length(v / vec2(1.0, 1.2));
				float rays = pow(0.5 + 0.5 * sin(ang * 8.0 + r * 2.5), 10.0);
				float fade = (1.0 - smoothstep(0.0, pad + 40.0, len)) * swell;
				rgb += mix(vec3(1.0, 0.95, 0.85), tone, 0.4) * rays * fade * 0.8;
				float front = mix(30.0, pad + 50.0, r);
				float ring = 1.0 - smoothstep(0.0, 5.0, abs(len - front));
				rgb += vec3(1.0) * ring * (1.0 - r) * 0.7;
			}
		}
		COLOR = vec4(rgb, 1.0);
	}
}
