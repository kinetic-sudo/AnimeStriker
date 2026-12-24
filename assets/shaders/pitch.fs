in vec3 vP; out vec4 o; uniform sampler2D texture0, texture1; uniform vec4 uMarkA, uMarkB;
const float X = 50.0, Y = 32.0, HW = .06;
float ln(float d, float w) { return 1.0 - smoothstep(HW - w, HW + w, abs(d)); }
float seg(vec2 p, vec2 a, vec2 b, float w) { vec2 q = p - a, d = b - a; float h = clamp(dot(q, d) / dot(d, d), 0.0, 1.0); return ln(length(q - d * h), w); }
float box(vec2 p, vec2 c, vec2 h, float w) { vec2 d = abs(p - c) - h; return ln(length(max(d, 0.0)) + min(max(d.x, d.y), 0.0), w); }
float ring(vec2 p, vec4 m, float w) { return m.w < .5 ? 0.0 : 1.0 - smoothstep(.05 - w, .05 + w, abs(length(p - m.xy) - m.z)); }
void main() {
    vec2 p = vP.xy, fw = fwidth(p); float w = max(max(fw.x, fw.y) * .7, .008), dist = length(vP - uCam); bool night = uSky > 1.5;
    // mown stripes along and across, worn patches, then blades that fade out before they can shimmer
    float a = smoothstep(-.04, .04, sin(p.x * 3.14159 / 5.0)), b = smoothstep(-.05, .05, sin((p.y + 4.0) * 3.14159 / 8.0));
    vec3 g = mix(vec3(.235, .520, .170), vec3(.330, .625, .215), a * .75 + b * .25); g *= .93 + .14 * (noise(p * .3) * .65 + noise(p * .9) * .35);
    vec2 wear = vec2((abs(p.x) - 45.5) / 5.0, p.y / 5.0); g = mix(g, vec3(.50, .56, .27), .30 * exp(-dot(wear, wear)) * noise(p * 3.0));
    float f1 = 1.0 - smoothstep(.02, .10, fw.y), f2 = 1.0 - smoothstep(.08, .35, fw.y), blade = noise(vec2(p.x * 46.0, p.y * 17.0)) * .6 + noise(vec2(p.x * 90.0 + p.y * 9.0, p.y * 30.0)) * .4;
    g *= 1.0 + (blade - .5) * .55 * f1; g *= 1.0 + (noise(p * vec2(7.0, 3.6)) - .5) * .20 * f2; g += vec3(.10, .12, .02) * smoothstep(.72, .88, blade) * f1;
    vec2 q = abs(p); float off = max(q.x - X - 3.8, q.y - Y - 3.2); if (off > 0.0) { vec3 tr = vec3(.33, .37, .47) * (.95 + .1 * noise(p * 9.0)); g = mix(g, tr, smoothstep(0.0, .06, off)); }
    // the laws of the game, in white paint
    float l = box(p, vec2(0), vec2(X, Y), w); if (off < 0.0) { l = max(l, seg(p, vec2(0, -Y), vec2(0, Y), w)); l = max(l, ln(length(p) - 9.15, w)); l = max(l, 1.0 - smoothstep(.16 - w, .16 + w, length(p)));
        vec2 e = vec2(q.x, p.y); l = max(l, box(e, vec2(X - 8.25, 0), vec2(8.25, 20.16), w)); l = max(l, box(e, vec2(X - 2.75, 0), vec2(2.75, 9.16), w)); float sp = length(e - vec2(X - 11.0, 0)); l = max(l, 1.0 - smoothstep(.16 - w, .16 + w, sp)); if (e.x < X - 16.5) l = max(l, ln(sp - 9.15, w)); if (q.x < X && q.y < Y) l = max(l, ln(length(q - vec2(X, Y)) - 1.0, w)); }
    g = mix(g, vec3(.96, .98, .94) * (.94 + .10 * blade * f1), l * .93);
    float s = sunlight(texture1, vec3(p, 0.0), vec3(0, 0, 1)); vec3 sh = mix(uShade, vec3(.52, .62, .72), uSky < .5 ? .75 : .0); float stand = night ? 1.0 : smoothstep(38.6, 36.8, p.y + sin(p.x * .7) * .05);
    vec3 c = g * mix(sh, uSunC, min(s, stand)); if (night) c *= .92 + .16 * exp(-dot(p, p) * .0006);
    c = mix(c, vec3(1.0, .82, .22), ring(p, uMarkA, w) * .95); c = mix(c, vec3(1), ring(p, uMarkB, w) * .7);
    vec3 haze = uSky < .5 ? vec3(.70, .88, .80) : uSky < 1.5 ? vec3(.98, .70, .50) : vec3(.14, .22, .34); o = vec4(mix(c, haze, clamp((dist - 40.0) / 260.0, 0.0, .28)), 1);
}
