#version 450

layout(location = 0) in vec3 inPosition;
layout(location = 1) in vec4 inWorldRow0;
layout(location = 2) in vec4 inWorldRow1;
layout(location = 3) in vec4 inWorldRow2;
layout(location = 4) in vec4 inWorldRow3;
layout(location = 5) in vec4 inInstanceColor;

layout(location = 0) out vec4 outColor;

void main()
{
    // The Visualize instance contract is row-major System.Numerics Matrix4x4 data.
    // Supplying each row as a GLSL matrix column makes mat4 * position equivalent
    // to the row-vector transform used by System.Numerics.
    mat4 world = mat4(inWorldRow0, inWorldRow1, inWorldRow2, inWorldRow3);
    gl_Position = world * vec4(inPosition, 1.0);
    outColor = inInstanceColor;
}
