in vec2 vU; flat in int vS; uniform sampler2D uTex; out vec4 o;
void main() { if (vS >= 10 && vS != 12 && texture(uTex, vU).a < .45) discard; o = vec4(1); }
