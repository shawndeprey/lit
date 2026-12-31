// Unit: uniforms, varyings, feature-derived defines, vertex(); every axis reads these.

// Shared body of the Lit receiver shader, compiled into thin wrapper variants along
// two axes (never-executed code still taxes a shader, so each feature exists only in
// the variants that need it; LitSprite2D swaps variants automatically and the uniforms
// exist in all of them so parameters survive the swap):
//  - LIT_SELF_EXCLUSION: self-shadow exclusion (lit_receiver.gdshader and the other
//    non-_fast wrappers); the _fast wrappers compile it out - identical output for
//    materials that never populate self_rects.
//  - LIT_YSORT: the y-sort shadow depth test (the _ysort wrappers).
//  - LIT_OCC_GX: globally excluded occluders as exempt rects riding the self-exclusion
//    machinery (the _gx wrappers; also implied by LIT_OCC_MASKS and LIT_OCC_RX).
//  - LIT_OCC_MASKS: per-light shadow-mask/owner exclusion (the _mask wrappers).
//  - LIT_OCC_RX: per-receiver exclusion (shadow_ignore_mask): shadows from occluders
//    matching rx_mask are ignored, tested per sample against the occluder identity
//    tiles (the _rx / _mask_rx wrappers).
//  - LIT_SHADOW_CONE / LIT_SHADOW_STOCH: the Cone Traced and Stochastic per-light
//    shadow algorithms (the _cone / _stoch wrappers; a _stoch wrapper runs a Cone
//    Traced light as the stochastic gate alone). Base wrappers support only the
//    Raymarched algorithm and compile byte-identical to the pre-algorithm-selection
//    shader.
//  - LIT_LINE: line lights (the _stoch_line wrappers): their shading, marches and the
//    path texture exist only here, so no other wrapper carries line code. Always with
//    LIT_SHADOW_STOCH, whose strata march the tube.
//  - LIT_OCC_RAMP: shadow ramps on a fast-tier receiver (the _ramp wrappers): the
//    ramp weight rides the exclusion march, so it is LIT_SELF_EXCLUSION here.
#if defined(LIT_OCC_RAMP) && !defined(LIT_SELF_EXCLUSION)
#define LIT_SELF_EXCLUSION
#endif
#if defined(LIT_LINE) && !defined(LIT_SHADOW_STOCH)
#define LIT_SHADOW_STOCH
#endif

// Transport: global uniforms plus the per-frame light-data texture, packed by the
// manager. Read via texelFetch (integer coords, no filtering), so the texture's
// filter mode doesn't matter here.
global uniform sampler2D lit_light_data;
#ifdef LIT_LINE
global uniform sampler2D lit_light_path;                // curved line lights: rows each (see _pack_path)

// A path row's texel columns, positions relative to the light's node in world px at
// screen orientation: 0 the bounding circle (xyz, enclosing every arc) and the shading
// chord count (w), 1 on the arc points (point.xy | bulge | the radius of a disc about the
// chord's middle holding the arc leaving the point), LIT_PATH_INFO's z 1 when the chain
// is closed and w its length, then the shading chords from LIT_PATH_CHORDS (up to
// LIT_PATH_SHADE), the shadow chords from LIT_PATH_SHADOW and the coarse shading chords
// from LIT_PATH_COARSE (the shading chords merged in pairs, read past LIT_PATH_LOD_K
// bounding radii, LIT_PATH_LOD_K0 for a tube without width), each chord mid.xy |
// half.xy; the next row holds its shading chords as one tree node (see _pack_root). A
// tree path (texel 4.y -1, see _pack_tree) keeps the circle, LIT_PATH_INFO
// and the shadow chords, its node count in texel 1.x, and its nodes and leaves in the
// rows after it, LIT_PATH_W texels a row; LIT_PATH_TREE_OPEN radii away a node stands
// for its chords.
const int LIT_PATH_W = 128;
const int LIT_PATH_W_SHIFT = 7;
const float LIT_PATH_TREE_OPEN = 2.0;
const int LIT_PATH_INFO = 33;
const int LIT_PATH_CHORDS = 34;
const int LIT_PATH_SHADE = 32;
const int LIT_PATH_SHADOW = 66;
const int LIT_PATH_COARSE = 98;
const float LIT_PATH_LOD_K = 4.25;
const float LIT_PATH_LOD_K0 = 2.0;

