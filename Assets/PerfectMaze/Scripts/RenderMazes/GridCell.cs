using UnityEngine;

public enum CellPaint
{
    Empty,      // Ô nền
    Wall,       // Tường
    Start,      // NPC (S)
    Goal,       // Đích (G)
    Visited,    // Ô đã duyệt
    Path        // Đường đi kết quả
}

[RequireComponent(typeof(SpriteRenderer))]
public class GridCell : MonoBehaviour
{
    [HideInInspector] public Vector2Int GridPos;
    [HideInInspector] public bool Walkable = true;

    private SpriteRenderer _sr;

    // Bảng màu
    public Color ColEmpty;
    public Color ColWall;
    public Color ColStart;
    public Color ColGoal;
    public Color ColVisited;
    public Color ColPath;               // trắng

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }

    public void SetPaint(CellPaint paint)
    {
        switch (paint)
        {
            case CellPaint.Empty:
                _sr.color = ColEmpty;
                Walkable = true;
                break;
            case CellPaint.Wall:
                _sr.color = ColWall;
                Walkable = false;
                break;
            case CellPaint.Start:
                _sr.color = ColStart;
                Walkable = true;
                break;
            case CellPaint.Goal:
                _sr.color = ColGoal;
                Walkable = true;
                break;
            case CellPaint.Visited:
                _sr.color = ColVisited;
                break;
            case CellPaint.Path:
                _sr.color = ColPath;
                break;
        }
    }
}
