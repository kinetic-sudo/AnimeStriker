in vec3 vP; out vec4 o; uniform sampler2D texture0, texture1;
void main() {
    vec3 d = normalize(vP); float h = max(d.z, 0.0); vec3 top = uSky < .5 ? vec3(.10, .40, .88) : uSky < 1.5 ? vec3(.30, .24, .62) : vec3(.03, .04, .18), bot = uSky < .5 ? vec3(.68, .90, 1.0) : uSky < 1.5 ? vec3(1.0, .64, .42) : vec3(.22, .22, .48); vec3 c = mix(bot, top, pow(smoothstep(0.0, .62, h), .7));
    if (uSky > 1.5) { vec2 g = vec2(atan(d.x, d.y) * 90.0, d.z * 90.0); vec2 i = floor(g); float k = hash(i); vec2 r = fract(g) - .5 - (vec2(hash(i + 7.0), hash(i + 3.0)) - .5) * .6; c += step(.93, k) * smoothstep(.09, .0, length(r)) * (.5 + .5 * sin(uTime * 2.0 + k * 90.0)); }
    // painted cumulus: a hard sunlit edge above, a soft blue belly below
    vec2 u = d.xy / (h + .16) * 1.25 + vec2(uTime * .006, 0); float n = fbm(u * 1.3 + 3.0), n2 = fbm(u * 1.3 + 3.0 + normalize(uSun.xy) * .10); float m = smoothstep(.52, .56, n) * smoothstep(.015, .10, h); vec3 li = uSky < .5 ? vec3(1) : uSky < 1.5 ? vec3(1.0, .82, .68) : vec3(.36, .37, .62), da = uSky < .5 ? vec3(.74, .84, .97) : uSky < 1.5 ? vec3(.80, .48, .56) : vec3(.18, .19, .40);
    c = mix(c, mix(da, li, smoothstep(-.03, .05, n - n2 + .02)), m * .95); if (uSky > .5 && uSky < 1.5) c += vec3(1.0, .7, .35) * pow(max(dot(d, normalize(vec3(.5, 1.0, .10))), 0.0), 60.0) * .8;
    o = vec4(c, 1);
}
