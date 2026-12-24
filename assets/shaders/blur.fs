in vec2 vU; out vec4 o; uniform sampler2D uTex; uniform vec4 uStep; // mode: 0 AO blur, 1 shrink, 2 grow, 3 bright parts
void main() {
    vec2 e = uStep.xy; if (uStep.z < .5) { vec2 c = texture(uTex, vU).rg; float s = 0.0, w = 0.0; for (int x = -2; x <= 1; x++) for (int y = -2; y <= 1; y++) { vec2 q = texture(uTex, vU + (vec2(x, y) + .5) * e).rg; float k = exp(-abs(q.g - c.g) * 4.0 / (1.0 + c.g * .05)); s += q.r * k; w += k; } o = vec4(s / max(w, .001), c.g, 0, 1); return; }
    if (uStep.z < 1.5 || uStep.z > 2.5) { vec3 c = texture(uTex, vU).rgb * .5 + (texture(uTex, vU + e).rgb + texture(uTex, vU - e).rgb + texture(uTex, vU + vec2(e.x, -e.y)).rgb + texture(uTex, vU + vec2(-e.x, e.y)).rgb) * .125; if (uStep.z > 2.5) { c = min(c, vec3(30)); float l = max(c.r, max(c.g, c.b)); c *= smoothstep(1.4, 4.0, l); } o = vec4(c, 1); return; }
    vec3 c = vec3(0); for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) c += texture(uTex, vU + vec2(x, y) * e).rgb * float((2 - abs(x)) * (2 - abs(y))); o = vec4(c / 16.0 * uStep.w, 1);
}
