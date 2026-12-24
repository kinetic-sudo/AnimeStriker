in vec3 vertexPosition; in vec3 vertexNormal; in vec2 vertexTexCoord2; in mat4 instanceTransform;
uniform float uCheer; out vec3 vP, vN; out vec2 vU; out float vSeed; flat out int vS;
void main() {
    vec4 a = instanceTransform[0], b = instanceTransform[1]; float h = fract(b.x * 7.31), hop = max(0.0, sin(uTime * (5.0 + 4.0 * h) + b.x * 3.0)) * (.03 + uCheer * .42);
    float sway = sin(uTime * 1.7 + b.x) * .05 * (.5 + uCheer); float c = cos(a.w + sway), s = sin(a.w + sway); mat2 r = mat2(c, s, -s, c); vec3 p = vertexPosition * (1.12 + .16 * fract(b.x * 3.7)); if (b.z > .5 && p.z > .6) p.x += sin(uTime * 6.0 + b.x) * .08 * (p.z - .6) * (1.0 + 2.0 * uCheer);
    vP = vec3(r * p.xy, p.z + hop) + a.xyz; vN = vec3(r * vertexNormal.xy, vertexNormal.z); vS = int(vertexTexCoord2.y + .5); vSeed = b.x; vU = vec2(b.y, p.z); gl_Position = rows(uVP, vP);
}