// atan(y, x) for y >= 0 (A&S 4.4.47, 1e-5 rad).
float lit_atan_pos(float y, float x) {
	float ax = abs(x);
	float a = min(y, ax) / max(max(y, ax), 1e-30);
	float s = a * a;
	float r = a * (0.9998660 + s * (-0.3302995 + s * (0.1801410 + s * (-0.0851330 + s * 0.0208351))));
	r = y > ax ? 1.5707963268 - r : r;
	return x < 0.0 ? 3.1415926536 - r : r;
}

// A line light's chord `ch` (mid.xy | half.xy, screen px) seen from pixel `p` with
// normal N: the chord's share of the tube's mean cosine at `p`, the line integral of
// max(N.u, 0) / |u|^2 over the part of the chord above the horizon in closed form,
// and that share times the chord's mean light direction added to `acc_l`. The tube
// is 2 w wide and lights from its surface: past one of the chain's free ends (`free`)
// the chord slides toward the pixel by w (onto it under the cap), elsewhere it is
// shrunk toward the pixel across its width, so the caps are round and the body reads
// from overhead.
// A chord seen from beyond four half-lengths with its whole length above the horizon
// takes 3-point Gauss-Legendre quadrature of the same integrand (relative error under
// 1.6e-4, direction under 0.1 mrad); every other chord takes the closed form.
float lit_line_chord(vec4 ch, vec2 p, vec3 N, float h, float w, vec2 free, inout vec3 acc_l) {
	float q = dot(ch.zw, ch.zw);
	if (q < 1e-8) {
		return 0.0;
	}
	float ihl = inversesqrt(q);
	float hl = q * ihl;
	float L = 2.0 * hl;
	vec2 t = ch.zw * ihl;
	vec2 a = ch.xy - ch.zw;
	float lf = dot(p - a, t);
	vec2 v = a + t * lf - p;
	if ((lf <= 0.0 && free.x > 0.5) || (lf >= L && free.y > 0.5)) {
		vec2 pq = p - (lf <= 0.0 ? a : a + t * L);
		vec2 shift = pq * min(w * inversesqrt(max(dot(pq, pq), 1e-12)), 1.0);
		float along = dot(shift, t);
		lf -= along;
		v += shift - t * along;
	} else {
		v *= max(1.0 - w * inversesqrt(max(dot(v, v), 1e-12)), 0.0);
	}
	float D2 = max(dot(v, v) + h * h, 1e-6);
	float alpha = dot(N, vec3(v, h));
	float beta = dot(N.xy, t);
	float lo = -lf;
	float hi = L - lf;
	float e0 = alpha + beta * lo;
	float e1 = alpha + beta * hi;
	if (max(e0, e1) <= 0.0) {
		return 0.0;
	}
	// Far chord wholly above the horizon: 3-point Gauss-Legendre on the same integrand.
	float lm = hl - lf;
	float Dm2 = D2 + lm * lm;
	if (min(e0, e1) >= 0.0 && Dm2 > 16.0 * hl * hl) {
		float gh = 0.7745966692 * hl;
		float am = 0.5 * (e0 + e1);
		float gb = beta * gh;
		float i = inversesqrt(Dm2);
		float k = 1.6 * am * i * i;
		float c = k;
		float s1 = k * i;
		float s2 = s1 * lm;
		i = inversesqrt(Dm2 + gh * (gh - 2.0 * lm));
		k = (am - gb) * i * i;
		c += k;
		s1 += k * i;
		s2 += k * i * (lm - gh);
		i = inversesqrt(Dm2 + gh * (gh + 2.0 * lm));
		k = (am + gb) * i * i;
		c += k;
		s1 += k * i;
		s2 += k * i * (lm + gh);
		c *= 0.7172191382 * gh;
		vec3 lv = vec3(v, h) * s1 + vec3(t, 0.0) * s2;
		acc_l += c * lv * inversesqrt(max(dot(lv, lv), 1e-12));
		return c;
	}
	if (min(e0, e1) < 0.0) {
		float root = -alpha / beta;
		lo = e0 < 0.0 ? root : lo;
		hi = e1 < 0.0 ? root : hi;
	}
	float rD = inversesqrt(D2);
	float qh = D2 + hi * hi;
	float irh = inversesqrt(qh);
	float ql = D2 + lo * lo;
	float irl = inversesqrt(ql);
	float c = alpha * lit_atan_pos(D2 * rD * (hi - lo), D2 + hi * lo) * rD + 0.5 * beta * log(qh * irl * irl);
	float sh = abs(hi) + qh * irh;
	float sl = abs(lo) + ql * irl;
	float dt = log((hi >= 0.0 ? sh : D2) * (lo >= 0.0 ? 1.0 : sl) / ((hi >= 0.0 ? 1.0 : sh) * (lo >= 0.0 ? sl : D2)));
	float cpo = alpha * (hi * irh - lo * irl) * rD * rD + beta * (irl - irh);
	float ct = beta * (dt - hi * irh + lo * irl) + alpha * (irl - irh);
	vec3 lv = vec3(cpo * v + ct * t, cpo * h);
	acc_l += c * lv * inversesqrt(max(dot(lv, lv), 1e-12));
	return c;
}
// The chord's share alone (lit_line_chord without its direction tail), for the shadow
// weights.
float lit_line_weight(vec4 ch, vec2 p, vec3 N, float h, float w, vec2 free) {
	float q = dot(ch.zw, ch.zw);
	if (q < 1e-8) {
		return 0.0;
	}
	float ihl = inversesqrt(q);
	float hl = q * ihl;
	float L = 2.0 * hl;
	vec2 t = ch.zw * ihl;
	vec2 a = ch.xy - ch.zw;
	float lf = dot(p - a, t);
	vec2 v = a + t * lf - p;
	if ((lf <= 0.0 && free.x > 0.5) || (lf >= L && free.y > 0.5)) {
		vec2 pq = p - (lf <= 0.0 ? a : a + t * L);
		vec2 shift = pq * min(w * inversesqrt(max(dot(pq, pq), 1e-12)), 1.0);
		float along = dot(shift, t);
		lf -= along;
		v += shift - t * along;
	} else {
		v *= max(1.0 - w * inversesqrt(max(dot(v, v), 1e-12)), 0.0);
	}
	float D2 = max(dot(v, v) + h * h, 1e-6);
	float alpha = dot(N, vec3(v, h));
	float beta = dot(N.xy, t);
	float lo = -lf;
	float hi = L - lf;
	float e0 = alpha + beta * lo;
	float e1 = alpha + beta * hi;
	if (max(e0, e1) <= 0.0) {
		return 0.0;
	}
	float lm = hl - lf;
	float Dm2 = D2 + lm * lm;
	if (min(e0, e1) >= 0.0 && Dm2 > 16.0 * hl * hl) {
		float gh = 0.7745966692 * hl;
		float am = 0.5 * (e0 + e1);
		float gb = beta * gh;
		float i = inversesqrt(Dm2);
		float c = 1.6 * am * i * i;
		i = inversesqrt(Dm2 + gh * (gh - 2.0 * lm));
		c += (am - gb) * i * i;
		i = inversesqrt(Dm2 + gh * (gh + 2.0 * lm));
		c += (am + gb) * i * i;
		c *= 0.7172191382 * gh;
		return c;
	}
	if (min(e0, e1) < 0.0) {
		float root = -alpha / beta;
		lo = e0 < 0.0 ? root : lo;
		hi = e1 < 0.0 ? root : hi;
	}
	float rD = inversesqrt(D2);
	return alpha * lit_atan_pos(D2 * rD * (hi - lo), D2 + hi * lo) * rD + 0.5 * beta * log((D2 + hi * hi) / (D2 + lo * lo));
}
#endif
global uniform int       lit_light_count;
global uniform int       lit_directional_count;         // directionals occupy rows [0, this)
global uniform vec2      lit_viewport_size;             // pixels
global uniform float     lit_canvas_scale;              // world-to-screen px scale (camera/editor zoom)
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
// The GLES3 canvas template declares screen_uv_to_sdf() after user functions.
global uniform vec2      lit_screen_to_sdf;
#define screen_uv_to_sdf(uv) ((uv) * LIT_SCREEN_TO_SDF)
// findLSB() is GLSL ES 3.1; the lowest set bit is a power of two, exact in float.
#define findLSB(v) int(floor(log2(float((v) & (~(v) + 1u))) + 0.5))
#endif

