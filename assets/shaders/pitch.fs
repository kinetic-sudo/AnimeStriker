in vec3 vP; out vec4 o; uniform sampler2D uTex, uCloth, uField; uniform vec4 uMarkA, uMarkB; // uCloth holds the grass normal picture here
const float X = 50.0, Y = 32.0, HW = .06;
float ln(float d, float w) { return (1.0 - smoothstep(HW - w, HW + w, abs(d))) * min(1.0, HW * 1.6 / max(w, .001)); }
float seg(vec2 p, vec2 a, vec2 b, float w) { vec2 q = p - a, d = b - a; float h = clamp(dot(q, d) / dot(d, d), 0.0, 1.0); return ln(length(q - d * h), w); }
float box(vec2 p, vec2 c, vec2 h, float w) { vec2 d = abs(p - c) - h; return ln(length(max(d, 0.0)) + min(max(d.x, d.y), 0.0), w); }
float ring(vec2 p, vec4 m, float w) { return m.w < .5 ? 0.0 : 1.0 - smoothstep(.022 - w * .5, .022 + w, abs(length(p - m.xy) - m.z)); }
// matt light that bleeds a little through the blades
vec3 leaf(Surf s, vec3 l) { return s.base / PI * clamp((vec3(dot(s.n, l)) + s.wrap) / ((1.0 + s.wrap) * (1.0 + s.wrap)), 0.0, 1.0); }
void main() {
    vec2 p = vP.xy, fw = fwidth(p); float w = max(max(fw.x, fw.y) * .7, .004), dist = length(vP - uCam); vec3 v = normalize(uCam - vP); vec2 q = abs(p);
    // two copies of the scanned turf at odd angles and sizes, so that no repeat shows
    vec2 u1 = p / 1.7, u2 = mat2(.80, .60, -.60, .80) * p / 2.63; vec4 field = texture(uField, p / vec2(150.0, 100.0) + .5); float m = field.g; vec3 t1 = lin(texture(uTex, u1).rgb), t2 = lin(texture(uTex, u2).rgb), g = mix(t1, t2, m); vec2 nm = fw.y < .06 ? texture(uCloth, u1).xy * 2.0 - 1.0 : vec2(0);
    float lum = dot(g, vec3(.3, .6, .1)); g = mix(vec3(lum), g, .66) * vec3(.80, .98, .66);
    // mowing: blades lean away in one stripe and towards you in the next, so the stripes change with the view
    float st = smoothstep(-.05, .05, sin(p.x * PI / 5.5)) * 2.0 - 1.0, lean = st * (.55 + .45 * abs(v.y)); g *= 1.0 + .13 * lean; g = mix(g, g * vec3(1.06, 1.02, .88), .5 + .5 * lean);
    g *= field.r * 2.0; g = mix(g, vec3(.16, .13, .06), field.b);
    float off = max(q.x - X - 3.8, q.y - Y - 3.2), l = 0.0; bool track = off > 0.0; Surf s; s.f0 = vec3(.025); s.rough = .82; s.wrap = vec3(.25, .30, .12); s.sheen = .0; s.ao = .80 + .35 * smoothstep(.03, .16, lum); s.n = normalize(vec3(nm * .75 * fall(.05, .01, fw.y) + vec2(0, lean * .12), 1.0));
    if (track) { g = vec3(.055, .06, .068) * field.a; s.n = vec3(0, 0, 1); s.rough = .7; s.ao = 1.0; s.wrap = vec3(0); }
    else {
        l = box(p, vec2(0), vec2(X, Y), w); l = max(l, seg(p, vec2(0, -Y), vec2(0, Y), w)); l = max(l, ln(length(p) - 9.15, w)); l = max(l, 1.0 - smoothstep(.13 - w, .13 + w, length(p))); vec2 e = vec2(q.x, p.y); l = max(l, box(e, vec2(X - 8.25, 0), vec2(8.25, 20.16), w)); l = max(l, box(e, vec2(X - 2.75, 0), vec2(2.75, 9.16), w));
        float sp = length(e - vec2(X - 11.0, 0)); l = max(l, 1.0 - smoothstep(.13 - w, .13 + w, sp)); if (e.x < X - 16.5) l = max(l, ln(sp - 9.15, w)); if (q.x < X && q.y < Y) l = max(l, ln(length(q - vec2(X, Y)) - 1.0, w)); g = mix(g, vec3(.62, .66, .60) * (.75 + lum * 1.8), l * clamp(.55 + lum * 3.0, 0.0, .93)); }
    s.base = g; float shade = sunlight(vP, vec3(0, 0, 1)); float stand = uNight > .5 ? 1.0 : uStand.x > .5 ? fall(uStand.y + .8, uStand.y - .8, p.y + sin(p.x * .35) * .15) : 1.0;
    vec3 c = leaf(s, uSunD) * uSunC * min(shade, stand); if (uNight > .5) for (int i = 0; i < 3; i++) c += leaf(s, uL2D[i]) * uL2C[i]; vec3 up = skyDiffuse(vec3(0, 0, 1)); c += up * (s.base * s.ao + .035 * pow(1.0 - max(v.z, 0.0), 5.0)); /* grass is too rough to mirror anything, so the sky's average will do */ c = mix(c, vec3(1.0, .80, .25) * 1.2, ring(p, uMarkA, w) * .8); c = mix(c, vec3(1), ring(p, uMarkB, w) * .5); o = vec4(haze(c, vP), 1);
}
