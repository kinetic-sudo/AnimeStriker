in vec3 vertexPosition; in vec3 vertexNormal; in vec2 vertexTexCoord; in vec2 vertexTexCoord2;
uniform vec4 uBone[45];
out vec3 vP, vN, vB; flat out int vS;
vec3 xf(int b, vec4 p) { return vec3(dot(uBone[b * 3], p), dot(uBone[b * 3 + 1], p), dot(uBone[b * 3 + 2], p)); }
void main() {
    int a = int(vertexTexCoord.x + .5), b = int(vertexTexCoord.y + .5); float w = vertexTexCoord2.x; vec4 p = vec4(vertexPosition, 1.0), n = vec4(vertexNormal, 0.0);
    vP = mix(xf(a, p), xf(b, p), w); vN = normalize(mix(xf(a, n), xf(b, n), w)); vB = vertexPosition; vS = int(vertexTexCoord2.y + .5);
    if (uPass > 1.5) { gl_Position = rows(uLP, vP); return; }
    if (uPass > .5) { float d = dot(uVP[3], vec4(vP, 1.0)); float px = d / (uVP[0].x * 640.0); if (vS < 10 || vS > 14) vP += vN * min(px * 1.15, .016); }
    gl_Position = rows(uVP, vP);
}
