layout(location = 0) in vec3 aP; layout(location = 1) in vec4 aN; layout(location = 2) in vec2 aU; layout(location = 3) in vec4 aA;
uniform vec4 uAt, uBulge; uniform float uDepthOnly; out vec3 vP, vN; out vec2 vU; flat out int vS;
void main() {
    vS = int(aA.w * 32767.0 + .5); float c = cos(uAt.w), s = sin(uAt.w); mat2 r = mat2(c, s, -s, c); vP = vec3(r * aP.xy, aP.z) + uAt.xyz; vN = vec3(r * aN.xy, aN.z); vU = aU;
    if (vS == 38 && uBulge.w > 0.0) { vec3 d = vP - uBulge.xyz; vP.x += sign(uAt.x) * uBulge.w * .55 * exp(-dot(d.yz, d.yz) * .9); }
    if (vS == 38) { float sag = sin(aP.z / 2.44 * PI) * .05; vP.x -= sign(uAt.x) * sag; }
    if (vS == 30) vP.y += sin(uTime * 7.0 + aP.x * 9.0) * .06 * aP.x / .48; gl_Position = uDepthOnly > .5 ? rows(uLP, vP) : rows(uVP, vP);
}
