layout(location = 0) in vec4 aSeat; layout(location = 1) in vec4 aWho; // seat: position, yaw; who: seed, column, row, side
uniform float uCheer; out vec3 vP; out vec2 vU; out float vK; out float vSeed;
void main() {
    vec2 c = vec2(gl_VertexID & 1, gl_VertexID >> 1); float h = fract(aWho.x * 7.31), t = uTime * (1.6 + 1.2 * h) + aWho.x * 3.0, ex = step(h, uCheer * 1.2), pose = floor(mod(t * .5, 2.0)); if (ex > .5) pose = 2.0 + floor(mod(uTime * (2.0 + 1.5 * h) + aWho.x, 2.0)); else if (h > .30) pose = 0.0;
    float hop = ex * max(0.0, sin(uTime * (5.0 + 3.0 * h) + aWho.x * 3.0)) * .22; vec3 p = aSeat.xyz + vec3(sin(t * .7) * .02, 0, hop - .05); vec3 to = normalize(vec3(uCam.xy - p.xy, 0)), r = vec3(-to.y, to.x, 0); float sc = .94 + .12 * fract(aWho.x * 3.7);
    // people on the side stands are seen from the side: a second set of pictures, mirrored for the other end
    float ang = atan(sin(aSeat.w - 1.5708 * 0.0), 1.0), side = step(.5, abs(sin(aSeat.w))), mir = side * step(0.0, sin(aSeat.w)); vP = p + (r * (c.x - .5) * 1.1 + vec3(0, 0, c.y * 2.2)) * sc; vP += to * .12;
    float cell = aWho.y + side * 32.0; vec2 g = vec2(mod(cell, 32.0), pose + side * 4.0); float x = mix(c.x, 1.0 - c.x, mix(step(.5, fract(aWho.x * 11.3)), mir, side)); vU = (g + vec2(mix(.02, .98, x), mix(.004, .996, c.y))) / vec2(32.0, 8.0); vK = aWho.z; vSeed = aWho.x; gl_Position = rows(uVP, vP);
}
