layout(location = 0) in vec3 aP; out vec3 vP; void main() { vP = aP; gl_Position = rows(uVP, vP); }