// World-space shadow SDF, rendered by the registry's SubViewport over the region that
// can shadow the view. Texel .r is signed distance in world px; the basis/origin pair
// maps screen px to its UV. Marches sample this instead of the screen-tied engine SDF,
// so shadow casting is zoom- and pan-invariant.
global uniform sampler2D lit_world_sdf;
global uniform vec4      lit_wsdf_basis;                // screen-px -> UV, columns (xx, xy, yx, yy)
global uniform vec2      lit_wsdf_origin;
global uniform vec4      lit_ambient_color : source_color;
global uniform float     lit_ambient_energy;

// Lighting model selector, published by the manager (and the editor plugin) from the
// lit/render/lighting_model project setting. 0 = Blinn-Phong (ambient + Lambert +
// half-vector specular), 1 = PBR (metallic-roughness Cook-Torrance). The branch is on a
// global uniform, so every receiver honors the toggle live and all fragments take the
// same path (coherent, cheap). When Blinn-Phong is selected the PBR-only material inputs
// are never sampled, so it costs nothing.
global uniform int       lit_lighting_model;

// Atlas of the lights' cookie textures. A textured light (flags bit 2) carries its
// atlas UV rect in texel 5 and its screen-px-to-cookie-UV matrix in texel 6; a
// texture_offset (flags bit 18) shifts the cookie-UV center via texel 8. Linear
// filtered, no mipmaps, sampled with textureLod so the read is legal in divergent
// control flow.
global uniform sampler2D lit_cookie_atlas;

