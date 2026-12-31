using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Unity calculates these FBXs' tangents during import. Repair the degenerate
// frames after that calculation so a reimport produces the same room meshes.
internal sealed class RoomTangentPostprocessor : AssetPostprocessor
{
    private void OnPostprocessModel(GameObject root)
    {
        const string folder = "Assets/2.Model/Room/";
        if (assetPath != folder + "Room.fbx" && assetPath != folder + "clutter-1.fbx" &&
            assetPath != folder + "clutter-2.fbx" && assetPath != folder + "clutter-3.fbx")
            return;

        var visited = new HashSet<Mesh>();
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (mesh && visited.Add(mesh))
                RepairTangents(mesh);
        }
    }

    private static void RepairTangents(Mesh mesh)
    {
        var normals = mesh.normals;
        var tangents = mesh.tangents;
        if (normals.Length != tangents.Length) return;

        bool changed = false;
        for (int i = 0; i < tangents.Length; i++)
        {
            var normal = normals[i].normalized;
            var source = tangents[i];
            Vector3 direction = new Vector3(source.x, source.y, source.z).normalized;
            if (normal == Vector3.zero || Vector3.Cross(normal, direction).sqrMagnitude >= 1e-6f)
                continue;

            // Keep the UV tangent's in-plane direction when it is resolvable.
            var tangent = Vector3.ProjectOnPlane(direction, normal);
            if (tangent.sqrMagnitude < 1e-10f)
            {
                var axis = Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right;
                tangent = Vector3.Cross(normal, axis);
            }
            tangent.Normalize();
            tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, source.w);
            changed = true;
        }
        if (changed) mesh.tangents = tangents;
    }
}
