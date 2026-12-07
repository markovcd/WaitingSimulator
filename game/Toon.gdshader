// The look every surface shares: flat facets lit in three hard bands, so primitives read as low-poly and cel shaded.
shader_type spatial;

uniform vec3 albedo : source_color = vec3(1.0);

// Above zero, the surface is laid in square tiles this many meters across, with darker grout between them.
uniform float tile = 0.0;

// Above zero, a wall is darker below this height in meters, with a pale rail along its top: a wainscot.
uniform float wainscot = 0.0;

// How much of its own color the surface gives off, for things that light up or should never fall dark.
uniform float glow = 0.0;

// A rounded surface keeps its smooth normals and shades as one curved shape; any other is lit facet by facet.
uniform bool rounded = false;

varying vec3 world;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    ALBEDO = albedo;
    if (tile > 0.0) {
        vec2 into = abs(fract(world.xz / tile) - 0.5);
        // Each tile a shade lighter or darker than the next, as laid tiles are.
        float shade = fract(sin(dot(floor(world.xz / tile), vec2(12.9898, 78.233))) * 43758.5453);
        ALBEDO *= (max(into.x, into.y) > 0.485 ? 0.82 : 1.0) * (0.96 + 0.08 * shade);
    }
    if (wainscot > 0.0 && world.y < wainscot + 0.05) {
        ALBEDO *= world.y > wainscot ? 1.15 : 0.82;
    }
    EMISSION = ALBEDO * glow;
    if (!rounded) {
        // The facet's own normal, turned to face the way the smooth one does, whichever way the screen's y runs.
        vec3 facet = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
        NORMAL = dot(facet, NORMAL) < 0.0 ? -facet : facet;
    }
}

void light() {
    float lit = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION;
    // Unlit, half lit or fully lit, with edges a hair soft so they do not shimmer.
    float band = 0.6 * smoothstep(0.05, 0.1, lit) + 0.4 * smoothstep(0.55, 0.6, lit);
    DIFFUSE_LIGHT += band * LIGHT_COLOR / PI;
}