// Tiled light culling: the manager bins each positional light into a screen-tile grid
// and uploads a per-tile header (offset + count into the index list) plus a flat index
// list of light rows. A fragment then shades only the lights in its own tile instead of
// looping every light. texelFetch with nearest filtering, same as the data texture.
// Compatibility never reads the headers (they lead the index texture); without a path
// texture they still hold a sampler slot, keeping the unit pads below on their units.
#if CURRENT_RENDERER != RENDERER_COMPATIBILITY || !defined(LIT_LINE)
global uniform sampler2D lit_tile_headers;
#endif
global uniform sampler2D lit_tile_indices;
global uniform ivec2     lit_tile_grid;                 // tiles across, tiles down
global uniform int       lit_tile_size;                 // tile edge in pixels

// Y-sort shadow depth: per-occluder rect + depth line, binned into the light tiles.
#ifdef LIT_YSORT
global uniform bool      lit_ysort_enabled;
global uniform float     lit_ysort_band;                // fade half-width, world px
#endif
// Occluder identity tiles (y-sort depth, per-receiver exclusion, shadow ramps):
// per-occluder canvas rect, light mask and ramp, binned into the light tile grid.
global uniform sampler2D lit_occ_data;                  // t0 rect min.xy|max.xy (max.y depth line); t1.x mask, t1.y ramp
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
// The occluder tile headers lead the index texture (see occluder_tiles.gd).
global uniform sampler2D lit_occ_indices;
#define LIT_OCC_HEADER(tile) texelFetch(lit_occ_indices, ivec2(((tile).y * LIT_TILE_GRID.x + (tile).x) % LIT_INDEX_TEX_WIDTH, ((tile).y * LIT_TILE_GRID.x + (tile).x) / LIT_INDEX_TEX_WIDTH), 0)
// On a 16 unit device Godot keeps its global uniforms (4.8 on), specular map and normal map
// on units 8, 9 and 10. These fill the eighth to tenth sampler slots, so exactly seven must
// come first; a 3D sampler binds its own target and leaves the 2D textures alone.
global uniform sampler3D lit_gl_unit_8;
global uniform sampler3D lit_gl_unit_9;
global uniform sampler3D lit_gl_unit_10;
#else
global uniform sampler2D lit_occ_headers;               // per tile: offset | count | min depth | mask union
global uniform sampler2D lit_occ_indices;
#define LIT_OCC_HEADER(tile) texelFetch(lit_occ_headers, tile, 0)
#endif

