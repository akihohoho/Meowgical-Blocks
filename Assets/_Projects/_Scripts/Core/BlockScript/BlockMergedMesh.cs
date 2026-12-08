using System.Collections.Generic;
using UnityEngine;

// Ghép các ô của 1 block thành 1 mesh liền
// Mỗi ô chia 3x3: viền nào giáp ô cùng block thì lấy UV phần mặt phẳng để xóa đường viền ở giữa
public static class BlockMergedMesh
{
    private const float Border = 48f / 256f;
    private static readonly Vector2 FlatUV = new Vector2(36f / 256f, 1f - 36f / 256f); // 1 điểm trên mặt phẳng, không dính viền và nút

    // flatUV: điểm trên ảnh có màu mặt phẳng, dùng để tô chỗ 2 ô liền nhau (mặc định theo ảnh block_cell cũ)
    public static Mesh Build(Sprite sprite, List<Vector2Int> cells, float cellSize, Vector2 cellDistance, Color color, Vector2? flatUV = null)
    {
        Vector2 flat = flatUV ?? FlatUV;
        HashSet<Vector2Int> cellSet = new HashSet<Vector2Int>(cells);
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> triangles = new List<int>();

        float half = cellSize * 0.5f;
        float inner = half - cellSize * Border;
        Vector2 halfStep = new Vector2(cellSize * cellDistance.x, cellSize * cellDistance.y) * 0.5f;

        foreach (Vector2Int cell in cells)
        {
            bool left = cellSet.Contains(cell + Vector2Int.left);
            bool right = cellSet.Contains(cell + Vector2Int.right);
            bool down = cellSet.Contains(cell + Vector2Int.down);
            bool up = cellSet.Contains(cell + Vector2Int.up);

            Vector3 center = new Vector3(cell.x * halfStep.x * 2f, cell.y * halfStep.y * 2f, 0);
            float[] xs = { left ? -halfStep.x : -half, -inner, inner, right ? halfStep.x : half };
            float[] ys = { down ? -halfStep.y : -half, -inner, inner, up ? halfStep.y : half };
            bool[] joinedX = { left, false, right };
            bool[] joinedY = { down, false, up };

            for (int col = 0; col < 3; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    GetPatchUV(col, row, joinedX[col], joinedY[row], flat, out Vector2 uvMin, out Vector2 uvMax);

                    int start = vertices.Count;
                    vertices.Add(center + new Vector3(xs[col], ys[row], 0));
                    vertices.Add(center + new Vector3(xs[col], ys[row + 1], 0));
                    vertices.Add(center + new Vector3(xs[col + 1], ys[row + 1], 0));
                    vertices.Add(center + new Vector3(xs[col + 1], ys[row], 0));

                    uvs.Add(ToSpriteUV(sprite, uvMin));
                    uvs.Add(ToSpriteUV(sprite, new Vector2(uvMin.x, uvMax.y)));
                    uvs.Add(ToSpriteUV(sprite, uvMax));
                    uvs.Add(ToSpriteUV(sprite, new Vector2(uvMax.x, uvMin.y)));

                    for (int i = 0; i < 4; i++) colors.Add(color);

                    triangles.Add(start);
                    triangles.Add(start + 1);
                    triangles.Add(start + 2);
                    triangles.Add(start);
                    triangles.Add(start + 2);
                    triangles.Add(start + 3);
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "BlockMerged";
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void GetPatchUV(int col, int row, bool joinedX, bool joinedY, Vector2 flat, out Vector2 uvMin, out Vector2 uvMax)
    {
        // Giáp ô bên cạnh mà phần còn lại không phải viền ngoài -> tô mặt phẳng
        if ((joinedX && (joinedY || row == 1)) || (joinedY && col == 1))
        {
            uvMin = flat;
            uvMax = flat;
            return;
        }

        // Giáp ô bên cạnh ở góc -> kéo dãn dải viền thẳng (lấy ở giữa cạnh) thay cho góc bo tròn
        GetAxisRange(col, joinedX, out float uMin, out float uMax);
        GetAxisRange(row, joinedY, out float vMin, out float vMax);
        uvMin = new Vector2(uMin, vMin);
        uvMax = new Vector2(uMax, vMax);
    }

    private static void GetAxisRange(int index, bool joined, out float min, out float max)
    {
        if (joined)
        {
            min = max = 0.5f;
            return;
        }
        min = index == 0 ? 0f : index == 1 ? Border : 1f - Border;
        max = index == 0 ? Border : index == 1 ? 1f - Border : 1f;
    }

    private static Vector2 ToSpriteUV(Sprite sprite, Vector2 uv)
    {
        Rect rect = sprite.textureRect;
        Texture2D texture = sprite.texture;
        return new Vector2(
            (rect.x + rect.width * uv.x) / texture.width,
            (rect.y + rect.height * uv.y) / texture.height);
    }
}
