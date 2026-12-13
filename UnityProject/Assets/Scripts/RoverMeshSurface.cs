using System;
using UnityEngine;

internal sealed partial class RoverMesh
{
    // Curved panels share vertices inside the patch. A closed seam gets the same
    // tangent on either side even though it carries two different texture coordinates.
    public void Surface(
        int columns,
        int rows,
        Func<float, float, Vector3> point,
        Finish finish,
        bool flip = false,
        bool closed = false
    )
    {
        int first = points.Count,
            stride = columns + 1;
        for (int j = 0; j <= rows; j++)
        for (int i = 0; i <= columns; i++)
        {
            float u = (float)i / columns,
                v = (float)j / rows;
            Add(point(u, v), Vector3.zero, finish, new Vector2(u, v));
        }
        for (int j = 0; j <= rows; j++)
        for (int i = 0; i <= columns; i++)
        {
            int line = first + j * stride,
                k = line + i;
            int left = i == 0 && closed ? columns - 1 : Mathf.Max(0, i - 1);
            int right = i == columns && closed ? 1 : Mathf.Min(columns, i + 1);
            Vector3 across = points[line + right] - points[line + left];
            Vector3 along =
                points[first + Mathf.Min(rows, j + 1) * stride + i]
                - points[first + Mathf.Max(0, j - 1) * stride + i];
            Vector3 normal = Vector3.Cross(across, along).normalized;
            normals[k] = flip ? -normal : normal;
            if (i < columns && j < rows)
                Indices(k, k + 1, k + 1 + stride, k + stride, !flip);
        }
    }
}