// Globally excluded occluders (no shadow-casting light's mask matches theirs): exempt
// canvas rects treated exactly like self rects, for every light at once.
#if defined(LIT_OCC_MASKS) && !defined(LIT_OCC_GX)
#define LIT_OCC_GX
#endif
#if defined(LIT_OCC_RX) && !defined(LIT_OCC_GX)
#define LIT_OCC_GX
#endif
#ifdef LIT_OCC_GX
global uniform int  lit_gx_count;
global uniform vec4 lit_gx_rect0;                       // canvas min.xy | max.xy each
global uniform vec4 lit_gx_rect1;
global uniform vec4 lit_gx_rect2;
global uniform vec4 lit_gx_rect3;                       // extras unioned into this slot
#endif

// Shadow ramps: canvas bounds of the ramped casters (4 clusters, extras unioned into
// the last). A march runs its slow phase while crossing one, where every sample's
// shadow is weighted by the ramp of the caster nearest it (lit_ramp_weight). Ramped
// scenes put fast-tier receivers on the _ramp variants, which march exclusions too.
#ifdef LIT_SELF_EXCLUSION
global uniform int  lit_ramp_count;
global uniform vec4 lit_ramp_rect0;                     // canvas min.xy | max.xy each
global uniform vec4 lit_ramp_rect1;
global uniform vec4 lit_ramp_rect2;
global uniform vec4 lit_ramp_rect3;
#define LIT_RAMP_ON (LIT_RAMP_COUNT > 0)
#define LIT_RAMP_W(p_canvas, p_px, reach, t) (LIT_RAMP_ON ? lit_ramp_weight(p_canvas, p_px, reach, t) : 1.0)
#else
#define LIT_RAMP_ON false
#define LIT_RAMP_W(p_canvas, p_px, reach, t) 1.0
#endif

// Per-receiver shadow exclusion (shadow_ignore_mask, the _rx wrappers): this receiver
// ignores shadows from occluders whose light mask shares a bit with rx_mask. Tested
// per sample against the occluder identity tiles, so any number of casters (tilemap
// cells included) is exempted at per-occluder precision.
#ifdef LIT_OCC_RX
uniform int  rx_mask = 0;
// Clustered bounds of this receiver's ignored casters (canvas min.xy | max.xy per
// slot), synced by the registry: a march runs its slow phase only while crossing a
// cluster it actually intersects, so scattered ignored sets keep the fast phases
// instead of degenerating into one screen-sized union.
uniform vec4 rx_bounds[4];
uniform int  rx_bound_count = 0;
#endif

// Optional adaptive shadow march, driven by the lit/quality/* project settings via the
// manager. When scaling is on, a fragment spends march steps in proportion to how far
// it has to march, capped at lit_shadow_steps_max.
global uniform int  lit_shadow_steps_max;
global uniform bool lit_shadow_step_scaling;

