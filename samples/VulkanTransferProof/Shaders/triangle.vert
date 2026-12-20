#version 450

layout(location = 0) in vec3 inPosition;
layout(location = 1) in vec4 inWorldRow0;
layout(location = 2) in vec4 inWorldRow1;
layout(location = 3) in vec4 inWorldRow2;
layout(location = 4) in vec4 inWorldRow3;
layout(location = 5) in vec4 inInstanceColor;

layout(location = 0) out vec4 outColor;

layout(push_constant) uniform FrameMatrices
{
    vec4 viewRow0;
    vec4 viewRow1;
    vec4 viewRow2;
    vec4 viewRow3;
    vec4 projectionRow0;
    vec4 projectionRow1;
    vec4 projectionRow2;
    vec4 projectionRow3;
} frame;

void main()
{
    // The Visualize instance contract is row-major System.Numerics Matrix4x4 data.
    // Supplying each row as a GLSL matrix column makes mat4 * position equivalent
    // to the row-vector transform used by System.Numerics.
    mat4 world = mat4(inWorldRow0, inWorldRow1, inWorldRow2, inWorldRow3);
    mat4 view = mat4(frame.viewRow0, frame.viewRow1, frame.viewRow2, frame.viewRow3);
    mat4 projection = mat4(
        frame.projectionRow0, frame.projectionRow1,
        frame.projectionRow2, frame.projectionRow3);
    gl_Position = projection * view * world * vec4(inPosition, 1.0);
    outColor = inInstanceColor;
}
