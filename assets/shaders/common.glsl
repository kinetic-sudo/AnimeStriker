// Shared by every shader. Positions use the match's axes: x along the pitch, y away from the camera, z up. Colours are linear light.
uniform vec4 uVP[4], uLP[4]; uniform vec3 uCam, uSunD, uSunC; uniform float uTime, uSky, uPx;
const float PI = 3.14159265;
vec4 rows(vec4 m[4], vec3 p) { vec4 q = vec4(p, 1.0); return vec4(dot(m[0], q), dot(m[1], q), dot(m[2], q), dot(m[3], q)); }
float fall(float hi, float lo, float x) { return 1.0 - smoothstep(lo, hi, x); } // 1 below lo, 0 above hi
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p) { float a = .5, s = 0.0; for (int i = 0; i < 4; i++) { s += a * noise(p); p = p * 2.03 + 17.1; a *= .5; } return s; }
vec3 lin(vec3 c) { return c * c * (c * .305306 + .682171) + c * .012523; }