// The index list is stored as a 2D texture this wide, so a flat index maps to
// (idx % WIDTH, idx / WIDTH). Must match INDEX_TEX_WIDTH in the registry.
const int LIT_INDEX_TEX_WIDTH = 2048;

// Compile-time ceiling on the shadow loop so it can be unrolled; lit_shadow_steps_max
// is clamped to this on the CPU.
const int LIT_MAX_SHADOW_STEPS = 256;

// Values of lit_lighting_model; must match LightingModel in lit_manager.gd / lit_plugin.gd.
const int   LIT_MODEL_PHONG = 0;
const int   LIT_MODEL_PBR   = 1;
const float LIT_PI = 3.14159265359;

uniform float emissive_strength = 0.0;
uniform sampler2D emissive_mask : hint_default_white;   // white default lets strength work alone

// A light affects this receiver only if (light_mask & receiver_mask) != 0. Plain int,
// since shader uniforms have no layers hint; LitSprite2D proxies it with a nicer
// 2D-render-layers control.
uniform int receiver_mask = 1;

// Light ranges: this receiver's final z_index (z_as_relative offsets summed up its
// parents) and CanvasLayer index, tested against each ranged light's row (texel 9,
// flags bit 19). The Lit nodes derive the pair and proxy it through their pooled
// material (receivers at different depths hold different pool entries); hand-made
// receivers set it by hand.
uniform int receiver_z = 0;
uniform int receiver_layer = 0;

// Self-shadow exclusion: when self_shadow is off, shadow-march hits inside the
// receiver's own occluder bounds are ignored, so its own occluders cast behind it, not
// onto it. LitSprite2D syncs one canvas-space box per owned occluder, unioning extras
// into the last slot; count 0 disables the test.
uniform bool self_shadow = false;
uniform int  self_rect_count = 0;
uniform vec4 self_rects[4];  // canvas-space min.xy | max.xy each

// Y-sort participation + depth line (the receiver's occluder footprint bottom).
#ifdef LIT_YSORT
uniform bool  ysort_on = false;
uniform float ysort_y = 0.0;
#endif

// Blinn-Phong specular controls (LIT_MODEL_PHONG only). Ignored in PBR mode.
// specular_k scales how the CanvasTexture shininess maps to the half-vector exponent.
uniform float specular_strength = 0.5;
uniform float specular_k = 32.0;

// Per-instance: is a specular map actually present on this receiver? LitSprite2D
// auto-detects it from the CanvasTexture's specular slot; other receiver types can set it
// by hand. Godot reports the same SPECULAR_SHININESS for "no map" and "white map", so the
// shader can't tell on its own. When true the Blinn-Phong path uses the true half-vector
// specular (crisp, view-aware, shaped by the map). When false it falls back to the
// original sharpened-N.L lobe, which stays well-behaved on flat, un-normal-mapped surfaces
// where the half-vector would otherwise blow the highlight out. PBR mode ignores this.
uniform bool has_specular_map = false;

// --- PBR (metallic-roughness) material inputs ---------------------------------------
// Sampled only when lit_lighting_model == LIT_MODEL_PBR. Each map multiplies its scalar,
// and the maps default to white so an unassigned map falls back to the scalar alone:
// leave the scalar and drop in a map, or skip the map and dial the scalar. Metallic 0 is
// dielectric; roughness 1 is fully matte, the safe default that reads like the plain
// diffuse look until dialed down. AO modulates the ambient term only. In Phong mode none
// of these are read, so a PBR-authored material still renders correctly after switching
// back to Phong (the extra data is simply ignored). Import metallic/roughness/AO maps as
// linear (uncheck sRGB) for correct values.
uniform sampler2D metallic_map : hint_default_white;
uniform float metallic_value : hint_range(0.0, 1.0) = 0.0;
uniform sampler2D roughness_map : hint_default_white;
uniform float roughness_value : hint_range(0.0, 1.0) = 1.0;
uniform sampler2D ao_map : hint_default_white;

