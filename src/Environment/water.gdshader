shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec4 water_color : source_color = vec4(0.0, 0.35, 0.5, 1.0);
uniform vec4 deep_water_color : source_color = vec4(0.02, 0.1, 0.2, 1.0);
uniform float roughness : hint_range(0.0, 1.0) = 0.15;
uniform float metallic : hint_range(0.0, 1.0) = 0.1;

// Wave parameters (direction x, direction z, amplitude, steepness)
uniform vec4 wave1 = vec4(1.0, 0.0, 0.5, 0.25);
uniform vec2 wave1_params = vec2(15.0, 1.8); // (wavelength, speed)

uniform vec4 wave2 = vec4(0.6, 0.8, 0.25, 0.2);
uniform vec2 wave2_params = vec2(8.0, 2.5);

uniform vec4 wave3 = vec4(-0.5, 0.87, 0.15, 0.15);
uniform vec2 wave3_params = vec2(4.0, 3.2);

vec3 calculate_gerstner_wave(vec4 wave, vec2 params, vec3 grid_pos, float time, inout vec3 tangent, inout vec3 binormal) {
    vec2 dir = normalize(wave.xy);
    float amp = wave.z;
    float steepness = wave.w;
    float wavelength = params.x;
    float speed = params.y;
    
    float k = 2.0 * 3.14159265359 / wavelength;
    float c = speed;
    float theta = k * dot(dir, grid_pos.xz) - (c * time);
    
    float cos_theta = cos(theta);
    float sin_theta = sin(theta);
    
    // Horizontal and vertical displacement
    float x_disp = steepness * amp * dir.x * cos_theta;
    float z_disp = steepness * amp * dir.y * cos_theta;
    float y_disp = amp * sin_theta;
    
    // Accumulate derivatives for normal calculation
    tangent += vec3(
        -steepness * amp * dir.x * dir.x * k * sin_theta,
        amp * dir.x * k * cos_theta,
        -steepness * amp * dir.x * dir.y * k * sin_theta
    );
    
    binormal += vec3(
        -steepness * amp * dir.x * dir.y * k * sin_theta,
        amp * dir.y * k * cos_theta,
        -steepness * amp * dir.y * dir.y * k * sin_theta
    );
    
    return vec3(x_disp, y_disp, z_disp);
}

void vertex() {
    vec3 grid_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    vec3 tangent = vec3(1.0, 0.0, 0.0);
    vec3 binormal = vec3(0.0, 0.0, 1.0);
    
    vec3 displacement = vec3(0.0);
    displacement += calculate_gerstner_wave(wave1, wave1_params, grid_pos, TIME, tangent, binormal);
    displacement += calculate_gerstner_wave(wave2, wave2_params, grid_pos, TIME, tangent, binormal);
    displacement += calculate_gerstner_wave(wave3, wave3_params, grid_pos, TIME, tangent, binormal);
    
    // Apply displacement back to local space
    vec3 local_displacement = (inverse(MODEL_MATRIX) * vec4(displacement, 0.0)).xyz;
    VERTEX += local_displacement;
    
    // Normal is cross product of tangent and binormal
    vec3 normal = normalize(cross(binormal, tangent));
    NORMAL = (inverse(MODEL_MATRIX) * vec4(normal, 0.0)).xyz;
}

void fragment() {
    float facing = dot(NORMAL, VIEW);
    vec3 color = mix(deep_water_color.rgb, water_color.rgb, clamp(facing, 0.0, 1.0));
    
    ALBEDO = color;
    ROUGHNESS = roughness;
    METALLIC = metallic;
    SPECULAR = 0.5;
}
