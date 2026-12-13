#ifndef WAYFARER_FIRST_LIGHT_WASH
#define WAYFARER_FIRST_LIGHT_WASH
// One local tangent field drives the leaves, the water surface and the pooled particles.
float4 _CutterWashOrigin; // world centre and radius
float4 _CutterWashAxis;   // surface normal and normalized engine pressure
float _CutterWashTime;

void CutterWashAt(float3 world, out float3 direction, out float distanceMetres, out float pressure)
{
    float3 delta = world - _CutterWashOrigin.xyz;
    float height = dot(delta, _CutterWashAxis.xyz);
    float3 horizontal = delta - height * _CutterWashAxis.xyz;
    float squared = dot(horizontal, horizontal);
    direction = 0;
    distanceMetres = 0;
    pressure = 0;
    if (squared >= _CutterWashOrigin.w * _CutterWashOrigin.w || abs(height) >= 22.0)
        return;
    distanceMetres = sqrt(squared);
    direction = horizontal / max(.14, distanceMetres);
    pressure = _CutterWashAxis.w *
               (1.0 - smoothstep(.15 * _CutterWashOrigin.w, _CutterWashOrigin.w, distanceMetres)) *
               (1.0 - smoothstep(5.0, 22.0, abs(height)));
}
#endif