uniform int   shadow_steps = 64;
uniform float shadow_min_step = 0.2;

// Shadow ramp of this node's occluders (its descendants, else its sibling casters), in
// world px: their shadows ease in from the lit edge over this distance on every
// receiver they land on. Read by the registry, never here. 0 is a hard edge.
uniform float shadow_ramp = 0.0;

// Horizontal reach of a directional light's shading vector relative to its `height`;
// elevation is atan(height / scale). The default gives about 27 degrees at height 16,
// so the direction reads clearly. Larger is more grazing.
uniform float directional_horizontal_scale = 32.0;

// Screen-pixel march basis, needed by the tile lookups of y-sort, per-receiver
// exclusion and shadow ramps; the macros erase it from the fast tier.
#if defined(LIT_SELF_EXCLUSION) || defined(LIT_OCC_RX)
#define LIT_PX_PARAMS , mat2 sdf_to_px, vec2 frag_px
#define LIT_PX_ARGS , sdf_to_px, frag_px
#else
#define LIT_PX_PARAMS
#define LIT_PX_ARGS
#endif

// Y-sort march context; the macros erase it from non-_ysort variants entirely.
#ifdef LIT_YSORT
#define LIT_YS_PARAMS , bool ys_on
#define LIT_YS_ARGS , ys_on
#define LIT_YS_ON ys_on
#else
#define LIT_YS_PARAMS
#define LIT_YS_ARGS
#define LIT_YS_ON false
#endif

// Per-receiver exclusion context: rx_mask is a uniform, so beyond the on-flag and the
// per-sample tile test only the light's shadow mask (rx_smask, from its data row)
// threads through the march. LIT_RX_EXEMPT's arguments are macro tokens, so in non-rx
// variants they are never evaluated (frag_px need not exist).
#ifdef LIT_OCC_RX
#define LIT_RX_PARAMS , int rx_smask
#define LIT_RX_ARGS , rx_smask
#define LIT_RX_ON (rx_mask != 0)
#define LIT_RX_EXEMPT(p_canvas, p_px, reach) lit_rx_exempt(p_canvas, p_px, reach, rx_smask)
#else
#define LIT_RX_PARAMS
#define LIT_RX_ARGS
#define LIT_RX_ON false
#define LIT_RX_EXEMPT(p_canvas, p_px, reach) false
#endif

// Per-light shadow exclusion context (the _mask variants): the light's exempt-occluder
// rects live in its own data row (texels 10-15), so the march carries only a row index
// and the coarse union rect. LIT_MK_EXEMPT runs the test only in a loop whose mk_in
// is set (the mask pre-pass).
#ifdef LIT_OCC_MASKS
#define LIT_MK_PARAMS , bool mk_on, int mk_row, vec4 mk_rect
#define LIT_MK_ARGS , mk_on, mk_row, mk_rect
#define LIT_MK_ON mk_on
#define LIT_MK_EXEMPT(p_canvas, reach) (mk_in && lit_mk_exempt(mk_row, p_canvas, reach))
#else
#define LIT_MK_PARAMS
#define LIT_MK_ARGS
#define LIT_MK_ON false
#define LIT_MK_EXEMPT(p_canvas, reach) false
#endif

// Line light context (the _line variants): lit_shade's `positional` is a call-site
// constant (the directional sweep passes false, so its inlined copy folds the line
// blocks away), and the strata march takes the window's half-vector and the tube
// radius. The macros erase both from every other variant.
#ifdef LIT_LINE
#define LIT_LINE_PARAMS , bool positional
#define LIT_LINE_DIR_ARGS , false
#define LIT_LINE_POS_ARGS , true
#define LIT_LINE_ARGS(p) , (p)
#define LIT_SEG_PARAMS , vec2 seg, float src_r
#define LIT_SEG_ARGS , line_seg, src_r
#else
#define LIT_LINE_PARAMS
#define LIT_LINE_DIR_ARGS
#define LIT_LINE_POS_ARGS
#define LIT_LINE_ARGS(p)
#define LIT_SEG_PARAMS
#define LIT_SEG_ARGS
#endif

