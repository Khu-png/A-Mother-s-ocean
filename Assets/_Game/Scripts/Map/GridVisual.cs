using UnityEngine;

public static class GridVisual
{
    private static Sprite squareSprite;
    private static Sprite circleSprite;
    private static Sprite roundedSquareSprite;

    public static Transform BuildGrid(Transform parent, GridBoardLayout layout,
        float lineWidth, Color color, Material lineMaterial)
    {
        if (lineMaterial == null) throw GameErrors.Create(GameError.GridMaterialUnassigned, "Assign Grid Material on the GridMap prefab.");
        Transform gridRoot = new GameObject("Grid").transform;
        gridRoot.SetParent(parent, false);

        for (int x = 0; x <= layout.Columns; x++)
        {
            float localX = layout.VerticalBoundary(x);
            CreateLine(gridRoot, $"Vertical{x}", new Vector3(localX, layout.Bottom, 0f),
                new Vector3(localX, layout.Top, 0f), lineMaterial, lineWidth, color);
        }

        for (int y = 0; y <= layout.Rows; y++)
        {
            float localY = layout.HorizontalBoundary(y);
            CreateLine(gridRoot, $"Horizontal{y}", new Vector3(layout.Left, localY, 0f),
                new Vector3(layout.Right, localY, 0f), lineMaterial, lineWidth, color);
        }

        return gridRoot;
    }

    public static Sprite SquareSprite()
    {
        if (squareSprite != null) return squareSprite;
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        squareSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return squareSprite;
    }

    public static Sprite RoundedSquareSprite()
    {
        if (roundedSquareSprite != null) return roundedSquareSprite;
        const int TEXTURE_SIZE = 128;
        const float CORNER_RADIUS = 6f;
        Texture2D texture = new Texture2D(TEXTURE_SIZE, TEXTURE_SIZE);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        float halfSize = TEXTURE_SIZE * 0.5f;
        for (int y = 0; y < TEXTURE_SIZE; y++)
        {
            for (int x = 0; x < TEXTURE_SIZE; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - halfSize) - (halfSize - CORNER_RADIUS), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - halfSize) - (halfSize - CORNER_RADIUS), 0f);
                float alpha = Mathf.Clamp01(CORNER_RADIUS - Mathf.Sqrt(dx * dx + dy * dy));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply(false, true);
        roundedSquareSprite = Sprite.Create(texture, new Rect(0f, 0f, TEXTURE_SIZE, TEXTURE_SIZE),
            new Vector2(0.5f, 0.5f), TEXTURE_SIZE);
        return roundedSquareSprite;
    }

    public static Sprite CircleSprite()
    {
        if (circleSprite != null) return circleSprite;
        const int textureSize = 32;
        Texture2D texture = new Texture2D(textureSize, textureSize);
        Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
        float radius = textureSize * 0.42f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float squaredDistance = (new Vector2(x, y) - center).sqrMagnitude;
                texture.SetPixel(x, y, squaredDistance <= radius * radius ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), textureSize);
        return circleSprite;
    }

    private static void CreateLine(Transform parent, string lineName, Vector3 start, Vector3 end, Material material, float lineWidth, Color color)
    {
        LineRenderer line = new GameObject(lineName).AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.positionCount = 2;
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.startColor = color;
        line.endColor = color;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.sortingOrder = RenderOrder.GRID_LINES;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }
}
