// single blades of grass, only drawn for low cameras close to the turf
uniform vec4 uPatch; out vec3 vP, vN; out float vH, vL; // centre x, y, half size, blades across
void main() {
    int n = int(uPatch.w), id = gl_InstanceID; vec2 cell = vec2(id % n, id / n), g = floor(uPatch.xy / (2.0 * uPatch.z) * uPatch.w) + cell - uPatch.w * .5; float s = 2.0 * uPatch.z / uPatch.w; vec2 r = vec2(hash(g), hash(g + 7.7)); vec2 p = (g + r) * s; float h = .022 + .020 * hash(g + 3.1), a = hash(g + 1.3) * 6.283, k = float(gl_VertexID >> 1) * .5, x = float(gl_VertexID & 1) - .5;
    float st = smoothstep(-.05, .05, sin(p.x * PI / 5.5)) * 2.0 - 1.0; vec2 d = vec2(cos(a), sin(a)); float fade = smoothstep(uPatch.z, uPatch.z * .6, length(p - uPatch.xy)); vec2 bend = (d * .6 + vec2(0, st * .8)) * h * k * k; h *= fade; vP = vec3(p + vec2(-d.y, d.x) * x * .0055 * (1.0 - k) + bend, h * k); vN = normalize(vec3(d * .5, 1.0)); vH = k; vL = hash(g + 9.0); gl_Position = rows(uVP, vP);
}
