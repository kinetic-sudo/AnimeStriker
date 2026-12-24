in vec3 vP, vN; in vec2 vU; in float vSeed; flat in int vS; out vec4 o;
uniform sampler2D texture0, texture1; uniform vec4 uPal[39], uKitA, uKitB, uGlowA, uGlowB; uniform float uCheer;
void main() {
    if (uPass > 1.5) { o = vec4(1); return; }
    vec3 c = uPal[vS].rgb, n = normalize(vN); bool night = uSky > 1.5; if (dot(n, uCam - vP) < 0.0) n = -n;
    if (vS == 38) { // goal net
        vec2 g = abs(fract(vU / .125) - .5), w = fwidth(vU / .125); float l = max(smoothstep(.5 - .07 - w.x, .5 - .02, g.x), smoothstep(.5 - .07 - w.y, .5 - .02, g.y)); o = vec4(mix(uShade, vec3(1), .8), min(.78, l * .8 + .05)); return; }
    if (vS == 37) { c = texture(texture0, vU).rgb; o = vec4(c * (night ? 1.0 : 1.02) * mix(vec3(1), uSunC, .6), 1); return; }
    if (vS == 26) { o = vec4(night ? vec3(1.0, .99, .92) : c * .95, 1); return; }
    if (vS == 27) { float t = fract((vP.x - vP.y * sign(vP.x)) * .045 - uTime * .12); vec3 k = mix(uKitA.rgb, uKitB.rgb, step(.5, t)); float e = smoothstep(.0, .02, abs(fract(t * 2.0) - .5) - .28); o = vec4(mix(k * .95 + .05, vec3(.06, .06, .14), e * .8), 1); return; }
    float roofShade = 1.0;
    if (vSeed >= 0.0) { // supporters: mostly club colours, some in whatever was clean
        float h = fract(vSeed * 13.7), side = smoothstep(-22.0, 22.0, vP.x + (fract(vSeed * 5.1) - .5) * 40.0);
        if (vS == 33) c = h < .62 ? mix(uKitA.rgb, uKitB.rgb, step(.5, side)) : h < .72 ? vec3(.95) : h < .80 ? vec3(.98, .85, .5) : h < .88 ? vec3(.35, .38, .55) : h < .94 ? vec3(.85, .45, .5) : vec3(.5, .72, .8);
        if (vS == 34) c *= mix(vec3(1), vec3(.62, .48, .42), step(.55, fract(vSeed * 9.1)) * fract(vSeed * 2.3));
        if (vS == 35) { float k = fract(vSeed * 21.3); c = k < .55 ? vec3(.17, .13, .18) : k < .75 ? vec3(.42, .27, .20) : k < .85 ? vec3(.85, .68, .38) : k < .93 ? vec3(.75, .32, .28) : vec3(.40, .50, .80); }
        roofShade = mix(1.0, .66, smoothstep(8.0, 22.0, vU.x));
    }
    if (vS == 20 || vS == 19) roofShade = mix(1.0, .62, smoothstep(10.0, 20.0, vP.z));
    if (vS == 21) c *= mix(1.0, .8, step(.5, fract((vP.x + vP.y) * .25)));
    float lit = smoothstep(.02, .10, dot(n, uSun)); if (vS == 29 || vS == 30 || vS == 31 || vS == 25) lit *= smoothstep(.3, .7, sunlight(texture1, vP, n));
    if (vS == 23 || vS == 24) lit *= .35;
    vec3 col = c * mix(uShade * (vSeed >= 0.0 ? 1.08 : 1.0), uSunC, lit * roofShade); if (night) col *= vSeed >= 0.0 ? .80 : .86;
    float d = length(vP - uCam); vec3 haze = uSky < .5 ? vec3(.62, .80, .97) : uSky < 1.5 ? vec3(.98, .66, .54) : vec3(.16, .17, .38); o = vec4(mix(col, haze, clamp((d - 45.0) / 240.0, 0.0, .38)), 1);
}
