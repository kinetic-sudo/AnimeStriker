in vec3 vP, vN, vB; in float vLip; flat in int vS; out vec4 o;
uniform sampler2D texture0, texture1; uniform vec4 uPal[19]; uniform vec4 uNum, uGlow;
// squad number, printed on the shirt with the digit strip
float lod; float digit(vec2 u, float d) { if (d < 0.0 || u.x < 0.0 || u.x > 1.0 || u.y < 0.0 || u.y > 1.0) return 0.0; return textureLod(texture0, vec2((d + .14 + u.x * .72) / 10.0, u.y), lod).r; }
float number(vec2 p, float h) { p /= h; p.y = .5 - p.y; if (uNum.x < 0.0) return digit(vec2(p.x / .66 + .5, p.y), uNum.y); return max(digit(vec2((p.x + .60) / .60, p.y), uNum.x), digit(vec2(p.x / .60, p.y), uNum.y)); }
void main() {
    vec3 c = uPal[vS].rgb;
    if (uPass > 1.5) { o = vec4(1); return; }
    if (uPass > .5) { o = vec4(mix(c * .28, vec3(.10, .07, .17), .45) * (uSky > 1.5 ? .7 : 1.0), 1); return; }
    lod = log2(max(length(fwidth(vB)) * 420.0, 1.0));
    vec3 n = normalize(vN), v = normalize(uCam - vP);
    if (vS == 14 && vLip > .70) c = vec3(.98);
    if (vS == 1) {
        vec3 trim = uPal[2].rgb; float el = uNum.z; bool back = vB.x < 0.0; float torso = step(abs(vB.y), .2);
        if (uNum.w < .5) { // each club has its own shirt
            if (el < .5) c = mix(c, trim, smoothstep(.004, 0.0, abs(vB.z - 1.36 + abs(vB.y) * .55) - .022) * torso * (back ? 0.0 : 1.0));
            else if (el < 1.5) c = mix(c, c * .62, step(.5, fract(vB.y * 9.0 + .5)) * torso);
            else if (el < 2.5) c = mix(c, trim, smoothstep(.004, 0.0, abs(vB.y - (vB.z - 1.22) * .55 - .02 * sign(fract(vB.z * 9.0) - .5)) - .026) * torso);
            else if (el < 3.5) c = mix(c, trim, .85 * smoothstep(1.16, .95, vB.z + .03 * abs(fract(vB.y * 14.0) - .5)) * torso);
            else if (el < 4.5) c = mix(c, uPal[16].rgb, .55 * smoothstep(.006, 0.0, abs(length(vec2(vB.y, vB.z - 1.27)) - .13) - .008) * torso * (back ? 0.0 : 1.0));
            else c = mix(c, trim, smoothstep(.004, 0.0, abs(vB.z - 1.30 + sin(vB.y * 32.0) * .014) - .02) * torso);
        }
        float lum = dot(uPal[1].rgb, vec3(.3, .59, .11)); vec3 ink = lum > .62 ? vec3(.12, .10, .26) : vec3(1);
        if (back && abs(vB.y) < .17) c = mix(c, ink, number(vec2(-vB.y, vB.z - 1.27), .23)); else if (!back) c = mix(c, ink, number(vec2(vB.y + .075, vB.z - 1.36), .075));
    }
    float nl = dot(n, uSun), s = sunlight(texture1, vP, n);
    float lit = smoothstep(.02, .09, nl) * smoothstep(.35, .65, s), deep = smoothstep(-.35, -.45, nl);
    if (vS >= 10 && vS <= 14) lit = max(lit, .65); // eyes stay readable
    vec3 shade = mix(uShade, uShade * vec3(1.18, .95, .92), (vS == 0 || vS == 5 || vS == 6) ? 1.0 : 0.0);
    vec3 col = c * mix(shade * mix(1.0, .86, deep), uSunC, lit);
    float rim = pow(1.0 - max(dot(n, v), 0.0), 3.5); col += rim * lit * .30 * mix(c, vec3(1), .5) + rim * .10 * uShade;
    if (vS == 9) { // the zigzag halo of light that anime hair has
        vec3 h = vB - vec3(0, 0, 1.764); float len = length(h), az = atan(h.y, h.x), zig = abs(fract(az * 3.4) - .5) * 2.0, e = h.z / len; float band = smoothstep(.60 + zig * .05, .615 + zig * .05, e) * smoothstep(.735 - zig * .06, .72 - zig * .06, e);
        col += band * lit * .30 * mix(c, vec3(1), .55) * step(.22, hash(vec2(floor(az * 3.4 + .5), 2.0))) * smoothstep(.30, .24, len);
    }
    if (vS == 7 || vS == 17) col += lit * smoothstep(.95, .97, dot(n, normalize(v + uSun))) * .35;
    col += uGlow.rgb * uGlow.a * (rim * 1.5 + .12);
    o = vec4(col, 1);
}
