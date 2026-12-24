in vec3 vP; in vec2 vU; in float vK, vSeed; out vec4 o; uniform sampler2D uTex;
void main() { vec4 t = texture(uTex, vU); float w = max(fwidth(t.a), .08); float a = clamp((t.a - .5) / w + .5, 0.0, 1.0); if (a < .05) discard; vec3 c = t.rgb / max(t.a, .25); c = c * c * 3.0; c *= vK * (.8 + .4 * fract(vSeed * 5.3)); o = vec4(haze(c, vP), a); }
