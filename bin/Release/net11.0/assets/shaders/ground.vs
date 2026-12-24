in vec3 vertexPosition; out vec3 vP; void main() { vP = vertexPosition; gl_Position = rows(uVP, vP); }
