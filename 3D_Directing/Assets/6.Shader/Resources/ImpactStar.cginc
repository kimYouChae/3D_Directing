#ifndef COMBAT_IMPACT_STAR_INCLUDED
#define COMBAT_IMPACT_STAR_INCLUDED

// Intersect a polar ray with the edge between a tip and its adjacent valley.
float ImpactStarMask(float2 p, float count, float valley, float variation)
{
    const float tau = 6.2831853;
    float sector = atan2(p.y,p.x) * count / tau;
    float index = round(sector);
    float angle = abs(sector-index) * tau / count;
    float halfSector = .5*tau/count;
    float tip = 1;
    if (count >= 8)
        tip = lerp(1,.68, fmod(abs(index),2));
    if (count >= 16)
        tip = lerp(tip,.49, fmod(abs(index),2));
    tip *= 1 - variation*.35*abs(sin(index*halfSector*2));
    float boundary = tip*valley*sin(halfSector) /
        max(.00001,valley*sin(halfSector-angle) + tip*sin(angle));
    if (count <= 4)
    {
        float2 xy = pow(abs(p), 2.0/3.0);
        float edge = pow(xy.x+xy.y,1.5) / tip;
        return 1-smoothstep(1-fwidth(edge),1+max(.001,fwidth(edge)),edge);
    }
    float edge = length(p)-boundary;
    float aa = max(.002,fwidth(edge));
    return 1-smoothstep(-aa,aa,edge);
}

float3 ImpactStarColor(float radius, float3 mid, float3 rim)
{
    return lerp(lerp(float3(1,.98,.96),mid,smoothstep(.035,.32,radius)),
                rim,smoothstep(.27,.84,radius));
}
float3 ImpactNeonCore(float radius, float3 tint)
{
    return 4.5 * exp2(-95 * radius * radius)
         + .85 * tint * exp2(-16 * radius * radius);
}
#endif
