// Footballers: skin, eyes, hair and kit. Slots: 0 skin, 1 shirt, 2 collar, 3 cuff, 4 shorts, 5 sock, 6 boot, 7 sole, 8 glove, 9 eye, 10 brow, 11 lash, 12 teeth, 13 hair, 14 ball
in vec3 vP, vN, vB, vR; in vec2 vU; in float vM; flat in int vS; out vec4 o;
uniform sampler2D uTex, uCloth, uText; uniform vec4 uKit, uTrim, uShorts, uSock, uBoot, uHair, uIris, uSkin, uNum; uniform float uEncode, uLong, uDesign, uWet, uFan, uCover, uBeard; // uNum: tens, units, name row, club
float word(vec2 p, vec2 c, vec2 half_, vec4 box) { vec2 q = (p - c) / half_ * .5 + .5; if (q.x < 0.0 || q.x > 1.0 || q.y < 0.0 || q.y > 1.0) return 0.0; return texture(uText, vec2(mix(box.x, box.z, q.x), mix(box.w, box.y, q.y))).r; }
float digit(vec2 p, vec2 c, vec2 h, float d) { return d < -.5 ? 0.0 : word(p, c, h, vec4(d * .1, .8, (d + 1.0) * .1, 1.0)); }
float number(vec2 p, vec2 c, float h) { vec2 k = vec2(h * .34, h * .5); return uNum.x < -.5 ? digit(p, c, k, uNum.y) : max(digit(p, c - vec2(h * .30, 0), k, uNum.x), digit(p, c + vec2(h * .30, 0), k, uNum.y)); }
// how far along the upper arm (or, for long sleeves, the forearm) a point lies; joint positions of the rest pose
float sleeve(vec3 b) { vec3 p = vec3(b.x, abs(b.y), b.z), a = uLong > .5 ? vec3(.02, .409, 1.322) : vec3(.019, .22, 1.537), d = (uLong > .5 ? vec3(.23, .556, 1.181) : vec3(.02, .409, 1.322)) - a; return dot(p - a, d) / dot(d, d); }
float edge(float d) { float w = max(fwidth(d), 1e-5); return clamp(d / w + .5, 0.0, 1.0); }
vec3 shirt(vec3 b, vec3 r) {
    vec3 k = uKit.rgb, t = uTrim.rgb; float side = smoothstep(.13, .16, abs(b.y)) * smoothstep(1.44, 1.38, b.z), d = uDesign; float arm = smoothstep(.20, .23, abs(b.y)) * smoothstep(1.30, 1.40, b.z);
    if (d < .5) k *= 1.0 - .16 * smoothstep(.45, .55, abs(fract((b.z + b.y * .5) * 9.0) - .5) * 2.0) * (1.0 - arm); // tone-on-tone bands
    else if (d < 1.5) k = mix(k, t, smoothstep(.47, .53, abs(fract(b.y * 9.0 + .5) - .5) * 2.0) * (1.0 - arm) * step(abs(b.y), .21)); // stripes
    else if (d < 2.5) { float s = b.z - 1.27 + (r.x > 0.0 ? 1.0 : -1.0) * b.y * 1.1; k = mix(k, t, smoothstep(.062, .056, abs(s)) * (1.0 - arm)); } // sash
    else if (d < 3.5) k = mix(k, t, smoothstep(.022, .019, abs(b.z - 1.225)) + smoothstep(.010, .007, abs(b.z - 1.185))); // chest band
    else if (d < 4.5) k *= .72 + .75 * smoothstep(.95, 1.55, b.z); // fade
    else k = mix(k, k * .62, step(0.0, b.y) * (1.0 - arm)); // halves
    return mix(k, t, side * (d > 2.5 && d < 3.5 ? 0.0 : .92) * step(1.5, abs(d - 1.0) + 1.0));
}
void main() {
    vec3 n = normalize(vN), gn = n, v = normalize(uCam - vP); float dist = length(uCam - vP), px = dist * uPx; if (!gl_FrontFacing) n = gn = -n;
    Surf s; s.n = n; s.f0 = vec3(.04); s.rough = .7; s.ao = 1.0; s.wrap = vec3(0); s.sheen = 0.0; float a = 1.0, tr = 0.0; float near = smoothstep(.004, .0006, px);
    if (vS == 0) {
        vec3 c = lin(texture(uTex, vU).rgb); float l = dot(c, vec3(.33)), lx = dot(lin(textureLod(uTex, vU, 3.5).rgb), vec3(.33)); c = mix(c, c * uSkin.rgb, uSkin.a);
        // cropped hair is painted on the scalp, stubble on the jaw
        float sc = smoothstep(.25, .80, vM + (noise(vB.yz * 420.0) - .5) * .55 * near * step(.02, vM)); vec3 hc = uHair.rgb * (.35 + .5 * noise(vB.yz * vec2(900, 500)) * near + .25 * (1.0 - near)); c = mix(c, hc, sc * uHair.a);
        float jaw = smoothstep(1.735, 1.705, vB.z + .25 * vB.x - .03) * smoothstep(1.60, 1.625, vB.z) * smoothstep(-.01, .05, vB.x) ; c = mix(c, uHair.rgb * .35, uBeard * jaw * (.35 + .65 * noise(vB.yz * 1400.0)));
        float h = l / max(lx, .02); vec2 g = vec2(dFdx(h), dFdy(h)); s.n = normalize(n - (g.x * dFdx(vP) + g.y * dFdy(vP)) / max(dot(dFdx(vP), dFdx(vP)), 1e-12) * .00035 * near); float pore = noise(vU * 2600.0); s.n = normalize(s.n + (vec3(noise(vU * 1900.0), noise(vU * 1900.0 + 31.0), pore) - .5) * .16 * near * (1.0 - sc));
        s.base = c; s.f0 = vec3(.028); s.rough = mix(.52, .36, uWet * (.4 + .6 * noise(vB.zy * 22.0))) + .06 * (pore - .5) * near; s.rough = mix(s.rough, .72, sc); s.wrap = vec3(.22, .11, .08) * (1.0 - sc);
        s.ao = mix(1.0, .55, smoothstep(1.66, 1.60, vB.z) * step(1.5, vB.z) * step(abs(vB.y), .12)); // under the chin and collar
        if (uFan > .5 && vB.z < .95) { s.base = mix(vec3(.02, .03, .07), vec3(.05), step(.5, fract(uNum.w * 3.7))); s.wrap = vec3(0); s.rough = .9; }
    } else if (vS <= 5) {
        bool front = vR.x > 0.0; vec2 uv = vS == 5 ? vec2(atan(vR.y, vR.x) * .06, vB.z) : abs(vR.y) > .75 ? vB.xz : vB.yz; vec3 c = vS == 4 ? uShorts.rgb : uSock.rgb; s.rough = .78; s.sheen = .5;
        if (vS == 1) {
            c = shirt(vB, vR); float L = dot(uKit.rgb, vec3(.3, .6, .1)), Lt = dot(uTrim.rgb, vec3(.3, .6, .1)); vec3 ink = uDesign > .5 && uDesign < 1.5 ? vec3(.9) : abs(L - Lt) > .12 ? uTrim.rgb : L > .3 ? vec3(.02) : vec3(.9); vec2 p = vec2(front ? vB.y : -vB.y, vB.z); float m = 0.0;
            if (uFan < .5) { if (front) { m = word(p, vec2(0, 1.335), vec2(.125, .031), vec4(0, .55 + uNum.w * .0416, .5, .5916 + uNum.w * .0416)); m = max(m, number(p, vec2(0, 1.235), .085)); } else { float col = step(33.0, uNum.z), row = uNum.z - col * 33.0; m = word(p, vec2(0, 1.505), vec2(.165, .030), vec4(col * .5, row / 60.0, col * .5 + .5, (row + 1.0) / 60.0)); m = max(m, number(p, vec2(0, 1.325), .245)); } }
            float col = edge(vB.z + .67 * vB.x - 1.641) * step(abs(vB.y), .125) * step(1.52, vB.z), cu = edge(sleeve(vB) - (uLong > .5 ? .84 : .745)) * step(uLong > .5 ? .4 : .26, abs(vB.y)); c = mix(c, uTrim.rgb * (.86 + .14 * step(.35, fract((vB.z + .67 * vB.x) * 330.0))), max(col, cu));
            if (abs(vB.y) > .2) m = 0.0; c = mix(c, ink, m * .96); s.rough -= .22 * m;
            if (front && uFan < .5) { vec2 q = (p - vec2(.088, 1.43)) / vec2(.026, .031); float sh = max(abs(q.x) - .82, abs(q.y - .15 * abs(q.x)) - .9 + .55 * q.x * q.x * step(q.y, 0.0)); float in_ = smoothstep(.10, .0, sh); c = mix(c, mix(uTrim.rgb, vec3(.75, .55, .18), .6), in_); c = mix(c, uKit.rgb * .8, smoothstep(.0, -.10, sh + .16)); }
        }
        if (vS == 4) { float st = smoothstep(.026, .023, abs(vB.x + .005)) * step(.13, abs(vB.y)); c = mix(c, uTrim.rgb == uShorts.rgb ? uKit.rgb : mix(uTrim.rgb, uKit.rgb, step(.75, dot(uTrim.rgb, vec3(.33)))), st * .9); if (vR.x > 0.0) c = mix(c, uKit.rgb, number(vec2(vB.y, vB.z), vec2(-.15, .735), .06) * step(.1, distance(uKit.rgb, uShorts.rgb))); }
        if (vS == 5) { c = mix(c, uTrim.rgb, smoothstep(.0085, .0065, abs(abs(vB.z - .468) - .013))); s.n = normalize(s.n + dFdx(vP) * 0.0 + vec3(-vR.y, vR.x, 0) * sin(atan(vR.y, vR.x) * 70.0) * .25 * near); s.rough = .9; }
        if (uFan > .5 && vS >= 4) c = mix(vec3(.02, .03, .07), vec3(.05), step(.5, fract(uNum.w * 3.7)));
        vec2 w = texture(uCloth, uv * 16.0).xy * 2.0 - 1.0; s.n = bump(s.n, vP, uv, w, .35 * near); s.base = c * (.93 + .07 * near * texture(uCloth, uv * 16.0).z); s.wrap = vec3(.06); s.f0 = vec3(.03);
        // soft creases, stronger where the cloth hangs loose
        if (vS == 1 || vS == 4) { vec2 q = vec2(uv.x * 7.0 + uv.y * 2.0, uv.y * 4.5 + abs(uv.x) * 5.0); float f = .7 * noise(q + 3.0) + .3 * noise(q * 2.1 + 11.0), k = smoothstep(.02, .004, px); vec3 dx = dFdx(vP), dy = dFdy(vP), a1 = cross(dy, n), b1 = cross(n, dx); float det = dot(dx, a1); s.n = normalize(s.n - (a1 * dFdx(f) + b1 * dFdy(f)) / (abs(det) + 1e-12) * sign(det) * .016 * k); s.base *= mix(1.0, .88 + .24 * f, k); }
        s.ao = vS == 4 ? mix(1.0, .55, smoothstep(.86, .95, vB.z)) : vS == 1 ? mix(1.0, .72, smoothstep(.17, .24, abs(vB.y)) * smoothstep(1.46, 1.34, vB.z)) : 1.0; if (!gl_FrontFacing) { s.base *= .35; s.ao = .4; }
    } else if (vS == 6 || vS == 7) {
        float so = 1.0 - edge(vB.z - .0205);
        float hx = vB.x + .005; vec3 c = uBoot.rgb; float sw = smoothstep(.006, .003, abs(vB.z - .035 - .35 * (hx - .02) + 2.4 * (hx - .06) * (hx - .06))) * step(.03, hx) * step(hx, .15); c = mix(c, uBoot.a > .5 ? vec3(.9) : vec3(.02), sw); float lace = step(.055, vB.z) * step(.03, hx) * step(hx, .13) * step(.55, vR.z); c = mix(c, vec3(.85), lace * step(.5, fract(hx * 90.0)) * near); if (vB.z > .098) c *= .4;
        s.base = mix(c, mix(uBoot.rgb * .5, vec3(.5), .4), so); s.rough = mix(.32, .4, so); s.f0 = vec3(.05); s.n = normalize(s.n + (vec3(noise(vB.xy * 800.0), noise(vB.xz * 800.0), 0) - vec3(.5, .5, 0)) * .15 * near);
    } else if (vS == 8) { s.base = mix(vec3(.75), uTrim.rgb, smoothstep(-.2, .2, vR.z) * .8); s.rough = .85; }
    else if (vS == 9) { vec4 t9 = texture(uTex, vU); if (t9.a < .55) discard; vec3 c = lin(t9.rgb); vec2 e = fract(vU * 2.0); float iris = smoothstep(.02, .10, c.r - c.b) * smoothstep(.55, .4, c.g); c = mix(c * .82, uIris.rgb * (.25 + 1.6 * c.r), iris * uIris.a); s.base = c; s.rough = .06; s.f0 = vec3(.035); s.wrap = vec3(.1); s.ao = .62; }
    else if (vS == 10 || vS == 11) { vec4 t = texture(uTex, vU); a = t.a * (vS == 10 ? 1.0 : .9); s.base = vS == 11 ? vec3(.012) : uHair.rgb * .45; s.rough = .8; }
    else if (vS == 12) { float in_ = smoothstep(.105, .150, vB.x); s.base = lin(texture(uTex, vU).rgb) * mix(vec3(.10, .05, .05), vec3(1.15), in_); s.rough = .45; s.ao = .15 + .7 * in_; s.wrap = vec3(.3 * in_); }
    else if (vS == 13) {
        vec4 t = texture(uTex, vU); a = t.a; float l = dot(t.rgb, vec3(.35, .5, .15)), m = dot(textureLod(uTex, vU, 5.0).rgb, vec3(.35, .5, .15)); s.base = uHair.rgb * (.25 + .85 * pow(clamp(l / max(m, .06), 0.0, 2.0), 1.6)) * (.75 + .5 * noise(vec2(vU.x * 420.0, vU.y * 9.0)) * near + .25 * (1.0 - near)); s.rough = .72; s.f0 = vec3(.022); s.ao = .7; s.wrap = vec3(.2);
        vec3 T = normalize(dFdx(vP) * dFdy(vU.x) - dFdy(vP) * dFdx(vU.x) + 1e-9); T = normalize(T - n * dot(T, n)); vec3 h = normalize(v + uSunD); float th = dot(T, h), sp = pow(max(1.0 - th * th, 0.0), 40.0); tr = sp * max(dot(n, uSunD) + .2, 0.0) * .13 * (.4 + l) * (.4 + 1.2 * noise(vec2(vU.x * 420.0, vU.y * 9.0)));
        if (uCover > .5) a = smoothstep(.25, .6, a);
    } else { // ball: white panels with a dark, curved pattern and thin seams
        vec3 q = normalize(vB); const float g = 1.618; float d1 = -1.0, d2 = -1.0; vec3 bn = q; vec3 ic[6] = vec3[6](vec3(0, 1, g), vec3(0, -1, g), vec3(1, g, 0), vec3(-1, g, 0), vec3(g, 0, 1), vec3(-g, 0, 1)); for (int i = 0; i < 6; i++) { vec3 c = normalize(ic[i]) * sign(dot(q, ic[i])); float d = dot(q, c); if (d > d1) { d2 = d1; d1 = d; bn = c; } else if (d > d2) d2 = d; }
        float seam = smoothstep(.0, .012, d1 - d2), pat = smoothstep(.945, .955, d1); vec3 star = cross(bn, q); s.base = mix(vec3(.82), uKit.rgb, smoothstep(.02, .0, abs(d1 - .90 - .03 * sin(atan(star.y, star.x + .001) * 3.0))) * .9); s.base = mix(s.base, vec3(.025), pat); s.base *= mix(.35, 1.0, seam); s.rough = .38; s.f0 = vec3(.045);
    }
    if (a < .03) discard; float shade = sunlight(vP, gn); vec3 c = light(s, vP, gn, shade) + uSunC * shade * tr * uHair.rgb * 3.0; c = haze(c, vP); if (uEncode > .5) c = sqrt(clamp(c / 3.0, 0.0, 1.0)); if (vS == 13 && uCover < .5) a = clamp((a - .4) / max(fwidth(a), .02) + .5, 0.0, 1.0); o = vec4(c, vS >= 10 && vS != 12 && vS != 14 ? a : 1.0);
}
