in vec3 vP, vN; in vec2 vU; flat in int vS; out vec4 o; uniform sampler2D uTex; uniform vec4 uPal[39], uKitA, uKitB; uniform float uDepthOnly;
void main() {
    if (uDepthOnly > .5) { o = vec4(1); return; }
    vec3 n = normalize(vN), v = uCam - vP; if (dot(n, v) < 0.0) n = -n; Surf s; s.n = n; s.base = lin(uPal[vS].rgb); s.f0 = vec3(.04); s.rough = .75; s.ao = 1.0; s.wrap = vec3(0); s.sheen = 0.0; float px = length(v) * uPx, shade = 1.0;
    if (vS == 38) { vec2 g = abs(fract(vU / .12) - .5), w = fwidth(vU / .12); float l = max(smoothstep(.5 - .035 - w.x, .5 - .01, g.x) * min(1.0, .06 / w.x), smoothstep(.5 - .035 - w.y, .5 - .01, g.y) * min(1.0, .06 / w.y)); o = vec4(haze(vec3(.75) * (skyDiffuse(vec3(0, 0, 1)) + uSunC * .12), vP), clamp(l * .75 + .02, 0.0, .8)); return; }
    if (vS == 37) { vec3 c = lin(texture(uTex, vU).rgb); vec2 g = fract(vP.xy * 60.0); o = vec4(haze(c * (uNight > .5 ? 1.7 : uSky > .5 ? 1.5 : 2.2), vP), 1); return; } // LED boards
    if (vS == 27) { float t = fract((vP.x - vP.y * sign(vP.x)) * .02 - uTime * .04); vec3 k = mix(lin(uKitA.rgb), lin(uKitB.rgb), smoothstep(.48, .52, t)); o = vec4(haze(k * 1.1 + .02, vP), 1); return; }
    if (vS == 26) { o = vec4(uNight > .5 ? vec3(26.0, 27.0, 30.0) : vec3(.9), 1); return; }
    float grime = fbm(vec2(vP.x + vP.y, vP.z) * .9) * .6 + fbm(vec2(vP.x - vP.y, vP.z * .25) * 3.0) * .4; if (vS <= 25 && vS >= 19) s.base *= .72 + .5 * grime;
    float roof = 1.0; if (vS == 19 || vS == 20 || vS == 21 || vS == 32) { float up = smoothstep(6.0, 21.0, vP.z); roof = mix(.85, .32, up); s.ao = roof; } // deep under the roof it is dim
    if (vS == 23 || vS == 24) { s.ao = .45; roof = .2; s.rough = .5; }
    if (vS == 19) { s.rough = .9; float j = smoothstep(.02, .0, abs(fract(vP.z / 1.2) - .5) * 1.2 - .58); s.base *= 1.0 - .25 * j * step(px, .05); }
    if (vS == 20) s.base *= .75 + .25 * smoothstep(.0, .2, fract(vP.z * 2.1));
    if (vS == 21) { float p = smoothstep(.01 + px, .0, abs(fract((vP.x + vP.y) / 2.4) - .5) * 2.4 - 1.18); s.base *= mix(1.0, .6, 0.0) * (1.0 - .35 * p); s.rough = .45; }
    if (vS == 22 || vS == 28 || vS == 29 || vS == 31) { s.rough = .35; s.f0 = vec3(.06); } if (vS == 25) { s.base *= .25; s.rough = .08; s.f0 = vec3(.08); }
    if (vS == 28 || vS == 24) { s.f0 = vec3(.35); s.base *= .5; }
    shade = vS == 29 || vS == 30 || vS == 31 || vS == 25 || vS == 32 ? sunlight(vP, n) : 1.0; if (vP.y > 38.0 && uSunD.y < 0.0 && vS != 23) shade *= smoothstep(15.0, 11.0, vP.z - (vP.y - 38.0) * .35);
    o = vec4(haze(light(s, vP, n, shade * roof), vP), 1);
}
