out vec3 vD; void main() { vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2) * 2.0 - 1.0; gl_Position = vec4(p, 1.0, 1.0); // undo the camera to find each pixel's direction
    vec3 f = uVP[3].xyz, r = uVP[0].xyz - f * dot(uVP[0].xyz, f) / dot(f, f), u = uVP[1].xyz - f * dot(uVP[1].xyz, f) / dot(f, f); vD = f + r * p.x / dot(r, r) + u * p.y / dot(u, u); }
