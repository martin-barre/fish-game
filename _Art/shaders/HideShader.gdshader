shader_type spatial;

render_mode depth_draw_never;
stencil_mode write, compare_always, 1;

void fragment() {
	ALPHA = 0.0;
}
