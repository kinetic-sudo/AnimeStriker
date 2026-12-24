layout(location = 0) in vec3 aP; layout(location = 1) in vec4 aN; layout(location = 2) in vec2 aU; layout(location = 3) in vec4 aA; layout(location = 4) in vec4 aB; layout(location = 5) in ivec4 aI; layout(location = 6) in vec4 aW;
uniform vec4 uBone[63]; uniform vec3 uFace; uniform float uDepthOnly; // face: joy, effort, blink
out vec3 vP, vN, vB, vR; out vec2 vU; out float vM; flat out int vS;
void main() {
    int slot = int(aA.w * 32767.0 + .5); vec3 q = aP + aA.xyz * .12 * uFace.x + aB.xyz * .12 * uFace.y; vec4 r0 = vec4(0), r1 = vec4(0), r2 = vec4(0); for (int i = 0; i < 4; i++) { int b = aI[i] * 3; r0 += uBone[b] * aW[i]; r1 += uBone[b + 1] * aW[i]; r2 += uBone[b + 2] * aW[i]; }
    vec4 p = vec4(q, 1.0); vP = vec3(dot(r0, p), dot(r1, p), dot(r2, p)); vN = vec3(dot(r0.xyz, aN.xyz), dot(r1.xyz, aN.xyz), dot(r2.xyz, aN.xyz)); vB = aP; vR = aN.xyz; vU = slot == 0 ? vec2(aU.x, 1.0 - aU.y) : aU; vM = aN.w; vS = slot; gl_Position = uDepthOnly > .5 ? rows(uLP, vP) : rows(uVP, vP);
}
