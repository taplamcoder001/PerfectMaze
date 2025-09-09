using System;
using System.Collections.Generic;
using CNV.CreateMaze;
using CNV.Pathfinding;
using EditorAttributes;
using MazeCam;
using UniRx;
using UnityEngine;
using Random = UnityEngine.Random;

public class GridMap : MonoBehaviour, IMazeRenderer, IPathfinder
{
    [Header("Map Settings")]
    [SerializeField] int _width = 20;
    [SerializeField] int _height = 20;
    [SerializeField] float _cellSize = 1f;
    [SerializeField] int _randomSeed = 3333;

    public float CellSize => _cellSize;

    [Header("Prefabs")]
    [SerializeField] GridCell cellPrefab;
    [SerializeField] Agent agentPrefab;

    [Header("Start & Goal (grid coords)")]
    [SerializeField] Vector2Int _start = new Vector2Int(1, 1);
    [SerializeField] Vector2Int _goal;

    [Header("Refs")]
    [SerializeField] MazeUIView mazeUIView;

    public Vector3 origin = Vector3.zero;
    public MazePlane plane = MazePlane.XY;

    // runtime
    int[,] _grid; // 0 = walkable, 1 = wall
    GridCell[,] _cells;
    Agent _agent;
    List<Vector2Int> _lastPath = new();

    IMazeCreatable _mazeGenerator;
    IPathfindable _pathfinder = new PathfinderAStar4();

    // ===== Unity lifecycle =====
    void Start()
    {
        _mazeGenerator = new CreateMazeDivision();

        // UI MVVM
        var model = new MazeModel(_width, _height);
        var vm = new MazeViewModel(model, this);
        mazeUIView.Init(vm);

        // Generate map at start
        BuildAndPaint();
    }

    // ===== Public API =====
    public void BuildAndPaint(int width, int height)
    {
        _width = width;
        _height = height;
        BuildAndPaint();
    }

    public void FindPath()
    {
        RunPathfindingAndHighlight();
    }

    public IReadOnlyList<Vector2Int> GetLastPath() => _lastPath;

    // Expose mapping to world
    public Vector3 GridToWorld(Vector2Int p)
        => new Vector3(p.x * _cellSize, p.y * _cellSize, 0f);

    public Func<Vector2Int, Vector3> GridToWorldFunc => GridToWorld;

    // ===== Maze building =====
    [Button]
    void BuildAndPaint()
    {
        _lastPath.Clear();
        ClearChildren();

        // Build grid
        _randomSeed = Environment.TickCount;
        _grid = _mazeGenerator.CreateMaze(_width, _height, _randomSeed);

        int gw = _grid.GetLength(0);
        int gh = _grid.GetLength(1);
        _cells = new GridCell[gw, gh];

        // Pick border start/goal
        _start = new Vector2Int(0, Random.Range(0, gh));
        _goal = new Vector2Int(gw - 1, Random.Range(0, gh));

        PlaceOnBorderAndCarve(ref _start);
        PlaceOnBorderAndCarve(ref _goal);

        SpawnCells(gw, gh);
        PaintSpecialCells();

        SpawnOrPlaceAgent();

        MessageBroker.Default.Publish(new MazeBuiltEvent(_width, _height, _cellSize, origin, plane));
    }

    void ClearChildren()
    {
        foreach (Transform c in transform) {
            Destroy(c.gameObject);
        }

        _agent = null;
    }

    void SpawnCells(int gw, int gh)
    {
        for (int x = 0; x < gw; x++)
        for (int y = 0; y < gh; y++)
        {
            var cell = Instantiate(cellPrefab, GridToWorld(new Vector2Int(x, y)), Quaternion.identity, transform);
            cell.transform.localScale = Vector3.one * _cellSize;
            cell.GridPos = new Vector2Int(x, y);

            cell.SetPaint(_grid[x, y] == 1 ? CellPaint.Wall : CellPaint.Empty);

            _cells[x, y] = cell;
        }
    }

    void PaintSpecialCells()
    {
        _cells[_start.x, _start.y].SetPaint(CellPaint.Start);
        _cells[_goal.x, _goal.y].SetPaint(CellPaint.Goal);
    }

    // ===== Pathfinding =====
    [Button]
    void RunPathfindingAndHighlight()
    {
        RepaintNonWallToEmpty();
        PaintSpecialCells();

        _lastPath = _pathfinder.FindPath(
            _grid, _start, _goal,
            onExpand: v =>
            {
                if (v != _start && v != _goal && _grid[v.x, v.y] == 0)
                    _cells[v.x, v.y].SetPaint(CellPaint.Visited);
            });

        if (_lastPath == null)
        {
            Debug.LogWarning("Không tìm được đường đi!");
            return;
        }

        foreach (var p in _lastPath)
        {
            if (p != _start && p != _goal)
                _cells[p.x, p.y].SetPaint(CellPaint.Path);
        }

        Debug.Log($"PATH ({_lastPath.Count} điểm): {string.Join(" -> ", _lastPath)}");
    }

    void RepaintNonWallToEmpty()
    {
        int gw = _grid.GetLength(0);
        int gh = _grid.GetLength(1);
        for (int x = 0; x < gw; x++)
        for (int y = 0; y < gh; y++)
        {
            if (_grid[x, y] == 0)
                _cells[x, y].SetPaint(CellPaint.Empty);
        }
    }

    // ===== Agent =====
    void SpawnOrPlaceAgent()
    {
        if (_agent == null)
        {
            _agent = Instantiate(agentPrefab, GridToWorld(_start), Quaternion.identity, transform);
        }
        else
        {
            _agent.transform.position = GridToWorld(_start);
        }
    }

    // ===== Start/Goal placement =====
    void PlaceOnBorderAndCarve(ref Vector2Int p)
    {
        int gw = _grid.GetLength(0);
        int gh = _grid.GetLength(1);

        int dx = Mathf.Min(p.x, gw - 1 - p.x);
        int dy = Mathf.Min(p.y, gh - 1 - p.y);

        if (dx <= dy)
        {
            int y = Mathf.Clamp(p.y, 1, Mathf.Max(1, gh - 2));
            if ((y & 1) == 0) y += (y < gh - 2 ? 1 : -1);

            bool left = (p.x <= (gw - 1) / 2);
            p = new Vector2Int(left ? 0 : gw - 1, y);

            _grid[p.x, p.y] = 0;
            if (left) _grid[1, y] = 0;
            else _grid[gw - 2, y] = 0;
        }
        else
        {
            int x = Mathf.Clamp(p.x, 1, Mathf.Max(1, gw - 2));
            if ((x & 1) == 0) x += (x < gw - 2 ? 1 : -1);

            bool bottom = (p.y <= (gh - 1) / 2);
            p = new Vector2Int(x, bottom ? 0 : gh - 1);

            _grid[p.x, p.y] = 0;
            if (bottom) _grid[x, 1] = 0;
            else _grid[x, gh - 2] = 0;
        }
    }
}