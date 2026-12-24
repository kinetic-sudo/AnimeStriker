// Physically based light: one shadowed key light, up to three more floodlights, and the sky all round.
uniform vec4 uSH[9]; uniform vec3 uL2D[3], uL2C[3]; uniform float uNight, uEnvMip, uEnvK, uEnvRot; uniform sampler2D uEnv; uniform sampler2DShadow uShadow; uniform vec3 uHaze; uniform vec4 uStand;
vec3 skyDiffuse(vec3 n) { return max(vec3(0), uSH[0].rgb + uSH[1].rgb * n.y + uSH[2].rgb * n.z + uSH[3].rgb * n.x + uSH[4].rgb * n.x * n.y + uSH[5].rgb * n.y * n.z + uSH[6].rgb * (3.0 * n.z * n.z - 1.0) + uSH[7].rgb * n.x * n.z + uSH[8].rgb * (n.x * n.x - n.y * n.y)); }
vec2 envUv(vec3 d) { return vec2(atan(d.y, d.x) / (2.0 * PI) + uEnvRot, acos(clamp(d.z, -1.0, 1.0)) / PI); }
vec3 skySpec(vec3 d, float rough) { vec3 c = textureLod(uEnv, envUv(d), rough * uEnvMip).rgb * uEnvK; return mix(vec3(.05, .09, .03) * (uSunC * .25 + skyDiffuse(vec3(0, 0, 1))), c, smoothstep(-.12, .10, d.z)); }
float sunlight(vec3 p, vec3 n) {
    vec3 q = rows(uLP, p + n * .025).xyz * .5 + .5; if (q.x < .01 || q.x > .99 || q.y < .01 || q.y > .99 || q.z > .999) return 1.0;
    float s = 0.0, a = hash(gl_FragCoord.xy) * 6.283, t = uStand.w; for (int i = 0; i < 8; i++) { if (i == 4 && (s < .001 || s > 3.999)) return s * .25; // the widest four agree: no shadow edge here
        float r = sqrt((float((i * 5 + 7) % 8) + .5) / 8.0) * t, f = a + float(i) * 2.39996; s += texture(uShadow, vec3(q.xy + vec2(cos(f), sin(f)) * r, q.z - .0007)); } return s / 8.0;
}
float ggx(float nh, float a) { float a2 = a * a, d = nh * nh * (a2 - 1.0) + 1.0; return a2 / (PI * d * d); }
float vis(float nl, float nv, float a) { float k = a * .5; return .25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k)); }
struct Surf { vec3 n, base, f0; float rough, ao; vec3 wrap; float sheen; }; // wrap: how far light bleeds past the shadow edge, per colour (skin)
vec3 lamp(Surf s, vec3 v, vec3 l, vec3 c) {
    float nl0 = dot(s.n, l), nl = max(nl0, 0.0), nv = max(dot(s.n, v), .02); vec3 h = normalize(l + v); float nh = max(dot(s.n, h), 0.0), vh = max(dot(v, h), 0.0), a = s.rough * s.rough; vec3 w = clamp((vec3(nl0) + s.wrap) / ((1.0 + s.wrap) * (1.0 + s.wrap)), 0.0, 1.0);
    vec3 f = s.f0 + (1.0 - s.f0) * pow(1.0 - vh, 5.0); return c * (s.base / PI * w * (1.0 - f) + nl * (f * ggx(nh, a) * vis(nl, nv, a) + s.sheen * s.base * pow(1.0 - nv, 3.0) * .25));
}
vec3 light(Surf s, vec3 p, vec3 gn, float shade) {
    vec3 v = normalize(uCam - p); float nv = max(dot(s.n, v), .02); vec3 c = lamp(s, v, uSunD, uSunC * shade); if (uNight > .5) for (int i = 0; i < 3; i++) c += lamp(s, v, uL2D[i], uL2C[i]);
    vec3 f = s.f0 + (max(vec3(1.0 - s.rough), s.f0) - s.f0) * pow(1.0 - nv, 5.0); vec3 r = reflect(-v, s.n); float so = clamp(pow(nv + s.ao, 1.0 + 8.0 * (1.0 - s.rough)) - 1.0 + s.ao, 0.0, 1.0);
    vec3 dif = mix(skyDiffuse(s.n), skyDiffuse(normalize(s.n + vec3(0, 0, .5))), s.wrap); return c + s.base * dif * s.ao * (1.0 - f) + skySpec(r, s.rough) * f * so * mix(1.0, .55, s.rough);
}
vec3 haze(vec3 c, vec3 p) { float d = length(p - uCam); return mix(c, uHaze, 1.0 - exp(-max(d - 20.0, 0.0) * uStand.z)); }
// bends the normal with a tiled detail picture, without needing stored tangents
vec3 bump(vec3 n, vec3 p, vec2 uv, vec2 t, float k) { vec3 dx = dFdx(p), dy = dFdy(p); vec2 ux = dFdx(uv), uy = dFdy(uv); vec3 a = cross(dy, n), b = cross(n, dx), T = a * ux.x + b * uy.x, B = a * ux.y + b * uy.y; float m = inversesqrt(max(max(dot(T, T), dot(B, B)), 1e-20)); return normalize(n + (T * t.x + B * t.y) * m * k); }