// Fragment position in canvas space, for the self-shadow bounds test. Canvas space
// rather than VERTEX so the rects stay valid for items that don't draw in their
// owner's local space (a y-sorted TileMapLayer renders per-row child items).
varying vec2 v_canvas;

// The receiver's local x/y axes in screen space (rotation and mirroring; scale
// normalized out), so the normal map can be rotated into the light vectors' space.
varying flat vec2 v_tangent;
varying flat vec2 v_bitangent;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
// The per-frame globals the marches read, carried as flat varyings: a GLES3 global is
// an indexed buffer fetch, which the Direct3D shader compiler keeps inside every loop.
varying flat vec4 v_lit_g0;                      // screen_to_sdf.xy | viewport_size.xy
varying flat vec4 v_lit_g1;                      // wsdf_basis
varying flat vec4 v_lit_g2;                      // wsdf_origin.xy | canvas_scale
varying flat ivec4 v_lit_gi;                     // gx_count | ramp_count | tile_size
varying flat ivec2 v_lit_gt;                     // tile_grid
#endif

void vertex() {
	// VERTEX.xy, not VERTEX: identical here (VERTEX is vec2 in canvas_item), but the
	// Shader Editor validates an include opened on its own against the spatial built-ins
	// (VERTEX = vec3) and would flag vec4(vec3, float, float). godotengine/godot#98885.
	v_canvas = (MODEL_MATRIX * vec4(VERTEX.xy, 0.0, 1.0)).xy;
	mat4 to_screen = CANVAS_MATRIX * MODEL_MATRIX;
	v_tangent = normalize(to_screen[0].xy);
	v_bitangent = normalize(to_screen[1].xy);
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	v_lit_g0 = vec4(lit_screen_to_sdf, lit_viewport_size);
	v_lit_g1 = lit_wsdf_basis;
	v_lit_g2 = vec4(lit_wsdf_origin, lit_canvas_scale, 0.0);
	v_lit_gi = ivec4(0, 0, lit_tile_size, 0);
#ifdef LIT_OCC_GX
	v_lit_gi.x = lit_gx_count;
#endif
#ifdef LIT_SELF_EXCLUSION
	v_lit_gi.y = lit_ramp_count;
#endif
	v_lit_gt = lit_tile_grid;
#endif
}
// The marches read these per sample; the Compatibility build takes them from the flat
// varyings above instead of the indexed global buffer.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
#define LIT_SCREEN_TO_SDF v_lit_g0.xy
#define LIT_VIEWPORT_SIZE v_lit_g0.zw
#define LIT_WSDF_BASIS v_lit_g1
#define LIT_WSDF_ORIGIN v_lit_g2.xy
#define LIT_CANVAS_SCALE v_lit_g2.z
#define LIT_GX_COUNT v_lit_gi.x
#define LIT_RAMP_COUNT v_lit_gi.y
#define LIT_TILE_SIZE v_lit_gi.z
#define LIT_TILE_GRID v_lit_gt
#else
#define LIT_SCREEN_TO_SDF lit_screen_to_sdf
#define LIT_VIEWPORT_SIZE lit_viewport_size
#define LIT_WSDF_BASIS lit_wsdf_basis
#define LIT_WSDF_ORIGIN lit_wsdf_origin
#define LIT_CANVAS_SCALE lit_canvas_scale
#define LIT_GX_COUNT lit_gx_count
#define LIT_RAMP_COUNT lit_ramp_count
#define LIT_TILE_SIZE lit_tile_size
#define LIT_TILE_GRID lit_tile_grid
#endif

