in vec3 vertexPosition; in vec3 vertexNormal; in vec2 vertexTexCoord; in vec2 vertexTexCoord2;
uniform vec4 uAt, uBulge; out vec3 vP, vN; out vec2 vU; out float vSeed; flat out int vS;
void main() {
    vS = int(vertexTexCoord2.y + .5); float c = cos(uAt.w), s = sin(uAt.w); mat2 r = mat2(c, s, -s, c); vP = vec3(r * vertexPosition.xy, vertexPosition.z) + uAt.xyz; vN = vec3(r * vertexNormal.xy, vertexNormal.z); vU = vertexTexCoord; vSeed = -1.0;
    if (vS == 38 && uBulge.w > 0.0) { vec3 d = vP - uBulge.xyz; vP.x += sign(uAt.x) * uBulge.w * .55 * exp(-dot(d.yz, d.yz) * .9); }
    if (vS == 30) vP.y += sin(uTime * 7.0 + vertexPosition.x * 9.0) * .10 * vertexPosition.x / .48;
    gl_Position = uPass > 1.5 ? rows(uLP, vP) : rows(uVP, vP);
}
