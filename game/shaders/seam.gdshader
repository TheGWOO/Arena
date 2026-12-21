shader_type canvas_item;
render_mode unshaded,blend_add;
void fragment() {
	vec2 p=UV*2.-1.;
	float fade=max(0.,1.-p.x*p.x);
	float y=abs(p.y+.025*sin(8.*p.x));
	float fire=exp(-y*32.)+.38*exp(-y*4.);
	float prism=smoothstep(.01,.45,p.x);
	vec3 edge=mix(vec3(1.,.61,.14),.54+.46*cos(14.*p.x+vec3(0.,2.,4.)),prism);
	COLOR=vec4(edge+vec3(.35,.22,.11)*exp(-y*25.),fire*fade*COLOR.a*1.65);
}
