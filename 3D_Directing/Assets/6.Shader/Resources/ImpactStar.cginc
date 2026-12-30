#ifndef COMBAT_IMPACT_STAR_INCLUDED
#define COMBAT_IMPACT_STAR_INCLUDED

// Intersect a polar ray with the edge between a tip and its adjacent valley.
float ImpactStarMask(float2 p, float count, float valley, float variation, float age)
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
        boundary = length(p) / max(edge,.0001);
        if (edge < .001) return 1;
    }
    float dist = length(p)-boundary;
    float drift = smoothstep(.28,.95,age);
    float2 wave = p*22 + float2(-3,5)*age;
    dist += (.005+.026*drift)*sin(wave.x)*sin(wave.y);
    float feather = max(fwidth(dist),.023+.045*drift);
    float fill = 1-smoothstep(-feather,feather,dist);
    float bloom = exp2(-max(0,dist)*28);
    // Taper radiance across each ray as well as along it.
    float rayProfile = saturate(1 - length(p) / max(.001, boundary));
    return fill * lerp(.12, 1, rayProfile) + .12 * bloom;
}

// Small light flecks converge briefly at ignition and drift away on release.
float ImpactFlecks(float2 p, float age)
{
    float gather = 1-smoothstep(0,.20,age);
    float release = smoothstep(.22,1,age);
    float radiance = 0;
    for (int j=0;j<12;j++)
    {
        float angle = j*2.39996+.27;
        float2 axis = float2(cos(angle),sin(angle));
        float seed = frac(j*.618+.34);
        float radius = .23+.16*seed + gather*.17 + release*(.24+.26*seed);
        float2 delta = p-axis*radius;
        float2 local = float2(dot(delta,axis),dot(delta,float2(-axis.y,axis.x)));
        local *= float2(26,64);
        radiance += exp2(-dot(local,local));
    }
    return radiance*(.45*gather + 1.4*release)*(1-smoothstep(.76,1,age));
}
float3 ImpactStarColor(float radius, float3 mid, float3 rim)
{
    return lerp(lerp(float3(1,.98,.96),mid,smoothstep(.035,.32,radius)),
                rim,smoothstep(.27,.84,radius));
}
float3 ImpactNeonCore(float radius, float3 tint)
{
    float r2 = radius * radius;
    float3 hotTint = lerp(float3(1,1,1), tint, .35);
    return 5.5 * exp2(-100 * r2)
         + 2.1 * hotTint * exp2(-26 * r2)
         + .95 * tint * exp2(-8 * r2);
}
#endif
