// Shared by every shader. Positions use the match's axes: x along the pitch, y away from the camera, z up.
uniform vec4 uVP[4]; uniform vec4 uLP[4]; uniform vec3 uSun, uSunC, uShade, uCam; uniform float uTime, uSky, uPass;
vec4 rows(vec4 m[4], vec3 p) { vec4 q = vec4(p, 1.0); return vec4(dot(m[0], q), dot(m[1], q), dot(m[2], q), dot(m[3], q)); }
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { float a = .5, s = 0.0; for (int i = 0; i < 5; i++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= .5; } return s; }
// 1 = in the sun, 0 = in shadow
float sunlight(sampler2D map, vec3 p, vec3 n) {
    vec3 q = rows(uLP, p + n * .03).xyz * .5 + .5; if (q.x < .01 || q.x > .99 || q.y < .01 || q.y > .99) return 1.0;
    float s = 0.0, t = 1.1 / 4096.0; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) s += step(q.z - .0006, texture(map, q.xy + vec2(x, y) * t).r); return s / 9.0;
}
