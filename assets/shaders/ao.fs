in vec2 vU; out vec4 o; uniform sampler2D uTex; uniform vec4 uLens; // near, far, x and y scale of the lens
float z(vec2 u) { float d = textureLod(uTex, u, 0.0).r * 2.0 - 1.0; return 2.0 * uLens.x * uLens.y / (uLens.y + uLens.x - d * (uLens.y - uLens.x)); } vec2 snap(vec2 u) { vec2 s = vec2(textureSize(uTex, 0)); return (floor(u * s) + .5) / s; } // depth is stored per pixel: measure exactly at pixel centres
vec3 pos(vec2 u) { u = snap(u); float d = z(u); return vec3((u * 2.0 - 1.0) / uLens.zw * d, d); }
void main() {
    vec2 U = snap(vU); vec3 p = pos(U); if (p.z > 160.0) { o = vec4(1); return; } vec2 e = 1.0 / vec2(textureSize(uTex, 0)); vec3 a = pos(U + vec2(e.x, 0)) - p, b = p - pos(U - vec2(e.x, 0)), c = pos(U + vec2(0, e.y)) - p, d = p - pos(U - vec2(0, e.y)); vec3 n = normalize(cross(abs(a.z) < abs(b.z) ? a : b, abs(c.z) < abs(d.z) ? c : d)); if (n.z > 0.0) n = -n;
    float R = mix(.35, 1.6, smoothstep(20.0, 80.0, p.z)), s = 0.0, h = hash(gl_FragCoord.xy) * 6.283; vec2 k = uLens.zw * .5 * R / p.z; k = min(k, vec2(.12)); for (int i = 0; i < 9; i++) { float r = (float(i) + .5) / 9.0, f = h + float(i) * 2.4; vec3 q = pos(U + vec2(cos(f), sin(f)) * r * k) - p; float l = length(q); s += max(dot(q / max(l, 1e-4), n) - .08 - p.z * .0006, 0.0) * smoothstep(R * 1.4, R * .3, l); } o = vec4(clamp(1.0 - s * .30, 0.0, 1.0), p.z, 0, 1);
}
