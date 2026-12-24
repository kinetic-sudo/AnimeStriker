in vec3 vertexPosition; in vec3 vertexNormal; in vec2 vertexTexCoord; in vec2 vertexTexCoord2;
uniform vec4 uBone[45]; uniform float uMood, uInk; // 0 calm, 1 fierce, 2 joyful, 3 beaten
out vec3 vP, vN, vB; out float vLip; flat out int vS;
vec3 xf(int b, vec4 p) { return vec3(dot(uBone[b * 3], p), dot(uBone[b * 3 + 1], p), dot(uBone[b * 3 + 2], p)); }
void main() {
    int a = int(vertexTexCoord.x + .5), b = int(vertexTexCoord.y + .5); float w = vertexTexCoord2.x; vec3 q = vertexPosition; int slot = int(vertexTexCoord2.y + .5);
    if (slot == 10) { float inner = 1.0 - smoothstep(.02, .09, abs(q.y)); q.z += uMood > 2.5 ? .012 * inner - .008 : uMood > 1.5 ? .008 : uMood > .5 ? -.017 * inner - .004 : 0.0; }
    vLip = 0.0;
    if (slot == 14) { float line = 1.6496 + 12.0 * q.y * q.y; if (uMood > 1.5 && uMood < 2.5) { if (q.z < line) { q.z -= .034 * sqrt(max(0.0, 1.0 - q.y * q.y / .00085)); q.x -= .002; } else vLip = 1.0; } else if (uMood > 2.5) q.z -= 16.0 * q.y * q.y; }
    vec4 p = vec4(q, 1.0), n = vec4(vertexNormal, 0.0);
    vP = mix(xf(a, p), xf(b, p), w); vN = normalize(mix(xf(a, n), xf(b, n), w)); vB = vertexPosition; vS = int(vertexTexCoord2.y + .5);
    if (uPass > 1.5) { gl_Position = rows(uLP, vP); return; }
    if (uPass > .5) { float d = dot(uVP[3], vec4(vP, 1.0)); float px = d / (uVP[0].x * 640.0); bool nose = slot == 0 && q.x > .125 && abs(q.y) < .016 && q.z > 1.68 && q.z < 1.76; if ((vS < 10 || vS > 14) && !nose) vP += vN * min(px * uInk, .016); }
    gl_Position = rows(uVP, vP);
}
