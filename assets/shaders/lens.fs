in vec2 vU; out vec4 o; uniform sampler2D uTex, uAO, uGlowT, uDepth; uniform vec4 uLens, uDof, uGrade; uniform float uCut; // uDof: focus distance, strength; uGrade: exposure, glow, vignette, flash
float z(vec2 u) { float d = textureLod(uDepth, u, 0.0).r * 2.0 - 1.0; return 2.0 * uLens.x * uLens.y / (uLens.y + uLens.x - d * (uLens.y - uLens.x)); }
float coc(float d) { return clamp(abs(d - uDof.x) / max(d, .1) * uDof.y * smoothstep(uDof.z, uDof.z * 2.0, abs(d - uDof.x)), 0.0, 1.0); }
// ACES film curve (Stephen Hill's fit)
vec3 film(vec3 c) { c = vec3(dot(c, vec3(.59719, .35458, .04823)), dot(c, vec3(.07600, .90834, .01566)), dot(c, vec3(.02840, .13383, .83777))); c = (c * (c + .0245786) - .000090537) / (c * (.983729 * c + .4329510) + .238081); return clamp(vec3(dot(c, vec3(1.60475, -.53108, -.07367)), dot(c, vec3(-.10208, 1.10813, -.00605)), dot(c, vec3(-.00327, -.07276, 1.07602))), 0.0, 1.0); }
void main() {
    vec4 t = texture(uTex, vU); vec3 c = t.rgb; vec2 px = 1.0 / vec2(textureSize(uTex, 0));
    if (uCut < .5) {
        float d = z(vU); if (uDof.y > .001) { float r = coc(d); vec3 s = c; float w = 1.0, a = fract(52.9829 * fract(dot(gl_FragCoord.xy, vec2(.06711, .00584)))) * 6.283; for (int i = 1; i < 40; i++) { float k = sqrt(float(i) / 40.0), f = a + float(i) * 2.39996; vec2 u = vU + vec2(cos(f), sin(f)) * k * 26.0 * px * vec2(textureSize(uTex, 0)).y / 1080.0; float q = coc(z(u)), dd = z(u), m = smoothstep(k - .15, k + .05, dd < d ? q : min(q, r)); s += min(textureLod(uTex, u, 0.0).rgb, vec3(12)) * m; w += m; } c = s / w; }
        else { vec3 b = (texture(uTex, vU + vec2(px.x, 0)).rgb + texture(uTex, vU - vec2(px.x, 0)).rgb + texture(uTex, vU + vec2(0, px.y)).rgb + texture(uTex, vU - vec2(0, px.y)).rgb) * .25; c = max(c + clamp((c - b) * .35, -.12 * c - .01, .12 * c + .01), 0.0); }
        c *= mix(1.0, texture(uAO, vU).r, .9); c += texture(uGlowT, vU).rgb * uGrade.y; vec2 q = vU - .5; c *= 1.0 - uGrade.z * dot(q, q) * 1.5;
    } else c /= max(t.a, .001);
    c = film(c * uGrade.x); c = pow(c, vec3(1.0 / 2.2)); float l = dot(c, vec3(.3, .6, .1)); c = mix(vec3(l), c, .96); c = mix(c, c * c * (3.0 - 2.0 * c), .22); /* a little less colour and a little more contrast, as television cameras are set */ c += (hash(gl_FragCoord.xy + fract(uTime) * 91.0) - .5) * .014; c = mix(c, vec3(1), uGrade.w); o = vec4(c, uCut < .5 ? 1.0 : t.a);
}
